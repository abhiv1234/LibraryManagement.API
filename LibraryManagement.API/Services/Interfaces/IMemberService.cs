using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;

namespace LibraryManagement.API.Services.Interfaces;

public interface IMemberService
{
    Task<PagedResult<MemberDto>> GetAllAsync(MemberQuery query, CancellationToken ct = default);
    Task<MemberDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<MemberDto> CreateAsync(CreateMemberRequest request, CancellationToken ct = default);
    Task<MemberDto> UpdateAsync(int id, UpdateMemberRequest request, CancellationToken ct = default);
    Task<MemberDto> SetActiveAsync(int id, bool isActive, int actingMemberId, CancellationToken ct = default);
    Task<MemberDto> ChangeRoleAsync(int id, string role, int actingMemberId, CancellationToken ct = default);
    Task<MemberDto> RenewMembershipAsync(int id, CancellationToken ct = default);
    Task DeleteAsync(int id, int actingMemberId, CancellationToken ct = default);
}
