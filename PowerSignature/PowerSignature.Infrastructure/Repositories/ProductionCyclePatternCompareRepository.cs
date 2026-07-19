using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class ProductionCyclePatternCompareRepository(AppDbContext db, IHttpContextAccessor httpContextAccessor)
    : IProductionCyclePatternCompareRepository
{
    public async Task<ProductionCyclePatternCompare?> GetByProductionCycleIdAsync(
        Guid productionCycleId,
        CancellationToken ct)
    {
        var userId = GetCurrentUserId();

        return await db.ProductionCyclePatternCompares
            .FromSqlInterpolated($@"
                SELECT *
                FROM power_signature.get_pattern_all_info({userId})
            ")
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ProductionCycleId == productionCycleId, ct);
    }

    public async Task<IReadOnlyList<ProductionCyclePatternCompare>> GetAllByProductionCycleAsync(
        CancellationToken ct)
    {
        var userId = GetCurrentUserId();

        return await db.ProductionCyclePatternCompares
            .FromSqlInterpolated($@"
                SELECT *
                FROM power_signature.get_pattern_all_info({userId})
            ")
            .AsNoTracking()
            .ToListAsync(ct);
    }

    private Guid GetCurrentUserId()
    {
        var userIdRaw = httpContextAccessor.HttpContext?
            .User
            .FindFirst(ClaimTypes.NameIdentifier)?
            .Value;

        if (!Guid.TryParse(userIdRaw, out var userId))
        {
            throw new UnauthorizedAccessException("User id claim is missing in JWT token.");
        }

        return userId;
    }
        
}
