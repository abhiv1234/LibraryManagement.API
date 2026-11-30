using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.API.Entities;

public enum LoanStatus
{
    Active,
    Returned
}

public enum ReservationStatus
{
    /// <summary>Waiting in the queue for a copy.</summary>
    Pending,
    /// <summary>A copy is being held for the member until <see cref="Reservation.ExpiresAtUtc"/>.</summary>
    Ready,
    Fulfilled,
    Cancelled,
    Expired
}

public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}

public class Author : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Biography { get; set; }
    public List<Book> Books { get; set; } = [];
}

public class Category : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<Book> Books { get; set; } = [];
}

public class Book : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Isbn { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Publisher { get; set; }
    public int PublishedYear { get; set; }
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
    public bool IsDeleted { get; set; }

    public int AuthorId { get; set; }
    public Author Author { get; set; } = null!;
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    /// <summary>Optimistic concurrency token so two members cannot borrow the last copy at once.</summary>
    [Timestamp]
    public byte[] RowVersion { get; set; } = [];
}

public class Member : BaseEntity
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string Role { get; set; } = Common.Constants.Roles.Member;
    public bool IsActive { get; set; } = true;
    public DateTime MembershipStartUtc { get; set; } = DateTime.UtcNow;
    public DateTime MembershipExpiresUtc { get; set; }
}

public class Loan : BaseEntity
{
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;
    public int MemberId { get; set; }
    public Member Member { get; set; } = null!;

    public DateTime BorrowedAtUtc { get; set; }
    public DateTime DueAtUtc { get; set; }
    public DateTime? ReturnedAtUtc { get; set; }
    public int RenewalCount { get; set; }
    public LoanStatus Status { get; set; } = LoanStatus.Active;

    public Fine? Fine { get; set; }
}

public class Fine : BaseEntity
{
    public int LoanId { get; set; }
    public Loan Loan { get; set; } = null!;
    public int MemberId { get; set; }
    public Member Member { get; set; } = null!;

    public int DaysOverdue { get; set; }
    public decimal Amount { get; set; }
    public bool IsPaid { get; set; }
    public DateTime? PaidAtUtc { get; set; }
}

public class Reservation : BaseEntity
{
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;
    public int MemberId { get; set; }
    public Member Member { get; set; } = null!;

    public DateTime ReservedAtUtc { get; set; } = DateTime.UtcNow;
    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;
    public DateTime? ReadyAtUtc { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
}
