namespace PowerSignature.Application.Interfaces;

public interface IAddUnknownCyclePatternRepository
{
    Task<(bool Found, string? RawUri)> GetProductionCycleRawUriAsync(Guid productionCycleId, CancellationToken ct);
    Task<ExistingPartPatternSeedDto?> GetExistingPartPatternSeedAsync(Guid partId, CancellationToken ct);
    Task<int> GetNextPatternVersionAsync(Guid partId, string normalizedPartCode, CancellationToken ct);
    Task<Guid> CreatePatternAndAttachToProductionCycleAsync(
        Guid partId,
        Guid machineId,
        Guid createdByUserId,
        string rawUri,
        Guid productionCycleId,
        CancellationToken ct);
}
