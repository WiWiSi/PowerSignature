using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class RoleRepository(AppDbContext db) : IRoleRepository
{
    public async Task<IReadOnlyList<Role>> GetAllAsync(CancellationToken ct) =>
        await db.Roles
            .AsNoTracking()
            .Where(r => r.Code.ToLower() != "admin")
            .ToListAsync(ct);
}
