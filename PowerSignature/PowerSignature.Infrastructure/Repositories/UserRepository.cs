using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> FindByLoginWithRoleAsync(string login, CancellationToken ct) =>
        db.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Login == login, ct);

    public Task<User?> GetByIdWithRoleAsync(Guid id, CancellationToken ct) =>
        db.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task AddUserSessionAsync(UserSession session, CancellationToken ct)
    {
        db.UserSessions.Add(session);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    public async Task TouchLastActivityAsync(Guid userId, DateTimeOffset now, CancellationToken ct)
    {
        // Обновляем last_activity_at без загрузки всей сущности (быстрее).
        await db.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.LastActivityAt, now), ct);
    }
    public Task<UserSession?> FindUserSessionByRefreshTokenHashAsync(string tokenHash, CancellationToken ct) =>
        db.UserSessions.FirstOrDefaultAsync(s => s.RefreshTokenHash == tokenHash, ct);

    public Task<UserSession?> FindActiveUserSessionByRefreshTokenHashAsync(
        string tokenHash,
        DateTimeOffset now,
        CancellationToken ct) =>
        db.UserSessions.FirstOrDefaultAsync(
            s => s.RefreshTokenHash == tokenHash && s.RevokedAt == null && s.ExpiresAt > now,
            ct);

    public Task DeleteUserAsync(Guid userId, CancellationToken ct) =>
        db.Database.ExecuteSqlRawAsync(
            """
            select power_signature.delete_users({0});
            """,
            [userId],
            ct);
    
    public async Task<bool> SetIsActiveAsync(Guid userId, bool isActive, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var affectedRows = await db.Users
            .Where(x => x.Id == userId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.IsActive, isActive), ct);

        if (affectedRows == 0)
        {
            await transaction.RollbackAsync(ct);
            return false;
        }

        if (!isActive)
        {
            var revokedAt = DateTimeOffset.UtcNow;

            await db.UserSessions
                .Where(x => x.UserId == userId && x.RevokedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.RevokedAt, revokedAt)
                    .SetProperty(x => x.RevokeReason, "user_banned"), ct);
        }

        await transaction.CommitAsync(ct);
        return affectedRows > 0;
    }
    
}
