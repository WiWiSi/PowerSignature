namespace PowerSignature.Domain.Entities;

public class MachineDeviceBinding
{
    public Guid Id { get; set; }
    public Guid MachineId { get; set; }
    public Guid MicrocontrollerId { get; set; }
    public Guid UserBound { get; set; }
    public DateTimeOffset StartAt {get; set;}
    public DateTimeOffset? EndAt { get; set; }
}