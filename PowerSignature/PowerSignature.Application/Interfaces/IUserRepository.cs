using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Interfaces;

public interface IUserRepository
{
    /// <summary>Получить пользователя по логину вместе с ролью</summary>
    Task<User?> FindByLoginWithRoleAsync(string login, CancellationToken ct);
    
    /// <summary>Получить пользователя по id вместе с ролью</summary>
    Task<User?> GetByIdWithRoleAsync(Guid id, CancellationToken ct);
    
    /// <summary>Добавить пользовательскую сессию</summary>
    Task AddUserSessionAsync(UserSession session, CancellationToken ct);

    /// <summary>Сохранить изменения (EF)</summary>
    Task SaveChangesAsync(CancellationToken ct);

    /// <summary>Обновить last_activity_at пользователя</summary>
    Task TouchLastActivityAsync(Guid userId, DateTimeOffset now, CancellationToken ct);
    
    Task<UserSession?> FindUserSessionByRefreshTokenHashAsync(string tokenHash, CancellationToken ct);
    Task<UserSession?> FindActiveUserSessionByRefreshTokenHashAsync(string tokenHash, DateTimeOffset now, CancellationToken ct);
    Task DeleteUserAsync(Guid userId, CancellationToken ct);
    Task<bool> SetIsActiveAsync(Guid userId, bool isActive, CancellationToken ct);
}
