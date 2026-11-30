using LibraryManagement.API.Data;
using LibraryManagement.API.Entities;
using LibraryManagement.API.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.API.Repositories.Implementations;

public class GenericRepository<T>(LibraryDbContext context) : IGenericRepository<T> where T : BaseEntity
{
    protected readonly LibraryDbContext Context = context;
    protected DbSet<T> Set => Context.Set<T>();

    public IQueryable<T> Query(bool track = false) =>
        track ? Set.AsQueryable() : Set.AsNoTracking();

    public async Task<T?> GetByIdAsync(int id, CancellationToken ct = default) =>
        await Set.FindAsync(new object[] { id }, ct);

    public async Task AddAsync(T entity, CancellationToken ct = default) =>
        await Set.AddAsync(entity, ct);

    public void Remove(T entity) => Set.Remove(entity);

    public Task<int> SaveChangesAsync(CancellationToken ct = default) =>
        Context.SaveChangesAsync(ct);
}
