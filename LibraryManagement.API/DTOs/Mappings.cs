using System.Linq.Expressions;
using LibraryManagement.API.Entities;

namespace LibraryManagement.API.DTOs;

/// <summary>EF-translatable projections so list endpoints only select the columns they return.</summary>
public static class Mappings
{
    public static readonly Expression<Func<Author, AuthorDto>> AuthorProjection = a => new AuthorDto
    {
        Id = a.Id,
        Name = a.Name,
        Biography = a.Biography,
        BookCount = a.Books.Count(b => !b.IsDeleted)
    };

    public static readonly Expression<Func<Category, CategoryDto>> CategoryProjection = c => new CategoryDto
    {
        Id = c.Id,
        Name = c.Name,
        Description = c.Description,
        BookCount = c.Books.Count(b => !b.IsDeleted)
    };

    public static readonly Expression<Func<Book, BookDto>> BookProjection = b => new BookDto
    {
        Id = b.Id,
        Title = b.Title,
        Isbn = b.Isbn,
        Description = b.Description,
        Publisher = b.Publisher,
        PublishedYear = b.PublishedYear,
        TotalCopies = b.TotalCopies,
        AvailableCopies = b.AvailableCopies,
        AuthorId = b.AuthorId,
        AuthorName = b.Author.Name,
        CategoryId = b.CategoryId,
        CategoryName = b.Category.Name
    };

    public static readonly Expression<Func<Member, MemberDto>> MemberProjection = m => new MemberDto
    {
        Id = m.Id,
        FullName = m.FullName,
        Email = m.Email,
        Phone = m.Phone,
        Address = m.Address,
        Role = m.Role,
        IsActive = m.IsActive,
        MembershipStartUtc = m.MembershipStartUtc,
        MembershipExpiresUtc = m.MembershipExpiresUtc
    };

    public static readonly Expression<Func<Loan, LoanDto>> LoanProjection = l => new LoanDto
    {
        Id = l.Id,
        BookId = l.BookId,
        BookTitle = l.Book.Title,
        MemberId = l.MemberId,
        MemberName = l.Member.FullName,
        BorrowedAtUtc = l.BorrowedAtUtc,
        DueAtUtc = l.DueAtUtc,
        ReturnedAtUtc = l.ReturnedAtUtc,
        RenewalCount = l.RenewalCount,
        Status = l.Status,
        IsOverdue = l.Status == LoanStatus.Active && l.DueAtUtc < DateTime.UtcNow,
        FineAmount = l.Fine != null ? l.Fine.Amount : (decimal?)null
    };

    public static readonly Expression<Func<Reservation, ReservationDto>> ReservationProjection = r => new ReservationDto
    {
        Id = r.Id,
        BookId = r.BookId,
        BookTitle = r.Book.Title,
        MemberId = r.MemberId,
        MemberName = r.Member.FullName,
        ReservedAtUtc = r.ReservedAtUtc,
        Status = r.Status,
        ReadyAtUtc = r.ReadyAtUtc,
        ExpiresAtUtc = r.ExpiresAtUtc
    };

    public static readonly Expression<Func<Fine, FineDto>> FineProjection = f => new FineDto
    {
        Id = f.Id,
        LoanId = f.LoanId,
        MemberId = f.MemberId,
        MemberName = f.Member.FullName,
        BookTitle = f.Loan.Book.Title,
        DaysOverdue = f.DaysOverdue,
        Amount = f.Amount,
        IsPaid = f.IsPaid,
        PaidAtUtc = f.PaidAtUtc,
        CreatedAtUtc = f.CreatedAtUtc
    };
}
