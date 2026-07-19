namespace PowerSignature.Application.DTO.Status;

public sealed class ActiveMachineBindingStatusDto
{
    public Guid MachineId { get; init; }
    public Guid BindingId { get; init; }
    public Guid MicrocontrollerId { get; init; }
    public string Username { get; init; } = string.Empty;
    public string Topic { get; init; } = string.Empty;
    public string? CurrentStatusName { get; init; }
}
