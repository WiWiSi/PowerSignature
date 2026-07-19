using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class WorkshopRepository (AppDbContext db) : IWorkshopRepository
{
    public async Task<IReadOnlyList<Workshop>> GetAllAsync(CancellationToken ct) =>
        await db.Workshops.AsNoTracking().ToListAsync(ct);
}