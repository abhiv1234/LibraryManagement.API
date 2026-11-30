using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;
using LibraryManagement.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LoansController(ILoanService loans) : ControllerBase
{
    /// <summary>Members see their own loans; staff see everyone's and can filter by member/book/status.</summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<LoanDto>>>> GetAll([FromQuery] LoanQuery query, CancellationToken ct) =>
        Ok(ApiResponse<PagedResult<LoanDto>>.Ok(await loans.GetAllAsync(query, User.GetUserId(), User.IsStaff(), ct)));

    /// <summary>All active loans past their due date. Staff only.</summary>
    [HttpGet("overdue")]
    [Authorize(Roles = Constants.Roles.Staff)]
    public async Task<ActionResult<ApiResponse<PagedResult<LoanDto>>>> Overdue([FromQuery] LoanQuery query, CancellationToken ct)
    {
        query.OverdueOnly = true;
        return Ok(ApiResponse<PagedResult<LoanDto>>.Ok(await loans.GetAllAsync(query, User.GetUserId(), true, ct)));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<LoanDto>>> GetById(int id, CancellationToken ct) =>
        Ok(ApiResponse<LoanDto>.Ok(await loans.GetByIdAsync(id, User.GetUserId(), User.IsStaff(), ct)));

    /// <summary>Borrow a book. Staff may pass memberId to borrow on a member's behalf.</summary>
    [HttpPost("borrow")]
    public async Task<ActionResult<ApiResponse<LoanDto>>> Borrow(BorrowRequest request, CancellationToken ct)
    {
        var memberId = User.IsStaff() && request.MemberId.HasValue ? request.MemberId.Value : User.GetUserId();
        var loan = await loans.BorrowAsync(request.BookId, memberId, ct);
        return CreatedAtAction(nameof(GetById), new { id = loan.Id }, ApiResponse<LoanDto>.Ok(loan, "Book borrowed."));
    }

    /// <summary>Check a book back in. Calculates and records any late fine. Staff only.</summary>
    [HttpPost("{id:int}/return")]
    [Authorize(Roles = Constants.Roles.Staff)]
    public async Task<ActionResult<ApiResponse<ReturnResultDto>>> Return(int id, CancellationToken ct)
    {
        var result = await loans.ReturnAsync(id, ct);
        var message = result.Fine is null
            ? "Book returned."
            : $"Book returned late. A fine of {result.Fine.Amount:0.00} was recorded.";
        return Ok(ApiResponse<ReturnResultDto>.Ok(result, message));
    }

    [HttpPost("{id:int}/renew")]
    public async Task<ActionResult<ApiResponse<LoanDto>>> Renew(int id, CancellationToken ct) =>
        Ok(ApiResponse<LoanDto>.Ok(await loans.RenewAsync(id, User.GetUserId(), User.IsStaff(), ct), "Loan renewed."));
}
