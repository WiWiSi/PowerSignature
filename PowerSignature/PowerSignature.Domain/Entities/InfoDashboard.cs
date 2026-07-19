using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace PowerSignature.Domain.Entities;

[Keyless]
public class InfoDashboard
{
    public int CountMachines { get; set; }
    public int CountConnect { get; set; }
    public int UnknownCycles { get; set; }
    public int Warning { get; set; }

    [Column(TypeName = "jsonb")]
    public List<StatusInfo>? StatusDistribution { get; set; } = [];

    public class StatusInfo
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = null!;

        [JsonPropertyName("count")]
        public int Count { get; set; }
    }
}
