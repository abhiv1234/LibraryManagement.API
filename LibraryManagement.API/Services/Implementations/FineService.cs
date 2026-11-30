using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;
using LibraryManagement.API.Entities;
using LibraryManagement.API.Repositories.Interfaces;
using LibraryManagement.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.API.Services.Implementations;

public class FineService(IGenericRepository<Fine> fines) : IFineService
{
    public async Task<PagedResult<FineDto>> GetAllAsync(
        FineQuery query, int requesterId, bool isStaff, CancellationToken ct = default)
    {
        var q = fines.Query();

        if (!isStaff)
            q = q.Where(f => f.MemberId == requesterId);
        else if (query.MemberId.HasValue)
            q = q.Where(f => f.MemberId == query.MemberId.Value);

        if (query.IsPaid.HasValue) q = q.Where(f => f.IsPaid == query.IsPaid.Value);

        return await q.OrderByDescending(f => f.CreatedAtUtc)
            .Select(Mappings.FineProjection)
            .ToPagedAsync(query.Page, query.PageSize, ct);
    }

    public async Task<FineDto> PayAsync(int fineId, int requesterId, bool isStaff, CancellationToken ct = default)
    {
        var fine = await fines.GetByIdAsync(fineId, ct) ?? throw new NotFoundException($"Fine {fineId} not found.");

        if (!isStaff && fine.MemberId != requesterId)
            throw new ForbiddenException("You can only pay your own fines.");

        if (fine.IsPaid)
            throw new ConflictException("This fine has already been paid.");

        fine.IsPaid = true;
        fine.PaidAtUtc = DateTime.UtcNow;
        await fines.SaveChangesAsync(ct);

        return await fines.Query().Where(f => f.Id == fineId).Select(Mappings.FineProjection).FirstAsync(ct);
    }
}
