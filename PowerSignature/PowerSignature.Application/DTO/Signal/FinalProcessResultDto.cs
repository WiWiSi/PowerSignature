namespace PowerSignature.Application.DTO.Signal;

public sealed class FinalProcessResultDto
{
    public Guid ProcessId { get; set; }
    public string DeviceId { get; set; } = string.Empty;

    public string PredictedClass { get; set; } = "unknown";
    public bool IsUnknown { get; set; }

    public double Confidence { get; set; }
    public double UnknownProbability { get; set; }

    public int TotalWindows { get; set; }
    public int UnknownWindows { get; set; }
}
