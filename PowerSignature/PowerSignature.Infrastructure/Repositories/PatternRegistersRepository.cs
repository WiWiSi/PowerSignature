using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class PatternRegistersRepository(AppDbContext db) : IPatternRegistersRepository
{
    public async Task<IReadOnlyList<PatternRegister>> GetAllAsync(CancellationToken ct) =>
        await db.PatternRegisters.AsNoTracking().ToListAsync(ct); 
}