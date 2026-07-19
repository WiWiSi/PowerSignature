using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class EventLogRepository(AppDbContext db, IHttpContextAccessor httpContextAccessor) : IEventLogRepository
{
    public async Task<IReadOnlyList<EventLog>> GetEventLogAsync(DateTimeOffset dateFrom, DateTimeOffset dateTo, CancellationToken ct)
    {
        var userIdRaw = httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdRaw, out var userId))
        {
            throw new UnauthorizedAccessException("User id claim is missing in JWT token.");
        }
        var dateFromUtc = dateFrom.ToUniversalTime();
        var dateToUtc = dateTo.ToUniversalTime();
        
        return await db.EventLogs
            .FromSqlInterpolated(
                $"""
                 select * from power_signature.get_event_log(
                     {userId},
                     {dateFromUtc},
                     {dateToUtc}
                 )
                 """)
            .AsNoTracking()
            .ToListAsync(ct);
    }
}
