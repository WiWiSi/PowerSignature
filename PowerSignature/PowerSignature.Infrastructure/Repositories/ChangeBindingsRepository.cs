using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.DTO;
using PowerSignature.Application.Interfaces;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class ChangeBindingsRepository (AppDbContext db, IHttpContextAccessor httpContextAccessor) : IChangeBindingsRepository
{
    public async Task  ChangeBindingAsync(ChangeBindings request, CancellationToken ct)
    {
        var userIdRaw = httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdRaw, out var userId))
        {
            throw new UnauthorizedAccessException("User id claim is missing in JWT token.");
        }

        await db.Database.ExecuteSqlRawAsync(
            """
            select power_signature.change_bindings({0}, {1}, {2}, {3});
            """,
            [request.PId, request.PMachineId, request.PMicrocontrollerId, userId],
            ct);
    }
}