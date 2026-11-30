using LibraryManagement.API.DTOs;
using LibraryManagement.API.Entities;
using LibraryManagement.API.Repositories.Interfaces;
using LibraryManagement.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.API.Services.Implementations;

public class ReportService(
    IGenericRepository<Book> books,
    IGenericRepository<Member> members,
    IGenericRepository<Loan> loans,
    IGenericRepository<Reservation> reservations,
    IGenericRepository<Fine> fines) : IReportService
{
    public async Task<DashboardDto> GetDashboardAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var liveBooks = books.Query().Where(b => !b.IsDeleted);

        var topRows = await loans.Query()
            .GroupBy(l => l.BookId)
            .Select(g => new { BookId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(5)
            .ToListAsync(ct);

        var topIds = topRows.Select(r => r.BookId).ToList();
        var titles = await books.Query()
            .Where(b => topIds.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id, b => b.Title, ct);

        return new DashboardDto
        {
            TotalBooks = await liveBooks.CountAsync(ct),
            TotalCopies = await liveBooks.SumAsync(b => b.TotalCopies, ct),
            AvailableCopies = await liveBooks.SumAsync(b => b.AvailableCopies, ct),
            TotalMembers = await members.Query().CountAsync(ct),
            ActiveMembers = await members.Query().CountAsync(m => m.IsActive, ct),
            ActiveLoans = await loans.Query().CountAsync(l => l.Status == LoanStatus.Active, ct),
            OverdueLoans = await loans.Query().CountAsync(l => l.Status == LoanStatus.Active && l.DueAtUtc < now, ct),
            OpenReservations = await reservations.Query().CountAsync(r =>
                r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Ready, ct),
            UnpaidFinesTotal = await fines.Query().Where(f => !f.IsPaid).SumAsync(f => f.Amount, ct),
            TopBorrowedBooks = topRows.Select(r => new TopBookDto
            {
                BookId = r.BookId,
                Title = titles.GetValueOrDefault(r.BookId, "(deleted)"),
                TimesBorrowed = r.Count
            }).ToList()
        };
    }
}
