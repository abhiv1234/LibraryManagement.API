using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;
using LibraryManagement.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthorsController(IAuthorService authors) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PagedResult<AuthorDto>>>> GetAll([FromQuery] NameQuery query, CancellationToken ct) =>
        Ok(ApiResponse<PagedResult<AuthorDto>>.Ok(await authors.GetAllAsync(query, ct)));

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<AuthorDto>>> GetById(int id, CancellationToken ct) =>
        Ok(ApiResponse<AuthorDto>.Ok(await authors.GetByIdAsync(id, ct)));

    [HttpPost]
    [Authorize(Roles = Constants.Roles.Staff)]
    public async Task<ActionResult<ApiResponse<AuthorDto>>> Create(AuthorRequest request, CancellationToken ct)
    {
        var author = await authors.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = author.Id }, ApiResponse<AuthorDto>.Ok(author, "Author created."));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Constants.Roles.Staff)]
    public async Task<ActionResult<ApiResponse<AuthorDto>>> Update(int id, AuthorRequest request, CancellationToken ct) =>
        Ok(ApiResponse<AuthorDto>.Ok(await authors.UpdateAsync(id, request, ct), "Author updated."));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Constants.Roles.Staff)]
    public async Task<ActionResult<ApiResponse>> Delete(int id, CancellationToken ct)
    {
        await authors.DeleteAsync(id, ct);
        return Ok(ApiResponse.Done("Author deleted."));
    }
}
