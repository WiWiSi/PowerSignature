namespace PowerSignature.Domain.Entities;

public class Machine
{
    public Guid Id { get; set; }
    public Guid? WorkshopSectionId { get; set; }
    public string InventoryNumber { get; set; } = null!;
    public string Name { get; set; } = null!;
    public int Type { get; set; }
}