using PowerSignature.Application.DTO.Signal;

namespace PowerSignature.Application.DTO.Pattern;

public sealed class GetPatternChartResponseDto
{
    public List<PatternChartPointDto> Points { get; set; } = [];
    public List<double> Values { get; set; } = [];
    public List<double> CurrentValues { get; set; } = [];
    public List<double> EnvelopeValues { get; set; } = [];
    public List<PatternChartPointDto> RawCurrentPoints { get; set; } = [];
    public List<PatternChartPointDto> EnvelopePoints { get; set; } = [];
    public List<PatternChartPointDto> RmsTrendPoints { get; set; } = [];
    public List<PatternChartPointDto> EnvelopeMeanTrendPoints { get; set; } = [];
    public List<PatternChartPointDto> PeakEnvelopeTrendPoints { get; set; } = [];
    public SignatureProcessingMetadataDto Processing { get; set; } = new();
    public SignatureCurrentFeaturesDto Features { get; set; } = new();
}
