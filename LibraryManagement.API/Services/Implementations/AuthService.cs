using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;
using LibraryManagement.API.Entities;
using LibraryManagement.API.Repositories.Interfaces;
using LibraryManagement.API.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace LibraryManagement.API.Services.Implementations;

public class AuthService(
    IMemberRepository members,
    IJwtTokenService tokens,
    IOptions<LibrarySettings> librarySettings) : IAuthService
{
    private readonly LibrarySettings _settings = librarySettings.Value;

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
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
            Role = Constants.Roles.Member,
            MembershipStartUtc = now,
            MembershipExpiresUtc = now.AddYears(_settings.MembershipYears)
        };

        await members.AddAsync(member, ct);
        await members.SaveChangesAsync(ct);
        return BuildResponse(member);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var member = await members.GetByEmailAsync(request.Email, ct);

        // Same message for unknown email and wrong password to avoid account enumeration.
        if (member is null || !PasswordHasher.Verify(request.Password, member.PasswordHash))
            throw new UnauthorizedException("Invalid email or password.");

        if (!member.IsActive)
            throw new ForbiddenException("This account has been deactivated. Please contact the library.");

        return BuildResponse(member);
    }

    public async Task ChangePasswordAsync(int memberId, ChangePasswordRequest request, CancellationToken ct = default)
    {
        var member = await members.GetByIdAsync(memberId, ct)
                     ?? throw new NotFoundException("Member not found.");

        if (!PasswordHasher.Verify(request.CurrentPassword, member.PasswordHash))
            throw new BadRequestException("Current password is incorrect.");

        member.PasswordHash = PasswordHasher.Hash(request.NewPassword);
        await members.SaveChangesAsync(ct);
    }

    private AuthResponse BuildResponse(Member member)
    {
        var (token, expires) = tokens.CreateToken(member);
        return new AuthResponse
        {
            Token = token,
            ExpiresAtUtc = expires,
            Member = new MemberDto
            {
                Id = member.Id,
                FullName = member.FullName,
                Email = member.Email,
                Phone = member.Phone,
                Address = member.Address,
                Role = member.Role,
                IsActive = member.IsActive,
                MembershipStartUtc = member.MembershipStartUtc,
                MembershipExpiresUtc = member.MembershipExpiresUtc
            }
        };
    }
}
