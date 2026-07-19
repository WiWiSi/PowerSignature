using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.DTO;
using PowerSignature.Application.Interfaces;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class AddBindingsRepository(AppDbContext db, IHttpContextAccessor httpContextAccessor) : IAddBindingsRepository
{
    public async Task ExecuteAddMachinesAsync(AddBindings request, CancellationToken ct)
    {
        var userIdRaw = httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdRaw, out var userId))
        {
            throw new UnauthorizedAccessException("User id claim is missing in JWT token.");
        }

        await db.Database.ExecuteSqlRawAsync(
            """
            select power_signature.add_bindings({0}, {1}, {2});
            """,
            [request.PMachineId, request.PMicrocontrollerId, userId],
            ct);
    }
}
