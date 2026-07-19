namespace PowerSignature.Application.DTO.Signal;

public sealed class ProcessAggregationDto
{
    public Guid ProcessId { get; set; }
    public string DeviceId { get; set; } = string.Empty;

    public int TotalWindows { get; set; }
    public int UnknownWindows { get; set; }

    public Dictionary<string, int> ClassWins { get; set; } = new();
    public Dictionary<string, double> ClassSimilaritySums { get; set; } = new();
    public List<List<double>> Windows { get; set; } = [];
}
