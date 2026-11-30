using LibraryManagement.API.DTOs;
using LibraryManagement.API.Entities;

namespace LibraryManagement.API.Services.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task ChangePasswordAsync(int memberId, ChangePasswordRequest request, CancellationToken ct = default);
}

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAtUtc) CreateToken(Member member);
}
