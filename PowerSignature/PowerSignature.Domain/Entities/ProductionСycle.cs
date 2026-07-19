namespace PowerSignature.Domain.Entities;

public class ProductionСycle
{
    public Guid Id { get; set; }
    public Guid MachineDeviceId { get; set; }
    public DateTimeOffset StartAt { get; set; }
    public DateTimeOffset EndAt { get; set; }
    public int DurationSec { get; set; }
    public float Confidence { get; set; }
    public Guid? PatternId { get; set; }
    public double? FeatureVector { get; set; }
    public string RawUri { get; set; } = null!;
}