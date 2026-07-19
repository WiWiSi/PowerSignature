using PowerSignature.Application.DTO.Signal;

namespace PowerSignature.Application.DTO.Pattern;

public sealed class ComparePatternCycleChartResponseDto
{
    public List<PatternChartPointDto> PatternPoints { get; set; } = [];
    public List<PatternChartPointDto> CyclePoints { get; set; } = [];
    public List<double> PatternValues { get; set; } = [];
    public List<double> CycleValues { get; set; } = [];
    public List<double> PatternCurrentValues { get; set; } = [];
    public List<double> CycleCurrentValues { get; set; } = [];
    public List<double> PatternEnvelopeValues { get; set; } = [];
    public List<double> CycleEnvelopeValues { get; set; } = [];
    public List<PatternChartPointDto> PatternRawCurrentPoints { get; set; } = [];
    public List<PatternChartPointDto> CycleRawCurrentPoints { get; set; } = [];
    public List<PatternChartPointDto> PatternRmsTrendPoints { get; set; } = [];
    public List<PatternChartPointDto> CycleRmsTrendPoints { get; set; } = [];
    public List<PatternChartPointDto> PatternEnvelopeMeanTrendPoints { get; set; } = [];
    public List<PatternChartPointDto> CycleEnvelopeMeanTrendPoints { get; set; } = [];
    public List<PatternChartPointDto> PatternPeakEnvelopeTrendPoints { get; set; } = [];
    public List<PatternChartPointDto> CyclePeakEnvelopeTrendPoints { get; set; } = [];
    public SignatureProcessingMetadataDto PatternProcessing { get; set; } = new();
    public SignatureProcessingMetadataDto CycleProcessing { get; set; } = new();
    public SignatureCurrentFeaturesDto PatternFeatures { get; set; } = new();
    public SignatureCurrentFeaturesDto CycleFeatures { get; set; } = new();
}
