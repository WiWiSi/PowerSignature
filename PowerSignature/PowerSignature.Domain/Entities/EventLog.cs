using Microsoft.EntityFrameworkCore;

namespace PowerSignature.Domain.Entities;

[Keyless]
public class EventLog
{
    public string EventId { get; set; } = null!;
    public DateTimeOffset EventTime { get; set; }
    public string TimeText { get; set; } = null!;
    public Guid MachineId { get; set; }
    public string MachineName { get; set; } = null!;
    public string InventoryNumber { get; set; } = null!;
    public string WorkshopName { get; set; } = null!;
    public string NameSection { get; set; } = null!;
    public string TypeName { get; set; } = null!;
    public string EventType { get; set; } = null!;
    public string EventName { get; set; } = null!;
    public string Status { get; set; } = null!;
    public int? DurationSec { get; set; }
    public string? DurationText { get; set; } 
    public string Comment { get; set; } = null!;
    public string Level { get; set; } = null!;
    public string SourceType { get; set; } = null!;
    public string SourceId { get; set; } = null!;
}
