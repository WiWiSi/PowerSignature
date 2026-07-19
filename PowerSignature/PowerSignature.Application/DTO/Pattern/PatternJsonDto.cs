using System.Text.Json.Serialization;

namespace PowerSignature.Application.DTO.Pattern;

public sealed class PatternJsonDto
{
    [JsonPropertyName("patternId")]
    public string PatternId { get; set; } = string.Empty;

    [JsonPropertyName("className")]
    public string ClassName { get; set; } = string.Empty;

    [JsonPropertyName("sampleRateHz")]
    public int SampleRateHz { get; set; }

    [JsonPropertyName("count")]
    public int Count { get; set; }

    [JsonPropertyName("virtualGround")]
    public double VirtualGround { get; set; }

    [JsonPropertyName("inputUnit")]
    public string InputUnit { get; set; } = "V";

    [JsonPropertyName("unit")]
    public string Unit { get; set; } = "V";

    [JsonPropertyName("ctRatio")]
    public double CtRatio { get; set; } = 2000.0;

    [JsonPropertyName("burdenOhm")]
    public double BurdenOhm { get; set; } = 33.0;

    [JsonPropertyName("adcReferenceV")]
    public double AdcReferenceV { get; set; } = 3.3;

    [JsonPropertyName("adcResolutionBits")]
    public int AdcResolutionBits { get; set; } = 12;

    [JsonPropertyName("preprocessingVersion")]
    public string PreprocessingVersion { get; set; } = "current-peak-envelope-v1";

    [JsonPropertyName("normalize")]
    public bool Normalize { get; set; }

    [JsonPropertyName("windows")]
    public List<List<double>> Windows { get; set; } = [];
}
