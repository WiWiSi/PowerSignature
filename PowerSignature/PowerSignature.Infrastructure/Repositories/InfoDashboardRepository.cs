using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class InfoDashboardRepository (AppDbContext db, IHttpContextAccessor httpContextAccessor) : IInfoDashboardRepository
{
    public async Task<IReadOnlyList<InfoDashboard>> GetInfoDashboardAsync(CancellationToken ct)
    {
        var userIdRaw = httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdRaw, out var userId))
        {
            throw new UnauthorizedAccessException("User id claim is missing in JWT token.");
        }

        return await db.InfoDashboards
            .FromSqlInterpolated(
                $"""
                 select * from power_signature.info_dashboards({userId})
                 """)
            .AsNoTracking()
            .ToListAsync(ct);
    }
}