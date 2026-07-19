namespace PowerSignature.Domain.Entities;

public class MonitoringRegisters
{
    public Guid Id  { get; set; }
    public string MachineName { get; set; } = null!;
    public string WorkshopName { get; set; } = null!;
    public string NameSection { get; set; } = null!;
    public string? StatusName { get; set; }
    public string TypeName { get; set; } = null!;
    public DateTimeOffset? EndAt { get; set; }
    public string? MicroName { get; set; }
    public string? MicroIp { get; set; }
    public byte[]? Uid { get; set; }
    
}