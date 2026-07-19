namespace PowerSignature.Application.DTO.Signal;

public sealed class SignatureProcessingMetadataDto
{
    public string InputUnit { get; set; } = "V";
    public string Unit { get; set; } = "V";
    public double VirtualGround { get; set; }
    public double CtRatio { get; set; }
    public double BurdenOhm { get; set; }
    public double AdcReferenceV { get; set; }
    public int AdcResolutionBits { get; set; }
    public string PreprocessingVersion { get; set; } = "current-peak-envelope-v1";
    public string CurrentUnit { get; set; } = "A";
}
