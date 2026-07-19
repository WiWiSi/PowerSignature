using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;

namespace PowerSignature.Infrastructure.Auth;

public class JwtTokenService : IJwtTokenService
{
    private readonly JwtOptions _jwtOptions;

    public JwtTokenService(IOptions<JwtOptions> jwtOptions)
    {
        _jwtOptions = jwtOptions.Value;
    }
    public string CreateAccessToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Важно: "role" claim должен соответствовать настройкам Role-based authorization.
        var claims = new List<Claim>
        {
            // стандартные поля
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new("login", user.Login),

            // роль для [Authorize(Roles = "...")] / policies
            new(ClaimTypes.Role, user.Role.Code),

            // удобнее доставать:
            new(ClaimTypes.NameIdentifier, user.Id.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(_jwtOptions.AccessTokenMinutes),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
    public (string refreshToken, string refreshTokenHash, DateTimeOffset expiresAt) CreateRefreshToken()
    {
        // Криптографически стойкий случайный токен
        var bytes = RandomNumberGenerator.GetBytes(64);
        var refresh = Convert.ToBase64String(bytes);

        // Hash для БД (чтобы не хранить refresh в чистом виде)
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(refresh));
        var hash = Convert.ToHexString(hashBytes);

        var exp = DateTimeOffset.UtcNow.AddDays(_jwtOptions.RefreshTokenDays);
        return (refresh, hash, exp);
    }

}