using LibraryManagement.API.Entities;

namespace LibraryManagement.API.Repositories.Interfaces;

/// <summary>
/// Thin wrapper over a DbSet. All repositories in a request share one scoped DbContext, so a single
/// <see cref="SaveChangesAsync"/> call persists every change made through any of them atomically.
/// </summary>
public interface IGenericRepository<T> where T : BaseEntity
{
    /// <summary>Query for reading (no change tracking unless <paramref name="track"/> is true).</summary>
    IQueryable<T> Query(bool track = false);

    /// <summary>Loads a tracked entity by id, or null.</summary>
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);

    Task AddAsync(T entity, CancellationToken ct = default);

    void Remove(T entity);

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
