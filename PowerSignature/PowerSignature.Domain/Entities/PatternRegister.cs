namespace PowerSignature.Domain.Entities;

public class PatternRegister
{
    public Guid Id { get; set; }
    public Guid PartId { get; set; }
    public string DetailName { get; set; }  = null!;
    public string Code { get; set; }  = null!;
    public Guid MachineId { get; set; }
    public string MachineName { get; set; } = null!;
    public string WorkshopName { get; set; } = null!;
    public string RawUri { get; set; } = null!;
    public string File { get; set; } = null!;
    public Guid CreatedByUserId { get; set; }
    public string CreateUser { get; set; } = null!;
    public DateTimeOffset? Data { get; set; }
    public string Status { get; set; } = null!;
}