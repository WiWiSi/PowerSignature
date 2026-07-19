using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class ProblemEquipmentRepository (AppDbContext db, IHttpContextAccessor httpContextAccessor) : IProblemEquipmentRepository
{
    public async Task<IReadOnlyList<ProblemEquipment>> GetAllProblemAsync(
        CancellationToken ct,
        int idleThresholdMinutes = 30,
        int unknownCyclesHours = 24,
        int limit = 10)
    {
        var userIdRaw = httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdRaw, out var userId))
        {
            throw new UnauthorizedAccessException("User id claim is missing in JWT token.");
        }

        return await db.ProblemEquipments
            .FromSqlRaw(
                """
                SELECT *
                FROM power_signature.get_problem_equipment({0}, {1}, {2}, {3});
                """,
                userId,
                idleThresholdMinutes,
                unknownCyclesHours,
                limit)
            .AsNoTracking()
            .ToListAsync(ct);
    }
}