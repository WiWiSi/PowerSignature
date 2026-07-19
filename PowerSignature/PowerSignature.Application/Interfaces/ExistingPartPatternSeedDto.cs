namespace PowerSignature.Application.Interfaces;

public sealed class ExistingPartPatternSeedDto
{
    public Guid PartId { get; init; }
    public string PartCode { get; init; } = null!;
    public Guid MachineId { get; init; }
}
