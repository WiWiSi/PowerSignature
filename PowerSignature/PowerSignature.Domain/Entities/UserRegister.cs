using System.ComponentModel.DataAnnotations.Schema;

namespace PowerSignature.Domain.Entities;

public class UserRegister
{
    public Guid Id { get; set; }
    public string LastName { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string? Surname { get; set; }
    public string Code { get; set; } = null!;
    public string RoleName { get; set; } = null!;
    
    [Column(TypeName = "jsonb")]
    public List<string>? WorkshopSection { get; set; } = [];
    
    /// <summary>
    /// Обновляется при успешном входе
    /// </summary>
    public DateTimeOffset? LastLoginAt { get; set; }

    /// <summary>
    /// Обновляется при любом запросе пользователя
    /// </summary>
    public DateTimeOffset? LastActivityAt { get; set; }

    public string Status { get; set; } = null!;
}