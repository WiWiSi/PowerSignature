namespace PowerSignature.Domain.Entities;

public class WaitingСontroller
{
    public Guid Id  { get; set; }
    public string MicroName { get; set; } = null!;
    public string MicroIp { get; set; } = null!;
    public DateTimeOffset StartConnect { get; set; }
}