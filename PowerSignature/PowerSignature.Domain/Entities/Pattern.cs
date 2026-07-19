namespace PowerSignature.Domain.Entities;

public class Pattern
{
    public Guid Id { get; set; }
    public Guid PartId { get; set; }
    public Guid MachineId { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public double? FeatureVector{ get; set; } 
    public string RawUri { get; set; } = null!;
    public bool IsActive { get; set; }
}