using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;
using LibraryManagement.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BooksController(IBookService books) : ControllerBase
{
    /// <summary>Search / filter / sort the catalog. Public.</summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PagedResult<BookDto>>>> GetAll([FromQuery] BookQuery query, CancellationToken ct) =>
        Ok(ApiResponse<PagedResult<BookDto>>.Ok(await books.GetAllAsync(query, ct)));

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<BookDto>>> GetById(int id, CancellationToken ct) =>
        Ok(ApiResponse<BookDto>.Ok(await books.GetByIdAsync(id, ct)));

    [HttpPost]
    [Authorize(Roles = Constants.Roles.Staff)]
    public async Task<ActionResult<ApiResponse<BookDto>>> Create(BookRequest request, CancellationToken ct)
    {
        var book = await books.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = book.Id }, ApiResponse<BookDto>.Ok(book, "Book created."));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Constants.Roles.Staff)]
    public async Task<ActionResult<ApiResponse<BookDto>>> Update(int id, BookRequest request, CancellationToken ct) =>
        Ok(ApiResponse<BookDto>.Ok(await books.UpdateAsync(id, request, ct), "Book updated."));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Constants.Roles.Staff)]
    public async Task<ActionResult<ApiResponse>> Delete(int id, CancellationToken ct)
    {
        await books.DeleteAsync(id, ct);
        return Ok(ApiResponse.Done("Book deleted."));
    }
}
