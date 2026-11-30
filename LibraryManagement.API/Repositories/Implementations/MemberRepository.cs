using LibraryManagement.API.Data;
using LibraryManagement.API.Entities;
using LibraryManagement.API.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.API.Repositories.Implementations;

public class MemberRepository(LibraryDbContext context) : GenericRepository<Member>(context), IMemberRepository
{
    public Task<Member?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return Set.FirstOrDefaultAsync(m => m.Email == normalized, ct);
    }

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return Set.AnyAsync(m => m.Email == normalized, ct);
    }
}
