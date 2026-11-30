using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;

namespace LibraryManagement.API.Services.Interfaces;

public interface IAuthorService
{
    Task<PagedResult<AuthorDto>> GetAllAsync(NameQuery query, CancellationToken ct = default);
    Task<AuthorDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<AuthorDto> CreateAsync(AuthorRequest request, CancellationToken ct = default);
    Task<AuthorDto> UpdateAsync(int id, AuthorRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

public interface ICategoryService
{
    Task<PagedResult<CategoryDto>> GetAllAsync(NameQuery query, CancellationToken ct = default);
    Task<CategoryDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<CategoryDto> CreateAsync(CategoryRequest request, CancellationToken ct = default);
    Task<CategoryDto> UpdateAsync(int id, CategoryRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
