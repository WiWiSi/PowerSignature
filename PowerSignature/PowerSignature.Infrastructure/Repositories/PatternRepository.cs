using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class PatternRepository(AppDbContext db) : IPatternRepository
{
    public async Task<IReadOnlyList<Pattern>> GetAllAsync(CancellationToken ct) =>
        await db.Patterns.AsNoTracking().ToListAsync(ct);

    public async Task<bool> SetIsActiveAsync(Guid patternId, bool isActive, CancellationToken ct)
    {
        var partId = await db.Patterns
            .Where(x => x.Id == patternId)
            .Select(x => (Guid?)x.PartId)
            .SingleOrDefaultAsync(ct);

        if (partId is null)
        {
            return false;
        }

        var affectedRowsForPart = await db.Patterns
            .Where(x => x.PartId == partId.Value)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.IsActive, isActive), ct);

        return affectedRowsForPart > 0;
    }
}
