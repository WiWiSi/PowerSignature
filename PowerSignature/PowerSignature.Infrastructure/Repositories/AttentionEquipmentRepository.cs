using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class AttentionEquipmentRepository(AppDbContext db, IHttpContextAccessor httpContextAccessor) : IAttentionEquipmentRepository
{
    public async Task<IReadOnlyList<AttentionEquipment>> GetAttentionEquipmentAsync(CancellationToken ct)
    {
        var userIdRaw = httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdRaw, out var userId))
        {
            throw new UnauthorizedAccessException("User id claim is missing in JWT token.");
        }

        return await db.AttentionEquipments
            .FromSqlInterpolated(
            $"""
            select * from power_signature.get_attention_equipment({userId})
            """)
            .AsNoTracking()
            .ToListAsync(ct);
    }
}
