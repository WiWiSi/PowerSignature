namespace PowerSignature.Domain.Entities;

public class WaitingMachine
{
    public Guid Id  { get; set; }
    public string Name { get; set; } = null!;
    public string WorkshopSection { get; set; } = null!;
    public string InventoryNumber { get; set; } = null!;
}