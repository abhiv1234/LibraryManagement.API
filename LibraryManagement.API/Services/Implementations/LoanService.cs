using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;
using LibraryManagement.API.Entities;
using LibraryManagement.API.Repositories.Interfaces;
using LibraryManagement.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LibraryManagement.API.Services.Implementations;

public class LoanService(
    IGenericRepository<Loan> loans,
    IGenericRepository<Book> books,
    IGenericRepository<Member> members,
    IGenericRepository<Fine> fines,
    IGenericRepository<Reservation> reservations,
    IReservationService reservationService,
    IOptions<LibrarySettings> librarySettings) : ILoanService
{
    private readonly LibrarySettings _settings = librarySettings.Value;

    public async Task<PagedResult<LoanDto>> GetAllAsync(
        LoanQuery query, int requesterId, bool isStaff, CancellationToken ct = default)
    {
        var q = loans.Query();

        if (!isStaff)
            q = q.Where(l => l.MemberId == requesterId);
        else if (query.MemberId.HasValue)
            q = q.Where(l => l.MemberId == query.MemberId.Value);

        if (query.BookId.HasValue) q = q.Where(l => l.BookId == query.BookId.Value);
        if (query.Status.HasValue) q = q.Where(l => l.Status == query.Status.Value);

        if (query.OverdueOnly == true)
        {
            var now = DateTime.UtcNow;
            q = q.Where(l => l.Status == LoanStatus.Active && l.DueAtUtc < now);
        }

        return await q.OrderByDescending(l => l.BorrowedAtUtc)
            .Select(Mappings.LoanProjection)
            .ToPagedAsync(query.Page, query.PageSize, ct);
    }

    public async Task<LoanDto> GetByIdAsync(int id, int requesterId, bool isStaff, CancellationToken ct = default)
    {
        var loan = await GetDtoAsync(id, ct);
        if (!isStaff && loan.MemberId != requesterId)
            throw new ForbiddenException("You can only view your own loans.");
        return loan;
    }

    public async Task<LoanDto> BorrowAsync(int bookId, int memberId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        var member = await members.GetByIdAsync(memberId, ct) ?? throw new NotFoundException($"Member {memberId} not found.");
        if (!member.IsActive)
            throw new BusinessRuleException("Member account is inactive.");
        if (member.MembershipExpiresUtc < now)
            throw new BusinessRuleException("Membership has expired. Please renew it before borrowing.");

        var unpaid = await fines.Query().Where(f => f.MemberId == memberId && !f.IsPaid).SumAsync(f => f.Amount, ct);
        if (unpaid > 0)
            throw new BusinessRuleException($"Outstanding fines of {unpaid:0.00} must be paid before borrowing.");

        var activeLoans = loans.Query().Where(l => l.MemberId == memberId && l.Status == LoanStatus.Active);
        if (await activeLoans.AnyAsync(l => l.DueAtUtc < now, ct))
            throw new BusinessRuleException("You have overdue books. Return them before borrowing again.");
        if (await activeLoans.CountAsync(ct) >= _settings.MaxActiveLoans)
            throw new BusinessRuleException($"Borrowing limit reached ({_settings.MaxActiveLoans} active loans).");

        var book = await books.GetByIdAsync(bookId, ct);
        if (book is null || book.IsDeleted)
            throw new NotFoundException($"Book {bookId} not found.");

        if (await activeLoans.AnyAsync(l => l.BookId == bookId, ct))
            throw new ConflictException("You have already borrowed this book.");

        // Copies promised to other members' reservations are not available to walk-in borrowers.
        var held = await reservationService.CountHeldCopiesAsync(bookId, memberId, ct);
        if (book.AvailableCopies - held <= 0)
            throw new ConflictException("No copies are currently available. You can reserve this book.");

        var ownReservation = await reservations.Query(track: true).FirstOrDefaultAsync(r =>
            r.BookId == bookId && r.MemberId == memberId &&
            (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Ready), ct);
        if (ownReservation is not null)
            ownReservation.Status = ReservationStatus.Fulfilled;

        var loan = new Loan
        {
            BookId = bookId,
            MemberId = memberId,
            BorrowedAtUtc = now,
            DueAtUtc = now.AddDays(_settings.LoanDays),
            Status = LoanStatus.Active
        };
        book.AvailableCopies--;

        await loans.AddAsync(loan, ct);
        await loans.SaveChangesAsync(ct);
        return await GetDtoAsync(loan.Id, ct);
    }

    public async Task<ReturnResultDto> ReturnAsync(int loanId, CancellationToken ct = default)
    {
        var loan = await loans.Query(track: true)
                       .Include(l => l.Book)
                       .FirstOrDefaultAsync(l => l.Id == loanId, ct)
                   ?? throw new NotFoundException($"Loan {loanId} not found.");

        if (loan.Status != LoanStatus.Active)
            throw new ConflictException("This loan has already been returned.");

        var now = DateTime.UtcNow;
        loan.ReturnedAtUtc = now;
        loan.Status = LoanStatus.Returned;
        loan.Book.AvailableCopies++;

        if (now > loan.DueAtUtc)
        {
            // Any part of a day counts as a full day.
            var days = (int)Math.Ceiling((now - loan.DueAtUtc).TotalDays);
            await fines.AddAsync(new Fine
            {
                Loan = loan,
                MemberId = loan.MemberId,
                DaysOverdue = days,
                Amount = days * _settings.FinePerDay
            }, ct);
        }

        await loans.SaveChangesAsync(ct);

        // The returned copy may satisfy someone waiting in the reservation queue.
        await reservationService.PromoteNextAsync(loan.Book, ct);

        var fine = await fines.Query().Where(f => f.LoanId == loanId)
            .Select(Mappings.FineProjection).FirstOrDefaultAsync(ct);

        return new ReturnResultDto { Loan = await GetDtoAsync(loanId, ct), Fine = fine };
    }

    public async Task<LoanDto> RenewAsync(int loanId, int requesterId, bool isStaff, CancellationToken ct = default)
    {
        var loan = await loans.GetByIdAsync(loanId, ct) ?? throw new NotFoundException($"Loan {loanId} not found.");

        if (!isStaff && loan.MemberId != requesterId)
            throw new ForbiddenException("You can only renew your own loans.");

        if (loan.Status != LoanStatus.Active)
            throw new ConflictException("Only active loans can be renewed.");

        if (loan.DueAtUtc < DateTime.UtcNow)
            throw new BusinessRuleException("Overdue loans cannot be renewed. Please return the book.");

        if (loan.RenewalCount >= _settings.MaxRenewals)
            throw new BusinessRuleException($"This loan has reached the maximum of {_settings.MaxRenewals} renewals.");

        var someoneWaiting = await reservations.Query().AnyAsync(r =>
            r.BookId == loan.BookId && r.MemberId != loan.MemberId &&
            (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Ready), ct);
        if (someoneWaiting)
            throw new ConflictException("This book is reserved by another member and cannot be renewed.");

        loan.DueAtUtc = loan.DueAtUtc.AddDays(_settings.LoanDays);
        loan.RenewalCount++;

        await loans.SaveChangesAsync(ct);
        return await GetDtoAsync(loanId, ct);
    }

    private async Task<LoanDto> GetDtoAsync(int id, CancellationToken ct) =>
        await loans.Query().Where(l => l.Id == id).Select(Mappings.LoanProjection).FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException($"Loan {id} not found.");
}
