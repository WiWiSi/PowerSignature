namespace PowerSignature.Application.DTO.Signal;

public sealed class ProcessStateDto
{
    public string DeviceId { get; set; } = string.Empty;
    public Guid ProcessId { get; set; }
    public int WindowIndex { get; set; }
    public long StartedAt { get; set; }
    public long LastUpdatedAt { get; set; }
}