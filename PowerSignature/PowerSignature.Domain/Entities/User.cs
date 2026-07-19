namespace PowerSignature.Domain.Entities;

public class User
{
    public Guid Id { get; set; }
    public string Login { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string? Surname { get; set; }
    public Guid RoleId { get; set; }
    public Role Role { get; set; } = null!;
    /// <summary>
    /// Обновляется при успешном входе
    /// </summary>
    public DateTimeOffset? LastLoginAt { get; set; }

    /// <summary>
    /// Обновляется при любом запросе пользователя
    /// </summary>
    public DateTimeOffset? LastActivityAt { get; set; }
    public bool IsActive { get; set; }
}