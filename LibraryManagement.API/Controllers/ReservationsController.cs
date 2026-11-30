using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;
using LibraryManagement.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReservationsController(IReservationService reservations) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<ReservationDto>>>> GetAll([FromQuery] ReservationQuery query, CancellationToken ct) =>
        Ok(ApiResponse<PagedResult<ReservationDto>>.Ok(
            await reservations.GetAllAsync(query, User.GetUserId(), User.IsStaff(), ct)));

    /// <summary>Join the queue for a book that has no free copies. Staff may pass memberId.</summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<ReservationDto>>> Reserve(ReserveRequest request, CancellationToken ct)
    {
        var memberId = User.IsStaff() && request.MemberId.HasValue ? request.MemberId.Value : User.GetUserId();
        var reservation = await reservations.ReserveAsync(request.BookId, memberId, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<ReservationDto>.Ok(reservation, "Book reserved."));
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<ApiResponse<ReservationDto>>> Cancel(int id, CancellationToken ct) =>
        Ok(ApiResponse<ReservationDto>.Ok(
            await reservations.CancelAsync(id, User.GetUserId(), User.IsStaff(), ct), "Reservation cancelled."));
}
