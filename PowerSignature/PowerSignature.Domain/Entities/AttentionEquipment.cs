namespace PowerSignature.Domain.Entities;

public class AttentionEquipment
{
    public Guid MachineId { get; set; }
    public string MachineName { get; set; } = null!;
    public string InventoryNumber { get; set; } = null!;
    public string TypeName { get; set; } = null!;
    public string WorkshopName { get; set; } = null!;
    public string SectionName { get; set; } = null!;
    public Guid BindingId { get; set; }
    public string? MicroName { get; set; }
    public string? MicroIp { get; set; }
    public string StatusName { get; set; } = null!;
    public string AttentionReason { get; set; } = null!;
    public DateTimeOffset? StatusStartedAt { get; set; }
    public DateTimeOffset? LastActivityAt { get; set; }
    public long? DurationSec { get; set; }
    public float? Confidence { get; set; }
    public int Priority { get; set; }
}
