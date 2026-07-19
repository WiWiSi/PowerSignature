namespace PowerSignature.Application.DTO.Signal;

public sealed class AnalysisRequestMessage
{
    public Guid RequestId { get; set; }
    public Guid ProcessId { get; set; }
    public int WindowIndex { get; set; }

    public string DeviceId { get; set; } = string.Empty;
    public string SourceRoutingKey { get; set; } = string.Empty;

    public long DeviceTsStart { get; set; }
    public long ServerTs { get; set; }

    public int SampleRateHz { get; set; }
    public int Count { get; set; }
    public double Rms { get; set; }

    public List<double> Values { get; set; } = [];
}