using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;
using LibraryManagement.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MembersController(IMemberService members) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = Constants.Roles.Staff)]
    public async Task<ActionResult<ApiResponse<PagedResult<MemberDto>>>> GetAll([FromQuery] MemberQuery query, CancellationToken ct) =>
        Ok(ApiResponse<PagedResult<MemberDto>>.Ok(await members.GetAllAsync(query, ct)));

    /// <summary>Staff can view anyone; members can only view themselves.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<MemberDto>>> GetById(int id, CancellationToken ct)
    {
        EnsureSelfOrStaff(id);
        return Ok(ApiResponse<MemberDto>.Ok(await members.GetByIdAsync(id, ct)));
    }

    /// <summary>Creates an account with any role (e.g. a librarian). Admin only.</summary>
    [HttpPost]
    [Authorize(Roles = Constants.Roles.Admin)]
    public async Task<ActionResult<ApiResponse<MemberDto>>> Create(CreateMemberRequest request, CancellationToken ct)
    {
        var member = await members.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = member.Id }, ApiResponse<MemberDto>.Ok(member, "Member created."));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<MemberDto>>> Update(int id, UpdateMemberRequest request, CancellationToken ct)
    {
        EnsureSelfOrStaff(id);
        return Ok(ApiResponse<MemberDto>.Ok(await members.UpdateAsync(id, request, ct), "Member updated."));
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = Constants.Roles.Staff)]
    public async Task<ActionResult<ApiResponse<MemberDto>>> SetStatus(int id, SetStatusRequest request, CancellationToken ct)
    {
        // Librarians manage members, but only an admin may change an admin account.
        if (!User.IsInRole(Constants.Roles.Admin))
        {
            var target = await members.GetByIdAsync(id, ct);
            if (target.Role == Constants.Roles.Admin)
                throw new ForbiddenException("Only an admin can change an admin account.");
        }

        var member = await members.SetActiveAsync(id, request.IsActive, User.GetUserId(), ct);
        return Ok(ApiResponse<MemberDto>.Ok(member, request.IsActive ? "Member activated." : "Member deactivated."));
    }

    [HttpPatch("{id:int}/role")]
    [Authorize(Roles = Constants.Roles.Admin)]
    public async Task<ActionResult<ApiResponse<MemberDto>>> ChangeRole(int id, ChangeRoleRequest request, CancellationToken ct) =>
        Ok(ApiResponse<MemberDto>.Ok(await members.ChangeRoleAsync(id, request.Role, User.GetUserId(), ct), "Role updated."));

    [HttpPost("{id:int}/renew-membership")]
    [Authorize(Roles = Constants.Roles.Staff)]
    public async Task<ActionResult<ApiResponse<MemberDto>>> RenewMembership(int id, CancellationToken ct) =>
        Ok(ApiResponse<MemberDto>.Ok(await members.RenewMembershipAsync(id, ct), "Membership renewed."));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Constants.Roles.Admin)]
    public async Task<ActionResult<ApiResponse>> Delete(int id, CancellationToken ct)
    {
        await members.DeleteAsync(id, User.GetUserId(), ct);
        return Ok(ApiResponse.Done("Member deleted."));
    }

    private void EnsureSelfOrStaff(int id)
    {
        if (!User.IsStaff() && User.GetUserId() != id)
            throw new ForbiddenException("You can only access your own profile.");
    }
}
