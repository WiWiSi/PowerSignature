using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class WaitingMachineRepository(AppDbContext db) : IWaitingMachineRepository
{
    public async Task<IReadOnlyList<WaitingMachine>> GetAllAsync(CancellationToken ct) =>
        await db.WaitingMachines.AsNoTracking().ToListAsync(ct);
}