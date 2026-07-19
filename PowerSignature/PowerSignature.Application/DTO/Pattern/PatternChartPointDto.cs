namespace PowerSignature.Application.DTO.Pattern;

public sealed class PatternChartPointDto
{
    public int X { get; set; }
    public double Y { get; set; }
    public int? WindowIndex { get; set; }
    public double? EnvelopePeak { get; set; }
    public double? EnvelopeP95 { get; set; }
    public double? EnvelopeMax { get; set; }
    public double? EnvelopeMean { get; set; }
    public double? CurrentRms { get; set; }
}
