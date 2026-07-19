namespace PowerSignature.Application.DTO.Signal;

public sealed class SignatureCurrentFeaturesDto
{
    public double CurrentRms { get; set; }
    public double EnvelopeMean { get; set; }
    public double EnvelopePeak { get; set; }
    public double EnvelopeMax { get; set; }
    public double EnvelopeP95 { get; set; }
}
