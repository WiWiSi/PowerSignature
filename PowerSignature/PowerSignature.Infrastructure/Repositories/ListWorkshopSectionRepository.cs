using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class ListWorkshopSectionRepository(AppDbContext db) : IListWorkshopSectionRepository
{
    public async Task<IReadOnlyList<ListWorkshopSection>> GetAllAsync(CancellationToken ct) =>
        await db.ListWorkshopSections.AsNoTracking().ToListAsync(ct);
}