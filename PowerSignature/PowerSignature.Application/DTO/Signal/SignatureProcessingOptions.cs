namespace PowerSignature.Application.DTO.Signal;

public sealed class SignatureProcessingOptions
{
    public string InputUnit { get; set; } = "V";
    public string Unit { get; set; } = "V";
    public double VirtualGroundV { get; set; } = 1.65;
    public double CtRatio { get; set; } = 2000.0;
    public double BurdenOhm { get; set; } = 33.0;
    public double AdcReferenceV { get; set; } = 3.3;
    public int AdcResolutionBits { get; set; } = 12;
    public string PreprocessingVersion { get; set; } = "current-peak-envelope-v1";
    public bool RawSmoothingEnabled { get; set; } = true;
    public int EnvelopeSmoothingWindow { get; set; } = 5;
    public bool PeakEnvelopeEnabled { get; set; } = true;
    public string PeakEnvelopeMethod { get; set; } = "PERCENTILE";
    public double PeakEnvelopePercentile { get; set; } = 95.0;
    public double PeakClipMadK { get; set; } = 3.0;
    public int PeakTrendSmoothingWindow { get; set; } = 3;
    public bool PeakUseDynamicClip { get; set; } = true;
    public bool UseAmplitudeFeature { get; set; } = true;
    public double ShapeWeight { get; set; } = 0.65;
    public double DerivativeWeight { get; set; } = 0.25;
    public double AmplitudeWeight { get; set; } = 0.10;
}
