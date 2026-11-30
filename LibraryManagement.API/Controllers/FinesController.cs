using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;
using LibraryManagement.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FinesController(IFineService fines) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<FineDto>>>> GetAll([FromQuery] FineQuery query, CancellationToken ct) =>
        Ok(ApiResponse<PagedResult<FineDto>>.Ok(await fines.GetAllAsync(query, User.GetUserId(), User.IsStaff(), ct)));

    /// <summary>Marks a fine as paid (no payment gateway is integrated).</summary>
    [HttpPost("{id:int}/pay")]
    public async Task<ActionResult<ApiResponse<FineDto>>> Pay(int id, CancellationToken ct) =>
        Ok(ApiResponse<FineDto>.Ok(await fines.PayAsync(id, User.GetUserId(), User.IsStaff(), ct), "Fine paid."));
}
