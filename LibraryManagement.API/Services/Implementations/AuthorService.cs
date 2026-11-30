using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;
using LibraryManagement.API.Entities;
using LibraryManagement.API.Repositories.Interfaces;
using LibraryManagement.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.API.Services.Implementations;

public class AuthorService(IGenericRepository<Author> authors) : IAuthorService
{
    public async Task<PagedResult<AuthorDto>> GetAllAsync(NameQuery query, CancellationToken ct = default)
    {
        var q = authors.Query();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(a => a.Name.Contains(s));
        }

        return await q.OrderBy(a => a.Name)
            .Select(Mappings.AuthorProjection)
            .ToPagedAsync(query.Page, query.PageSize, ct);
    }

    public async Task<AuthorDto> GetByIdAsync(int id, CancellationToken ct = default) =>
        await authors.Query().Where(a => a.Id == id).Select(Mappings.AuthorProjection).FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException($"Author {id} not found.");

    public async Task<AuthorDto> CreateAsync(AuthorRequest request, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        if (await authors.Query().AnyAsync(a => a.Name == name, ct))
            throw new ConflictException($"Author '{name}' already exists.");

        var author = new Author { Name = name, Biography = request.Biography?.Trim() };
        await authors.AddAsync(author, ct);
        await authors.SaveChangesAsync(ct);
        return await GetByIdAsync(author.Id, ct);
    }

    public async Task<AuthorDto> UpdateAsync(int id, AuthorRequest request, CancellationToken ct = default)
    {
        var author = await authors.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Author {id} not found.");
        var name = request.Name.Trim();
        if (await authors.Query().AnyAsync(a => a.Name == name && a.Id != id, ct))
            throw new ConflictException($"Author '{name}' already exists.");

        author.Name = name;
        author.Biography = request.Biography?.Trim();
        await authors.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var author = await authors.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Author {id} not found.");
        if (await authors.Query().Where(a => a.Id == id).AnyAsync(a => a.Books.Any(), ct))
            throw new ConflictException("Author still has books. Remove or reassign them first.");

        authors.Remove(author);
        await authors.SaveChangesAsync(ct);
    }
}
