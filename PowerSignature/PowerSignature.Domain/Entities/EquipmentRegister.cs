namespace PowerSignature.Domain.Entities;

public class EquipmentRegister
{
    public Guid? BindingId { get; set; }
    public string? StatusName { get; set; }
    public string WorkshopName { get; set; } = null!;
    public string NameSection { get; set; } = null!;
    public Guid MachineId  { get; set; }
    public string MachineName { get; set; } = null!;
    public string InventoryNumber { get; set; } = null!;
    public string TypeName { get; set; } = null!;
    public Guid? MicroId { get; set; }
    public string? MicroName { get; set; }
    public string? MicroIp { get; set; }
    public DateTimeOffset? EndAt { get; set; }
}