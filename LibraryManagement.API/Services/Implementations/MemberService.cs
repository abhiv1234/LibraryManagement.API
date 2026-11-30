using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;
using LibraryManagement.API.Entities;
using LibraryManagement.API.Repositories.Interfaces;
using LibraryManagement.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LibraryManagement.API.Services.Implementations;

public class MemberService(
    IMemberRepository members,
    IGenericRepository<Loan> loans,
    IGenericRepository<Fine> fines,
    IGenericRepository<Reservation> reservations,
    IOptions<LibrarySettings> librarySettings) : IMemberService
{
    private readonly LibrarySettings _settings = librarySettings.Value;

    public async Task<PagedResult<MemberDto>> GetAllAsync(MemberQuery query, CancellationToken ct = default)
    {
        var q = members.Query();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(m => m.FullName.Contains(s) || m.Email.Contains(s));
        }

        if (query.IsActive.HasValue) q = q.Where(m => m.IsActive == query.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(query.Role)) q = q.Where(m => m.Role == query.Role);

        return await q.OrderBy(m => m.FullName)
            .Select(Mappings.MemberProjection)
            .ToPagedAsync(query.Page, query.PageSize, ct);
    }

    public async Task<MemberDto> GetByIdAsync(int id, CancellationToken ct = default) =>
        await members.Query().Where(m => m.Id == id).Select(Mappings.MemberProjection).FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException($"Member {id} not found.");

    public async Task<MemberDto> CreateAsync(CreateMemberRequest request, CancellationToken ct = default)
    {
        var role = ValidateRole(request.Role);

        if (await members.EmailExistsAsync(request.Email, ct))
            throw new ConflictException("An account with this email already exists.");

        var now = DateTime.UtcNow;
        var member = new Member
        {
            FullName = request.FullName.Trim(),
            Email = request.Email.Trim().ToLowerInvariant(),
            PasswordHash = PasswordHasher.Hash(request.Password),
            Phone = request.Phone?.Trim(),
            Address = request.Address?.Trim(),
            Role = role,
            MembershipStartUtc = now,
            MembershipExpiresUtc = now.AddYears(_settings.MembershipYears)
        };

        await members.AddAsync(member, ct);
        await members.SaveChangesAsync(ct);
        return await GetByIdAsync(member.Id, ct);
    }

    public async Task<MemberDto> UpdateAsync(int id, UpdateMemberRequest request, CancellationToken ct = default)
    {
        var member = await members.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Member {id} not found.");

        member.FullName = request.FullName.Trim();
        member.Phone = request.Phone?.Trim();
        member.Address = request.Address?.Trim();

        await members.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<MemberDto> SetActiveAsync(int id, bool isActive, int actingMemberId, CancellationToken ct = default)
    {
        if (id == actingMemberId && !isActive)
            throw new BusinessRuleException("You cannot deactivate your own account.");

        var member = await members.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Member {id} not found.");
        member.IsActive = isActive;
        await members.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<MemberDto> ChangeRoleAsync(int id, string role, int actingMemberId, CancellationToken ct = default)
    {
        if (id == actingMemberId)
            throw new BusinessRuleException("You cannot change your own role.");

        var validRole = ValidateRole(role);
        var member = await members.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Member {id} not found.");
        member.Role = validRole;
        await members.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<MemberDto> RenewMembershipAsync(int id, CancellationToken ct = default)
    {
        var member = await members.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Member {id} not found.");

        // Extend from the current expiry if still valid, otherwise from today.
        var from = member.MembershipExpiresUtc > DateTime.UtcNow ? member.MembershipExpiresUtc : DateTime.UtcNow;
        member.MembershipExpiresUtc = from.AddYears(_settings.MembershipYears);

        await members.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, int actingMemberId, CancellationToken ct = default)
    {
        if (id == actingMemberId)
            throw new BusinessRuleException("You cannot delete your own account.");

        var member = await members.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Member {id} not found.");

        var hasHistory = await loans.Query().AnyAsync(l => l.MemberId == id, ct)
                         || await fines.Query().AnyAsync(f => f.MemberId == id, ct)
                         || await reservations.Query().AnyAsync(r => r.MemberId == id, ct);
        if (hasHistory)
            throw new ConflictException("This member has borrowing history. Deactivate the account instead of deleting it.");

        members.Remove(member);
        await members.SaveChangesAsync(ct);
    }

    private static string ValidateRole(string role)
    {
        var match = Constants.Roles.All.FirstOrDefault(r => r.Equals(role?.Trim(), StringComparison.OrdinalIgnoreCase));
        return match ?? throw new BadRequestException(
            $"Invalid role '{role}'. Allowed roles: {string.Join(", ", Constants.Roles.All)}.");
    }
}
