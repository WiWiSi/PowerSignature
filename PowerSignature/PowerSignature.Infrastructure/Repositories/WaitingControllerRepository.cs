using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class WaitingControllerRepository(AppDbContext db) : IWaitingControllerRepository
{
    public async Task<IReadOnlyList<WaitingСontroller>> GetAllAsync(CancellationToken ct) => 
        await db.WaitingСontrollers.AsNoTracking().ToListAsync(ct);
}