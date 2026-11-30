using LibraryManagement.API.Data;
using LibraryManagement.API.Entities;
using LibraryManagement.API.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.API.Repositories.Implementations;

public class BookRepository(LibraryDbContext context) : GenericRepository<Book>(context), IBookRepository
{
    public Task<bool> IsbnExistsAsync(string isbn, int? excludeBookId = null, CancellationToken ct = default) =>
        Set.AnyAsync(b => b.Isbn == isbn && (excludeBookId == null || b.Id != excludeBookId), ct);
}
