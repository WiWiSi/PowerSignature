using System.Security.Claims;
using PowerSignature.Application.Interfaces;

namespace PowerSignature.Core.Middleware;

public sealed class ActivityTrackingMiddleware
{
    private readonly RequestDelegate _next;
    public ActivityTrackingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        if (ctx.User?.Identity?.IsAuthenticated == true)
        {
            var userIdStr = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (Guid.TryParse(userIdStr, out var userId))
            {
                var repo = ctx.RequestServices.GetRequiredService<IUserRepository>();
                await repo.TouchLastActivityAsync(userId, DateTimeOffset.UtcNow, ctx.RequestAborted);
            }
            
        }
        await _next(ctx);
    }
}