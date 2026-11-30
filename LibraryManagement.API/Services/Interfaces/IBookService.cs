using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;

namespace LibraryManagement.API.Services.Interfaces;

public interface IBookService
{
    Task<PagedResult<BookDto>> GetAllAsync(BookQuery query, CancellationToken ct = default);
    Task<BookDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<BookDto> CreateAsync(BookRequest request, CancellationToken ct = default);
    Task<BookDto> UpdateAsync(int id, BookRequest request, CancellationToken ct = default);

    /// <summary>Soft delete. Fails while the book has active loans.</summary>
    Task DeleteAsync(int id, CancellationToken ct = default);
}
