using System.ComponentModel.DataAnnotations;
using LibraryManagement.API.Common;
using LibraryManagement.API.Entities;

namespace LibraryManagement.API.DTOs;

// ---------------------------------------------------------------- Auth

public class RegisterRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    [Phone, StringLength(30)]
    public string? Phone { get; set; }

    [StringLength(500)]
    public string? Address { get; set; }
}

public class LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class AuthResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public MemberDto Member { get; set; } = null!;
}

public class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string NewPassword { get; set; } = string.Empty;
}

// ---------------------------------------------------------------- Authors / Categories

public class AuthorRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Biography { get; set; }
}

public class AuthorDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Biography { get; set; }
    public int BookCount { get; set; }
}

public class CategoryRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }
}

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int BookCount { get; set; }
}

public class NameQuery : PageQuery
{
    public string? Search { get; set; }
}

// ---------------------------------------------------------------- Books

public class BookRequest
{
    [Required, StringLength(250)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(20, MinimumLength = 10)]
    public string Isbn { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [StringLength(150)]
    public string? Publisher { get; set; }

    [Range(1000, 2100)]
    public int PublishedYear { get; set; }

    [Range(1, 10000)]
    public int TotalCopies { get; set; } = 1;

    [Range(1, int.MaxValue)]
    public int AuthorId { get; set; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }
}

public class BookDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Isbn { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Publisher { get; set; }
    public int PublishedYear { get; set; }
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
    public int AuthorId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
}

public class BookQuery : PageQuery
{
    /// <summary>Matches title, ISBN or author name.</summary>
    public string? Search { get; set; }
    public int? AuthorId { get; set; }
    public int? CategoryId { get; set; }
    public bool? AvailableOnly { get; set; }
    /// <summary>title (default), author, year.</summary>
    public string? SortBy { get; set; }
    public bool Desc { get; set; }
}

// ---------------------------------------------------------------- Members

public class MemberDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime MembershipStartUtc { get; set; }
    public DateTime MembershipExpiresUtc { get; set; }
}

public class UpdateMemberRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Phone, StringLength(30)]
    public string? Phone { get; set; }

    [StringLength(500)]
    public string? Address { get; set; }
}

/// <summary>Admin-created account (can be a librarian or admin).</summary>
public class CreateMemberRequest : RegisterRequest
{
    [Required]
    public string Role { get; set; } = Constants.Roles.Member;
}

public class ChangeRoleRequest
{
    [Required]
    public string Role { get; set; } = string.Empty;
}

public class SetStatusRequest
{
    public bool IsActive { get; set; }
}

public class MemberQuery : PageQuery
{
    public string? Search { get; set; }
    public bool? IsActive { get; set; }
    public string? Role { get; set; }
}

// ---------------------------------------------------------------- Loans

public class BorrowRequest
{
    [Range(1, int.MaxValue)]
    public int BookId { get; set; }

    /// <summary>Staff only: borrow on behalf of this member. Ignored for regular members.</summary>
    public int? MemberId { get; set; }
}

public class LoanDto
{
    public int Id { get; set; }
    public int BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public int MemberId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public DateTime BorrowedAtUtc { get; set; }
    public DateTime DueAtUtc { get; set; }
    public DateTime? ReturnedAtUtc { get; set; }
    public int RenewalCount { get; set; }
    public LoanStatus Status { get; set; }
    public bool IsOverdue { get; set; }
    public decimal? FineAmount { get; set; }
}

public class LoanQuery : PageQuery
{
    public int? MemberId { get; set; }
    public int? BookId { get; set; }
    public LoanStatus? Status { get; set; }
    public bool? OverdueOnly { get; set; }
}

public class ReturnResultDto
{
    public LoanDto Loan { get; set; } = null!;
    public FineDto? Fine { get; set; }
}

// ---------------------------------------------------------------- Reservations

public class ReserveRequest
{
    [Range(1, int.MaxValue)]
    public int BookId { get; set; }

    /// <summary>Staff only: reserve on behalf of this member. Ignored for regular members.</summary>
    public int? MemberId { get; set; }
}

public class ReservationDto
{
    public int Id { get; set; }
    public int BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public int MemberId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public DateTime ReservedAtUtc { get; set; }
    public ReservationStatus Status { get; set; }
    public DateTime? ReadyAtUtc { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    /// <summary>1-based position in the queue while the reservation is Pending.</summary>
    public int? QueuePosition { get; set; }
}

public class ReservationQuery : PageQuery
{
    public int? MemberId { get; set; }
    public int? BookId { get; set; }
    public ReservationStatus? Status { get; set; }
}

// ---------------------------------------------------------------- Fines

public class FineDto
{
    public int Id { get; set; }
    public int LoanId { get; set; }
    public int MemberId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public string BookTitle { get; set; } = string.Empty;
    public int DaysOverdue { get; set; }
    public decimal Amount { get; set; }
    public bool IsPaid { get; set; }
    public DateTime? PaidAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class FineQuery : PageQuery
{
    public int? MemberId { get; set; }
    public bool? IsPaid { get; set; }
}

// ---------------------------------------------------------------- Reports

public class TopBookDto
{
    public int BookId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int TimesBorrowed { get; set; }
}

public class DashboardDto
{
    public int TotalBooks { get; set; }
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
    public int TotalMembers { get; set; }
    public int ActiveMembers { get; set; }
    public int ActiveLoans { get; set; }
    public int OverdueLoans { get; set; }
    public int OpenReservations { get; set; }
    public decimal UnpaidFinesTotal { get; set; }
    public IReadOnlyList<TopBookDto> TopBorrowedBooks { get; set; } = [];
}
