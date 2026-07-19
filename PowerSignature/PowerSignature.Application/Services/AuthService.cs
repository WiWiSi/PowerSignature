using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using PowerSignature.Application.DTO;
using PowerSignature.Application.Exceptions;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Services;

/// <summary>
/// Бизнес-логика авторизации. Тут нет прямой работы с EF-запросами.
/// Только use-case: login/refresh/logout.
/// </summary>
public class AuthService
{
    private readonly IUserRepository _repo;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenService _jwt;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuthService(
        IUserRepository repo,
        IPasswordHasher hasher,
        IJwtTokenService jwt,
        IHttpContextAccessor httpContextAccessor)
    {
        _repo = repo;
        _hasher = hasher;
        _jwt = jwt;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest req, CancellationToken ct)
    {
        var user = await _repo.FindByLoginWithRoleAsync(req.Login, ct);
        if (user is null)
            return null;

        if (!user.IsActive)
            throw new AccountBlockedException();

        if (!_hasher.Verify(req.Password, user.PasswordHash))
            return null;

        var now = DateTimeOffset.UtcNow;
        var access = _jwt.CreateAccessToken(user);
        var (refresh, refreshHash, exp) = _jwt.CreateRefreshToken();
        var sessionMetadata = GetCurrentSessionMetadata();

        await _repo.AddUserSessionAsync(new UserSession
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            RefreshTokenHash = refreshHash,
            CreatedAt = now,
            ExpiresAt = exp,
            LastUsedAt = null,
            RevokedAt = null,
            RevokeReason = null,
            IpAddress = sessionMetadata.IpAddress,
            UserAgent = sessionMetadata.UserAgent,
            DeviceName = sessionMetadata.DeviceName,
            RefreshTokenVersion = 1
        }, ct);

        await _repo.SaveChangesAsync(ct);

        return new AuthResponse(
            user.Id,
            user.LastName,
            user.FirstName,
            user.Surname,
            user.Role.Name,
            user.Role.Code,
            access,
            refresh);
    }

    public async Task<AuthResponse?> RefreshAsync(string refreshToken, CancellationToken ct)
    {
        var hash = Sha256Hex(refreshToken);
        var now = DateTimeOffset.UtcNow;

        var session = await _repo.FindActiveUserSessionByRefreshTokenHashAsync(hash, now, ct);
        if (session is null)
            return null;

        var user = await _repo.GetByIdWithRoleAsync(session.UserId, ct);
        if (user is null)
            return null;

        if (!user.IsActive)
            throw new AccountBlockedException();

        var access = _jwt.CreateAccessToken(user);
        var (newRefresh, newRefreshHash, exp) = _jwt.CreateRefreshToken();

        session.RefreshTokenHash = newRefreshHash;
        session.LastUsedAt = now;
        session.ExpiresAt = exp;
        session.RefreshTokenVersion += 1;

        await _repo.SaveChangesAsync(ct);

        return new AuthResponse(
            user.Id,
            user.LastName,
            user.FirstName,
            user.Surname,
            user.Role.Name,
            user.Role.Code,
            access,
            newRefresh);
    }

    public async Task<bool> LogoutAsync(string refreshToken, CancellationToken ct)
    {
        var hash = Sha256Hex(refreshToken);
        var session = await _repo.FindUserSessionByRefreshTokenHashAsync(hash, ct);
        if (session is null || session.RevokedAt is not null)
            return false;

        session.RevokedAt = DateTimeOffset.UtcNow;
        session.RevokeReason = "logout";

        await _repo.SaveChangesAsync(ct);
        return true;
    }

    private SessionMetadata GetCurrentSessionMetadata()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        var userAgent = httpContext?.Request.Headers.UserAgent.ToString();

        return new SessionMetadata(
            GetIpAddress(httpContext),
            string.IsNullOrWhiteSpace(userAgent) ? null : userAgent,
            DetectDeviceName(userAgent));
    }

    private static string Sha256Hex(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes);
    }

    private static string? GetIpAddress(HttpContext? httpContext)
    {
        if (httpContext is null)
            return null;

        var forwardedFor = httpContext.Request.Headers["X-Forwarded-For"].ToString();
        if (!string.IsNullOrWhiteSpace(forwardedFor))
            return forwardedFor.Split(',')[0].Trim();

        return httpContext.Connection.RemoteIpAddress?.ToString();
    }

    private static string? DetectDeviceName(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
            return null;

        if (userAgent.Contains("Android", StringComparison.OrdinalIgnoreCase))
            return "Android";
        if (userAgent.Contains("iPhone", StringComparison.OrdinalIgnoreCase))
            return "iPhone";
        if (userAgent.Contains("Windows", StringComparison.OrdinalIgnoreCase))
            return "Windows";
        if (userAgent.Contains("Firefox", StringComparison.OrdinalIgnoreCase))
            return "Firefox";
        if (userAgent.Contains("Chrome", StringComparison.OrdinalIgnoreCase))
            return "Chrome";
        if (userAgent.Contains("Safari", StringComparison.OrdinalIgnoreCase))
            return "Safari";

        return null;
    }

    private sealed record SessionMetadata(string? IpAddress, string? UserAgent, string? DeviceName);
}
