using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class MonitoringRegistersRepository(AppDbContext db, IHttpContextAccessor httpContextAccessor) : IMonitoringRegistersRepository
{
    public async Task<IReadOnlyList<MonitoringRegisters>> GetAllAsync(CancellationToken ct)
    {
        var userIdRaw = httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdRaw, out var userId))
        {
            throw new UnauthorizedAccessException("User id claim is missing in JWT token.");
        }
        return await db.MonitoringRegisters
            .FromSqlInterpolated(
                $"""
                 select * from power_signature.get_monitoring_registers(
                     {userId}
                 )
                 """)
            .AsNoTracking()
            .ToListAsync(ct);
    }
}