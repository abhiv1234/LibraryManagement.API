using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;
using LibraryManagement.API.Entities;
using LibraryManagement.API.Repositories.Interfaces;
using LibraryManagement.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.API.Services.Implementations;

public class CategoryService(IGenericRepository<Category> categories) : ICategoryService
{
    public async Task<PagedResult<CategoryDto>> GetAllAsync(NameQuery query, CancellationToken ct = default)
    {
        var q = categories.Query();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(c => c.Name.Contains(s));
        }

        return await q.OrderBy(c => c.Name)
            .Select(Mappings.CategoryProjection)
            .ToPagedAsync(query.Page, query.PageSize, ct);
    }

    public async Task<CategoryDto> GetByIdAsync(int id, CancellationToken ct = default) =>
        await categories.Query().Where(c => c.Id == id).Select(Mappings.CategoryProjection).FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException($"Category {id} not found.");

    public async Task<CategoryDto> CreateAsync(CategoryRequest request, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        if (await categories.Query().AnyAsync(c => c.Name == name, ct))
            throw new ConflictException($"Category '{name}' already exists.");

        var category = new Category { Name = name, Description = request.Description?.Trim() };
        await categories.AddAsync(category, ct);
        await categories.SaveChangesAsync(ct);
        return await GetByIdAsync(category.Id, ct);
    }

    public async Task<CategoryDto> UpdateAsync(int id, CategoryRequest request, CancellationToken ct = default)
    {
        var category = await categories.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Category {id} not found.");
        var name = request.Name.Trim();
        if (await categories.Query().AnyAsync(c => c.Name == name && c.Id != id, ct))
            throw new ConflictException($"Category '{name}' already exists.");

        category.Name = name;
        category.Description = request.Description?.Trim();
        await categories.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var category = await categories.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Category {id} not found.");
        if (await categories.Query().Where(c => c.Id == id).AnyAsync(c => c.Books.Any(), ct))
            throw new ConflictException("Category still has books. Remove or reassign them first.");

        categories.Remove(category);
        await categories.SaveChangesAsync(ct);
    }
}
