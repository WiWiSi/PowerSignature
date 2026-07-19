namespace PowerSignature.Application.DTO.Signal;

public sealed class SignalWindowMessage
{
    public long TsStart { get; set; }
    public int SampleRateHz { get; set; }
    public int Count { get; set; }
    public double Rms { get; set; }
    public List<double> Values { get; set; } = [];
}