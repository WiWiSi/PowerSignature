using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql;
using PowerSignature.Infrastructure.Postgresql.QueryModels;

namespace PowerSignature.Infrastructure.Repositories;

public sealed class AddUnknownCyclePatternRepository(AppDbContext db) : IAddUnknownCyclePatternRepository
{
    public async Task<(bool Found, string? RawUri)> GetProductionCycleRawUriAsync(Guid productionCycleId, CancellationToken ct)
    {
        var item = await db.Set<ProductionCycleRawUriLookup>()
            .FromSqlRaw(
                """
                select id, raw_uri
                from power_signature.production_cycles
                where id = {0}
                """,
                productionCycleId)
            .AsNoTracking()
            .SingleOrDefaultAsync(ct);

        return item is null ? (false, null) : (true, item.RawUri);
    }

    public async Task<ExistingPartPatternSeedDto?> GetExistingPartPatternSeedAsync(Guid partId, CancellationToken ct)
    {
        var item = await db.Set<ExistingPartPatternSeedLookup>()
            .FromSqlRaw(
                """
                select p.part_id, part.code as part_code, p.machine_id
                from power_signature.patterns p
                join power_signature.parts part on part.id = p.part_id
                where p.part_id = {0}
                order by p.created_at desc
                limit 1
                """,
                partId)
            .AsNoTracking()
            .SingleOrDefaultAsync(ct);

        if (item is null)
        {
            return null;
        }

        return new ExistingPartPatternSeedDto
        {
            PartId = item.PartId,
            PartCode = item.PartCode,
            MachineId = item.MachineId
        };
    }

    public async Task<int> GetNextPatternVersionAsync(Guid partId, string normalizedPartCode, CancellationToken ct)
    {
        var rawUris = await db.Set<PatternRawUriLookup>()
            .FromSqlRaw(
                """
                select raw_uri
                from power_signature.patterns
                where part_id = {0}
                """,
                partId)
            .AsNoTracking()
            .Select(x => x.RawUri)
            .ToListAsync(ct);

        var prefix = $"{normalizedPartCode}_v";
        var maxVersion = 0;

        foreach (var rawUri in rawUris)
        {
            if (string.IsNullOrWhiteSpace(rawUri))
            {
                continue;
            }

            var fileName = Path.GetFileNameWithoutExtension(rawUri.Replace('\\', '/'));
            if (!fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var suffix = fileName[prefix.Length..];
            if (int.TryParse(suffix, out var version) && version > maxVersion)
            {
                maxVersion = version;
            }
        }

        return maxVersion + 1;
    }

    public async Task<Guid> CreatePatternAndAttachToProductionCycleAsync(
        Guid partId,
        Guid machineId,
        Guid createdByUserId,
        string rawUri,
        Guid productionCycleId,
        CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var pattern = new Pattern
        {
            Id = Guid.NewGuid(),
            PartId = partId,
            MachineId = machineId,
            CreatedByUserId = createdByUserId,
            CreatedAt = DateTimeOffset.UtcNow,
            RawUri = rawUri,
            IsActive = true
        };

        db.Patterns.Add(pattern);
        await db.SaveChangesAsync(ct);

        var updatedRows = await db.Database.ExecuteSqlRawAsync(
            """
            update power_signature.production_cycles
            set pattern_id = {0}
            where id = {1}
            """,
            [pattern.Id, productionCycleId],
            ct);

        if (updatedRows == 0)
        {
            throw new FileNotFoundException($"Production cycle '{productionCycleId}' was not found.");
        }

        await transaction.CommitAsync(ct);
        return pattern.Id;
    }
}
