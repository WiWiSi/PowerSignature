using Microsoft.Extensions.Options;
using PowerSignature.Application.DTO;
using PowerSignature.Application.Exceptions;
using PowerSignature.Application.Services;
using PowerSignature.Core.Abstractions;
using PowerSignature.Infrastructure.Auth;

namespace PowerSignature.Core.Endpoints.Auth;

public sealed class AuthEndpoints : IEndpointModule
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/auth").WithTags("Auth");

        group.MapPost("/login", async (
                HttpContext ctx,
                AuthService auth,
                IOptions<JwtOptions> jwtOptions,
                LoginRequest req,
                CancellationToken ct) =>
            {
                try
                {
                    var res = await auth.LoginAsync(req, ct);
                    if (res is null)
                    {
                        return Results.Unauthorized();
                    }

                    ctx.Response.Cookies.Append(
                        "refreshToken",
                        res.RefreshToken,
                        new CookieOptions
                        {
                            HttpOnly = true,
                            Secure = false,
                            SameSite = SameSiteMode.Lax,
                            Expires = DateTimeOffset.UtcNow.AddDays(jwtOptions.Value.RefreshTokenDays)
                        });

                    return Results.Ok(new LoginResponseDto(
                        res.UserId,
                        res.LastName,
                        res.FirstName,
                        res.Surname,
                        res.RoleName,
                        res.RoleCode,
                        res.AccessToken));
                }
                catch (AccountBlockedException ex)
                {
                    return Results.Json(new ErrorResponseDto(false, ex.Message), statusCode: StatusCodes.Status403Forbidden);
                }
            })
            .AllowAnonymous()
            .WithSummary("Выполняет вход пользователя в систему и возвращает JWT-токен.")
            .WithDescription("Проверяет логин и пароль, выдает токен доступа и сохраняет токен обновления в защищенной cookie.")
            .Produces<LoginResponseDto>(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapPost("/refresh", async (
                HttpContext ctx,
                AuthService auth,
                IOptions<JwtOptions> jwtOptions,
                CancellationToken ct) =>
            {
                if (!ctx.Request.Cookies.TryGetValue("refreshToken", out var refresh))
                {
                    return Results.Unauthorized();
                }

                try
                {
                    var res = await auth.RefreshAsync(refresh, ct);
                    if (res is null)
                    {
                        return Results.Unauthorized();
                    }

                    ctx.Response.Cookies.Append(
                        "refreshToken",
                        res.RefreshToken,
                        new CookieOptions
                        {
                            HttpOnly = true,
                            Secure = false,
                            SameSite = SameSiteMode.Lax,
                            Expires = DateTimeOffset.UtcNow.AddDays(jwtOptions.Value.RefreshTokenDays)
                        });

                    return Results.Ok(new RefreshTokenResponseDto(res.AccessToken));
                }
                catch (AccountBlockedException ex)
                {
                    ctx.Response.Cookies.Delete("refreshToken");
                    return Results.Json(new ErrorResponseDto(false, ex.Message), statusCode: StatusCodes.Status403Forbidden);
                }
            })
            .AllowAnonymous()
            .WithSummary("Обновляет JWT-токен доступа по токену обновления.")
            .WithDescription("Использует токен обновления из cookie, выдает новый токен доступа и ротирует refresh token.")
            .Produces<RefreshTokenResponseDto>(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapPost("/logout", async (HttpContext ctx, AuthService auth, CancellationToken ct) =>
            {
                if (ctx.Request.Cookies.TryGetValue("refreshToken", out var refresh))
                {
                    await auth.LogoutAsync(refresh, ct);
                }

                ctx.Response.Cookies.Delete("refreshToken");
                return Results.NoContent();
            })
            .AllowAnonymous()
            .WithSummary("Завершает текущую пользовательскую сессию.")
            .WithDescription("Отзывает токен обновления, если он найден в cookie, и очищает cookie на клиенте.")
            .Produces(StatusCodes.Status204NoContent);
    }
}
