using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Interfaces;
/// <summary>
/// Сервис генерации JWT и refresh токенов
/// </summary>
public interface IJwtTokenService
{
    string CreateAccessToken(User user);

    /// <returns>refreshToken (сырой), refreshHash (для БД), expiresAt</returns>
    (string refreshToken, string refreshTokenHash, DateTimeOffset expiresAt) CreateRefreshToken();
}