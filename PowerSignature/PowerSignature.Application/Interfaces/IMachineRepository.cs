namespace PowerSignature.Application.Interfaces;

public interface IMachineRepository
{
    Task UpdateAsync(
        Guid machineId,
        string? workshopName,
        string? sectionName,
        string inventoryNumber,
        string name,
        int type,
        CancellationToken ct);
}
