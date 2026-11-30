using LibraryManagement.API.Entities;

namespace LibraryManagement.API.Repositories.Interfaces;

public interface IMemberRepository : IGenericRepository<Member>
{
    /// <summary>Case-insensitive lookup (emails are stored lower-cased). Returns a tracked entity.</summary>
    Task<Member?> GetByEmailAsync(string email, CancellationToken ct = default);

    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
}
