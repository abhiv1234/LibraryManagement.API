using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;
using LibraryManagement.API.Entities;

namespace LibraryManagement.API.Services.Interfaces;

public interface ILoanService
{
    /// <summary>Lists loans. Non-staff callers only ever see their own loans.</summary>
    Task<PagedResult<LoanDto>> GetAllAsync(LoanQuery query, int requesterId, bool isStaff, CancellationToken ct = default);
    Task<LoanDto> GetByIdAsync(int id, int requesterId, bool isStaff, CancellationToken ct = default);
    Task<LoanDto> BorrowAsync(int bookId, int memberId, CancellationToken ct = default);
    Task<ReturnResultDto> ReturnAsync(int loanId, CancellationToken ct = default);
    Task<LoanDto> RenewAsync(int loanId, int requesterId, bool isStaff, CancellationToken ct = default);
}

public interface IReservationService
{
    Task<PagedResult<ReservationDto>> GetAllAsync(ReservationQuery query, int requesterId, bool isStaff, CancellationToken ct = default);
    Task<ReservationDto> ReserveAsync(int bookId, int memberId, CancellationToken ct = default);
    Task<ReservationDto> CancelAsync(int reservationId, int requesterId, bool isStaff, CancellationToken ct = default);

    /// <summary>Number of copies of the book currently held (Ready, not expired) for members other than <paramref name="exceptMemberId"/>.</summary>
    Task<int> CountHeldCopiesAsync(int bookId, int exceptMemberId, CancellationToken ct = default);

    /// <summary>
    /// Marks the next queued reservations as Ready (and saves) while free copies exist. Call it after the change
    /// that freed a copy has been saved, so <paramref name="book"/> reflects the new <see cref="Book.AvailableCopies"/>.
    /// </summary>
    Task PromoteNextAsync(Book book, CancellationToken ct = default);

    /// <summary>Expires Ready reservations past their hold window and promotes the queue. Returns how many expired.</summary>
    Task<int> ExpireStaleAsync(CancellationToken ct = default);
}

public interface IFineService
{
    Task<PagedResult<FineDto>> GetAllAsync(FineQuery query, int requesterId, bool isStaff, CancellationToken ct = default);
    Task<FineDto> PayAsync(int fineId, int requesterId, bool isStaff, CancellationToken ct = default);
}

public interface IReportService
{
    Task<DashboardDto> GetDashboardAsync(CancellationToken ct = default);
}
