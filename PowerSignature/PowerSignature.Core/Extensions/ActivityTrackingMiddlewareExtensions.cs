using PowerSignature.Core.Middleware;

namespace PowerSignature.Core.Extensions;

public static class ActivityTrackingMiddlewareExtensions
{
    public static IApplicationBuilder UseActivityTrackingMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<ActivityTrackingMiddleware>();
    }
}