namespace PowerSignature.Infrastructure.Postgresql.QueryModels;

public sealed class ExistingPartPatternSeedLookup
{
    public Guid PartId { get; set; }
    public string PartCode { get; set; } = null!;
    public Guid MachineId { get; set; }
}
