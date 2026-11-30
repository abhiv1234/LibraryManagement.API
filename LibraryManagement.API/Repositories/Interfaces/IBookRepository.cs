using LibraryManagement.API.Entities;

namespace LibraryManagement.API.Repositories.Interfaces;

public interface IBookRepository : IGenericRepository<Book>
{
    Task<bool> IsbnExistsAsync(string isbn, int? excludeBookId = null, CancellationToken ct = default);
}
