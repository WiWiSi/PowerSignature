using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class EquipmentRegisterRepository(AppDbContext db) : IEquipmentRegisterRepository
{
    public async Task<IReadOnlyList<EquipmentRegister>> GetAllAsync(CancellationToken ct) =>
        await db.EquipmentRegisters.AsNoTracking().ToListAsync(ct); 
}