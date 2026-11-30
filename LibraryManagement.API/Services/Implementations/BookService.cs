using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;
using LibraryManagement.API.Entities;
using LibraryManagement.API.Repositories.Interfaces;
using LibraryManagement.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.API.Services.Implementations;

public class BookService(
    IBookRepository books,
    IGenericRepository<Author> authors,
    IGenericRepository<Category> categories,
    IGenericRepository<Loan> loans,
    IGenericRepository<Reservation> reservations) : IBookService
{
    public async Task<PagedResult<BookDto>> GetAllAsync(BookQuery query, CancellationToken ct = default)
    {
        var q = books.Query().Where(b => !b.IsDeleted);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(b => b.Title.Contains(s) || b.Isbn.Contains(s) || b.Author.Name.Contains(s));
        }

        if (query.AuthorId.HasValue) q = q.Where(b => b.AuthorId == query.AuthorId.Value);
        if (query.CategoryId.HasValue) q = q.Where(b => b.CategoryId == query.CategoryId.Value);
        if (query.AvailableOnly == true) q = q.Where(b => b.AvailableCopies > 0);

        q = (query.SortBy?.Trim().ToLowerInvariant(), query.Desc) switch
        {
            ("author", false) => q.OrderBy(b => b.Author.Name).ThenBy(b => b.Title),
            ("author", true) => q.OrderByDescending(b => b.Author.Name).ThenBy(b => b.Title),
            ("year", false) => q.OrderBy(b => b.PublishedYear).ThenBy(b => b.Title),
            ("year", true) => q.OrderByDescending(b => b.PublishedYear).ThenBy(b => b.Title),
            (_, true) => q.OrderByDescending(b => b.Title),
            _ => q.OrderBy(b => b.Title)
        };

        return await q.Select(Mappings.BookProjection).ToPagedAsync(query.Page, query.PageSize, ct);
    }

    public async Task<BookDto> GetByIdAsync(int id, CancellationToken ct = default) =>
        await books.Query().Where(b => b.Id == id && !b.IsDeleted).Select(Mappings.BookProjection).FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException($"Book {id} not found.");

    public async Task<BookDto> CreateAsync(BookRequest request, CancellationToken ct = default)
    {
        await EnsureReferencesExistAsync(request, ct);

        var isbn = NormalizeIsbn(request.Isbn);
        if (await books.IsbnExistsAsync(isbn, null, ct))
            throw new ConflictException($"A book with ISBN {isbn} already exists.");

        var book = new Book
        {
            Title = request.Title.Trim(),
            Isbn = isbn,
            Description = request.Description?.Trim(),
            Publisher = request.Publisher?.Trim(),
            PublishedYear = request.PublishedYear,
            TotalCopies = request.TotalCopies,
            AvailableCopies = request.TotalCopies,
            AuthorId = request.AuthorId,
            CategoryId = request.CategoryId
        };

        await books.AddAsync(book, ct);
        await books.SaveChangesAsync(ct);
        return await GetByIdAsync(book.Id, ct);
    }

    public async Task<BookDto> UpdateAsync(int id, BookRequest request, CancellationToken ct = default)
    {
        var book = await books.GetByIdAsync(id, ct);
        if (book is null || book.IsDeleted)
            throw new NotFoundException($"Book {id} not found.");

        await EnsureReferencesExistAsync(request, ct);

        var isbn = NormalizeIsbn(request.Isbn);
        if (await books.IsbnExistsAsync(isbn, id, ct))
            throw new ConflictException($"A book with ISBN {isbn} already exists.");

        // Copies currently out on loan must stay covered by the new total.
        var onLoan = book.TotalCopies - book.AvailableCopies;
        if (request.TotalCopies < onLoan)
            throw new BusinessRuleException($"{onLoan} copies are currently on loan, so total copies cannot be below {onLoan}.");

        book.Title = request.Title.Trim();
        book.Isbn = isbn;
        book.Description = request.Description?.Trim();
        book.Publisher = request.Publisher?.Trim();
        book.PublishedYear = request.PublishedYear;
        book.TotalCopies = request.TotalCopies;
        book.AvailableCopies = request.TotalCopies - onLoan;
        book.AuthorId = request.AuthorId;
        book.CategoryId = request.CategoryId;

        await books.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var book = await books.GetByIdAsync(id, ct);
        if (book is null || book.IsDeleted)
            throw new NotFoundException($"Book {id} not found.");

        if (await loans.Query().AnyAsync(l => l.BookId == id && l.Status == LoanStatus.Active, ct))
            throw new ConflictException("This book has active loans and cannot be deleted until they are returned.");

        book.IsDeleted = true;

        var open = await reservations.Query(track: true)
            .Where(r => r.BookId == id && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Ready))
            .ToListAsync(ct);
        foreach (var reservation in open)
            reservation.Status = ReservationStatus.Cancelled;

        await books.SaveChangesAsync(ct);
    }

    private async Task EnsureReferencesExistAsync(BookRequest request, CancellationToken ct)
    {
        if (!await authors.Query().AnyAsync(a => a.Id == request.AuthorId, ct))
            throw new NotFoundException($"Author {request.AuthorId} not found.");
        if (!await categories.Query().AnyAsync(c => c.Id == request.CategoryId, ct))
            throw new NotFoundException($"Category {request.CategoryId} not found.");
    }

    private static string NormalizeIsbn(string isbn) =>
        isbn.Replace("-", string.Empty).Replace(" ", string.Empty).ToUpperInvariant();
}
