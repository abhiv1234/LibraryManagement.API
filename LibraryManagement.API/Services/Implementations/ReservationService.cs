using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;
using LibraryManagement.API.Entities;
using LibraryManagement.API.Repositories.Interfaces;
using LibraryManagement.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LibraryManagement.API.Services.Implementations;

public class ReservationService(
    IGenericRepository<Reservation> reservations,
    IGenericRepository<Book> books,
    IGenericRepository<Member> members,
    IGenericRepository<Loan> loans,
    IOptions<LibrarySettings> librarySettings) : IReservationService
{
    private readonly LibrarySettings _settings = librarySettings.Value;

    public async Task<PagedResult<ReservationDto>> GetAllAsync(
        ReservationQuery query, int requesterId, bool isStaff, CancellationToken ct = default)
    {
        var q = reservations.Query();

        if (!isStaff)
            q = q.Where(r => r.MemberId == requesterId);
        else if (query.MemberId.HasValue)
            q = q.Where(r => r.MemberId == query.MemberId.Value);

        if (query.BookId.HasValue) q = q.Where(r => r.BookId == query.BookId.Value);
        if (query.Status.HasValue) q = q.Where(r => r.Status == query.Status.Value);

        var page = await q.OrderByDescending(r => r.ReservedAtUtc)
            .Select(Mappings.ReservationProjection)
            .ToPagedAsync(query.Page, query.PageSize, ct);

        await FillQueuePositionsAsync(page.Items, ct);
        return page;
    }

    public async Task<ReservationDto> ReserveAsync(int bookId, int memberId, CancellationToken ct = default)
    {
        var member = await members.GetByIdAsync(memberId, ct) ?? throw new NotFoundException($"Member {memberId} not found.");
        if (!member.IsActive)
            throw new BusinessRuleException("Member account is inactive.");
        if (member.MembershipExpiresUtc < DateTime.UtcNow)
            throw new BusinessRuleException("Membership has expired. Please renew it.");

        var book = await books.GetByIdAsync(bookId, ct);
        if (book is null || book.IsDeleted)
            throw new NotFoundException($"Book {bookId} not found.");

        if (await loans.Query().AnyAsync(l => l.BookId == bookId && l.MemberId == memberId && l.Status == LoanStatus.Active, ct))
            throw new ConflictException("You already have this book on loan.");

        if (await reservations.Query().AnyAsync(r => r.BookId == bookId && r.MemberId == memberId &&
                                                     (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Ready), ct))
            throw new ConflictException("You already have an open reservation for this book.");

        var held = await CountHeldCopiesAsync(bookId, memberId, ct);
        if (book.AvailableCopies - held > 0)
            throw new BusinessRuleException("This book is currently available - borrow it instead of reserving.");

        var reservation = new Reservation
        {
            BookId = bookId,
            MemberId = memberId,
            ReservedAtUtc = DateTime.UtcNow,
            Status = ReservationStatus.Pending
        };

        await reservations.AddAsync(reservation, ct);
        await reservations.SaveChangesAsync(ct);
        return await GetDtoAsync(reservation.Id, ct);
    }

    public async Task<ReservationDto> CancelAsync(int reservationId, int requesterId, bool isStaff, CancellationToken ct = default)
    {
        var reservation = await reservations.Query(track: true)
                              .Include(r => r.Book)
                              .FirstOrDefaultAsync(r => r.Id == reservationId, ct)
                          ?? throw new NotFoundException($"Reservation {reservationId} not found.");

        if (!isStaff && reservation.MemberId != requesterId)
            throw new ForbiddenException("You can only cancel your own reservations.");

        if (reservation.Status is not (ReservationStatus.Pending or ReservationStatus.Ready))
            throw new ConflictException($"Reservation is already {reservation.Status}.");

        var wasReady = reservation.Status == ReservationStatus.Ready;
        reservation.Status = ReservationStatus.Cancelled;
        await reservations.SaveChangesAsync(ct);

        // A held copy was released - offer it to the next person in the queue.
        if (wasReady)
            await PromoteNextAsync(reservation.Book, ct);

        return await GetDtoAsync(reservationId, ct);
    }

    public Task<int> CountHeldCopiesAsync(int bookId, int exceptMemberId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return reservations.Query().CountAsync(r =>
            r.BookId == bookId &&
            r.MemberId != exceptMemberId &&
            r.Status == ReservationStatus.Ready &&
            r.ExpiresAtUtc > now, ct);
    }

    public async Task PromoteNextAsync(Book book, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        var held = await reservations.Query().CountAsync(r =>
            r.BookId == book.Id && r.Status == ReservationStatus.Ready && r.ExpiresAtUtc > now, ct);

        var free = book.AvailableCopies - held;
        if (free <= 0)
            return;

        var next = await reservations.Query(track: true)
            .Where(r => r.BookId == book.Id && r.Status == ReservationStatus.Pending)
            .OrderBy(r => r.ReservedAtUtc).ThenBy(r => r.Id)
            .Take(free)
            .ToListAsync(ct);

        if (next.Count == 0)
            return;

        foreach (var reservation in next)
        {
            reservation.Status = ReservationStatus.Ready;
            reservation.ReadyAtUtc = now;
            reservation.ExpiresAtUtc = now.AddDays(_settings.ReservationHoldDays);
        }

        await reservations.SaveChangesAsync(ct);
    }

    public async Task<int> ExpireStaleAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        var stale = await reservations.Query(track: true)
            .Where(r => r.Status == ReservationStatus.Ready && r.ExpiresAtUtc <= now)
            .ToListAsync(ct);

        foreach (var reservation in stale)
            reservation.Status = ReservationStatus.Expired;

        if (stale.Count > 0)
            await reservations.SaveChangesAsync(ct);

        // Also self-heals any queue that has a free copy but nobody promoted (e.g. a failed earlier promotion).
        var bookIds = await reservations.Query()
            .Where(r => r.Status == ReservationStatus.Pending)
            .Select(r => r.BookId)
            .Distinct()
            .ToListAsync(ct);

        foreach (var bookId in bookIds)
        {
            var book = await books.GetByIdAsync(bookId, ct);
            if (book is { IsDeleted: false })
                await PromoteNextAsync(book, ct);
        }

        return stale.Count;
    }

    private async Task<ReservationDto> GetDtoAsync(int id, CancellationToken ct)
    {
        var dto = await reservations.Query().Where(r => r.Id == id)
                      .Select(Mappings.ReservationProjection).FirstOrDefaultAsync(ct)
                  ?? throw new NotFoundException($"Reservation {id} not found.");

        await FillQueuePositionsAsync([dto], ct);
        return dto;
    }

    private async Task FillQueuePositionsAsync(IEnumerable<ReservationDto> items, CancellationToken ct)
    {
        var pending = items.Where(i => i.Status == ReservationStatus.Pending).ToList();
        if (pending.Count == 0)
            return;

        var bookIds = pending.Select(i => i.BookId).Distinct().ToList();
        var queue = await reservations.Query()
            .Where(r => bookIds.Contains(r.BookId) && r.Status == ReservationStatus.Pending)
            .OrderBy(r => r.ReservedAtUtc).ThenBy(r => r.Id)
            .Select(r => new { r.Id, r.BookId })
            .ToListAsync(ct);

        foreach (var group in queue.GroupBy(x => x.BookId))
        {
            var position = 1;
            foreach (var entry in group)
            {
                var dto = pending.FirstOrDefault(p => p.Id == entry.Id);
                if (dto is not null)
                    dto.QueuePosition = position;
                position++;
            }
        }
    }
}
