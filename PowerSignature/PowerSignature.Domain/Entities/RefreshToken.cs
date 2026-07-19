namespace PowerSignature.Domain.Entities;

/// <summary>
/// Refresh токены (таблица power_signature.refresh_tokens)
/// </summary>
public class RefreshToken
{
    public  Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    /// <summary>
    /// Храним HASH refresh token (а не сам токен),
    /// чтобы при утечке БД нельзя было использовать refresh.
    /// </summary>
    public string TokenHash { get; set; } = null!;
    
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}