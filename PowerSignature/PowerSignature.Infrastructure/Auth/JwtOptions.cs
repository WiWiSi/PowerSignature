namespace PowerSignature.Infrastructure.Auth;

/// <summary>
/// Настройки JWT из appsettings.json
/// </summary>
public class JwtOptions
{
    public string Issuer { get; set; } = null!;
    public string Audience { get; set; } = null!;

    /// <summary>
    /// Секретная строка (минимум 32 байта).
    /// Лучше хранить в env переменной.
    /// </summary>
    public string SigningKey { get; set; } = null!;

    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 30;
}