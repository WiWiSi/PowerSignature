namespace PowerSignature.Application.DTO.Signal;

public sealed class PythonAnalysisResponseMessage
{
    public Guid RequestId { get; set; }
    public Guid ProcessId { get; set; }
    public int WindowIndex { get; set; }

    public string PredictedClass { get; set; } = string.Empty;
    public bool IsUnknown { get; set; }
    public double Similarity { get; set; }
    public double DtwDistance { get; set; }
    public string? BestPatternId { get; set; }
    public double BestSimilarityGap { get; set; }
    public int MatchedPatternsCount { get; set; }
    public string Method { get; set; } = string.Empty;
    public double? CurrentRms { get; set; }
    public double? EnvelopeMean { get; set; }
    public double? EnvelopePeak { get; set; }
    public double? EnvelopeMax { get; set; }
    public double? EnvelopeP95 { get; set; }
    public double? AmplitudeDistance { get; set; }

    public List<PythonAnalysisCandidateMessage> Candidates { get; set; } = [];
}
public sealed class PythonAnalysisCandidateMessage
{
    public string PatternId { get; set; } = string.Empty;
    public string ClassName { get; set; } = string.Empty;
    public double DtwDistance { get; set; }
    public double Similarity { get; set; }
    public double? CurrentRms { get; set; }
    public double? EnvelopeMean { get; set; }
    public double? EnvelopePeak { get; set; }
    public double? EnvelopeMax { get; set; }
    public double? EnvelopeP95 { get; set; }
    public double? AmplitudeDistance { get; set; }
}
