using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;
using LibraryManagement.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController(ICategoryService categories) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PagedResult<CategoryDto>>>> GetAll([FromQuery] NameQuery query, CancellationToken ct) =>
        Ok(ApiResponse<PagedResult<CategoryDto>>.Ok(await categories.GetAllAsync(query, ct)));

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> GetById(int id, CancellationToken ct) =>
        Ok(ApiResponse<CategoryDto>.Ok(await categories.GetByIdAsync(id, ct)));

    [HttpPost]
    [Authorize(Roles = Constants.Roles.Staff)]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> Create(CategoryRequest request, CancellationToken ct)
    {
        var category = await categories.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = category.Id }, ApiResponse<CategoryDto>.Ok(category, "Category created."));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Constants.Roles.Staff)]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> Update(int id, CategoryRequest request, CancellationToken ct) =>
        Ok(ApiResponse<CategoryDto>.Ok(await categories.UpdateAsync(id, request, ct), "Category updated."));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Constants.Roles.Staff)]
    public async Task<ActionResult<ApiResponse>> Delete(int id, CancellationToken ct)
    {
        await categories.DeleteAsync(id, ct);
        return Ok(ApiResponse.Done("Category deleted."));
    }
}
