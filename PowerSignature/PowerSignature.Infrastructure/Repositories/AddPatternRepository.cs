using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Infrastructure.Postgresql;
using PowerSignature.Infrastructure.Postgresql.QueryModels;

namespace PowerSignature.Infrastructure.Repositories;

public sealed class AddPatternRepository(AppDbContext db) : IAddPatternRepository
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

    public async Task<bool> MachineExistsAsync(Guid machineId, CancellationToken ct)
    {
        return await db.Set<MachineLookup>()
            .FromSqlRaw(
                """
                select id
                from power_signature.machines
                where id = {0}
                """,
                machineId)
            .AsNoTracking()
            .AnyAsync(ct);
    }

    public async Task<int> GetNextPatternVersionAsync(string partCode, string normalizedPartCode, CancellationToken ct)
    {
        var rawUris = await db.Set<PatternRawUriLookup>()
            .FromSqlRaw(
                """
                select p.raw_uri
                from power_signature.patterns p
                join power_signature.parts part on part.id = p.part_id
                where lower(part.code) = lower({0})
                """,
                partCode)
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

    public async Task<(Guid PartId, Guid PatternId)> AddPatternAsync(
        string partName,
        string partCode,
        string? partDescription,
        Guid? machineId,
        Guid createdByUserId,
        string rawUri,
        bool deactivatePrevious,
        CancellationToken ct)
    {
        var result = await db.Set<AddPatternDbResult>()
            .FromSqlRaw(
                """
                select *
                from power_signature.add_pattern({0}, {1}, {2}, {3}, {4}, {5}, {6})
                """,
                partName,
                partCode,
                partDescription,
                machineId,
                createdByUserId,
                rawUri,
                deactivatePrevious)
            .AsNoTracking()
            .SingleAsync(ct);

        return (result.PartId, result.PatternId);
    }
}
