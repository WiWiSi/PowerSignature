namespace PowerSignature.Domain.Entities;

public sealed class ProductionCyclePatternCompare
{
    public Guid ProductionCycleId { get; set; }
    public  DateTimeOffset StartAt { get; set; }
    public  DateTimeOffset EndAt { get; set; }
    public int DurationSec { get; set; }
    public Guid MachineDeviceId { get; set; }
    public Guid MachineId { get; set; }
    public string MachineName { get; set; } = null!;
    public string WorkshopName { get; set; } = null!;
    public string NameSection { get; set; } = null!;
    public Guid? PatternId { get; set; }
    public string? PatternRawUri { get; set; }
    public string? CycleRawUri { get; set; } 
    public float Similarity { get; set; }
    public Guid? PartId { get; set; }
    public string? PartName { get; set; }
    public string? PartCode { get; set; }
}
