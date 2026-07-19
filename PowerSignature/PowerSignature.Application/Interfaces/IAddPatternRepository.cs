namespace PowerSignature.Application.Interfaces;

public interface IAddPatternRepository
{
    Task<(bool Found, string? RawUri)> GetProductionCycleRawUriAsync(Guid productionCycleId, CancellationToken ct);
    Task<bool> MachineExistsAsync(Guid machineId, CancellationToken ct);
    Task<int> GetNextPatternVersionAsync(string partCode, string normalizedPartCode, CancellationToken ct);
    Task<(Guid PartId, Guid PatternId)> AddPatternAsync(
        string partName,
        string partCode,
        string? partDescription,
        Guid? machineId,
        Guid createdByUserId,
        string rawUri,
        bool deactivatePrevious,
        CancellationToken ct);
}
