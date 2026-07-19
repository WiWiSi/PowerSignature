using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class UserRegisterRepository(AppDbContext db) : IUserRegisterRepository
{
    public async Task<IReadOnlyList<UserRegister>> GetAllAsync(CancellationToken ct) =>
        await db.UserRegisters.AsNoTracking().ToListAsync(ct);
}