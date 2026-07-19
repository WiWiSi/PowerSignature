using System.Text.Json;
using Microsoft.Extensions.Options;
using PowerSignature.Application.DTO.Pattern;
using PowerSignature.Application.DTO.Signal;
using PowerSignature.Application.Interfaces;

namespace PowerSignature.Application.Services;

public sealed class PatternCompareChartService(
    IPatternStorageReader patternStorageReader,
    IOptions<SignatureProcessingOptions> signatureProcessingOptions,
    IProductionCyclePatternCompareRepository productionCyclePatternCompareRepository)
{
    private readonly SignatureProcessingOptions _signatureProcessingOptions = signatureProcessingOptions.Value;

    public async Task<ComparePatternCycleChartResponseDto> GetComparisonAsync(
        ComparePatternCycleChartRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        if (request.ProductionCycleId == Guid.Empty)
        {
            throw new ArgumentException("production_cycle_id is required.", nameof(request.ProductionCycleId));
        }

        var compareRow = await productionCyclePatternCompareRepository
            .GetByProductionCycleIdAsync(request.ProductionCycleId, cancellationToken);

        if (compareRow is null)
        {
            throw new FileNotFoundException(
                $"Production cycle '{request.ProductionCycleId}' was not found in view 'production_cycle_pattern_compare'.");
        }

        if (string.IsNullOrWhiteSpace(compareRow.CycleRawUri))
        {
            throw new InvalidDataException("cycle_raw_uri is empty for requested production cycle.");
        }

        var cycleSeries = ParseSeries(
            await patternStorageReader.ReadRawJsonAsync(compareRow.CycleRawUri, cancellationToken),
            "cycle");
        var patternSeries = string.IsNullOrWhiteSpace(compareRow.PatternRawUri)
            ? ParsedSeries.Empty(_signatureProcessingOptions)
            : ParseSeries(
                await patternStorageReader.ReadRawJsonAsync(compareRow.PatternRawUri, cancellationToken),
                "pattern");

        LogResponseSummary(patternSeries, cycleSeries);

        return new ComparePatternCycleChartResponseDto
        {
            PatternPoints = patternSeries.EnvelopePoints,
            CyclePoints = cycleSeries.EnvelopePoints,
            PatternValues = patternSeries.RawValues,
            CycleValues = cycleSeries.RawValues,
            PatternCurrentValues = patternSeries.CurrentValues,
            CycleCurrentValues = cycleSeries.CurrentValues,
            PatternEnvelopeValues = patternSeries.EnvelopeValues,
            CycleEnvelopeValues = cycleSeries.EnvelopeValues,
            PatternRawCurrentPoints = patternSeries.RawCurrentPoints,
            CycleRawCurrentPoints = cycleSeries.RawCurrentPoints,
            PatternRmsTrendPoints = patternSeries.RmsTrendPoints,
            CycleRmsTrendPoints = cycleSeries.RmsTrendPoints,
            PatternEnvelopeMeanTrendPoints = patternSeries.EnvelopeMeanTrendPoints,
            CycleEnvelopeMeanTrendPoints = cycleSeries.EnvelopeMeanTrendPoints,
            PatternPeakEnvelopeTrendPoints = patternSeries.PeakEnvelopeTrendPoints,
            CyclePeakEnvelopeTrendPoints = cycleSeries.PeakEnvelopeTrendPoints,
            PatternProcessing = patternSeries.Metadata,
            CycleProcessing = cycleSeries.Metadata,
            PatternFeatures = patternSeries.Features,
            CycleFeatures = cycleSeries.Features
        };
    }

    private ParsedSeries ParseSeries(string json, string sourceName)
    {
        using var document = JsonDocument.Parse(json);
        var sourceRoot = document.RootElement;
        var root = SignatureSignalProcessor.GetSignalContainer(sourceRoot);
        var metadata = SignatureSignalProcessor.ResolveMetadata(sourceRoot, _signatureProcessingOptions);
        var windows = SignatureSignalProcessor.ExtractWindows(root, TryReadInt(root, "count"));
        if (windows.Count == 0)
        {
            throw new InvalidDataException(
                $"JSON for {sourceName} does not contain supported point data. Expected 'windows' or 'values'.");
        }

        var rawCurrentPoints = new List<PatternChartPointDto>();
        var envelopePoints = new List<PatternChartPointDto>();
        var rawValues = new List<double>();
        var currentValues = new List<double>();
        var envelopeValues = new List<double>();
        var rmsTrendPoints = new List<PatternChartPointDto>();
        var envelopeMeanTrendPoints = new List<PatternChartPointDto>();
        var peakEnvelopeTrendPoints = new List<PatternChartPointDto>();
        SignatureCurrentFeaturesDto? features = null;

        for (var windowIndex = 0; windowIndex < windows.Count; windowIndex++)
        {
            var window = windows[windowIndex];
            var current = SignatureSignalProcessor.ConvertToCurrent(window, metadata);
            var envelope = SignatureSignalProcessor.BuildCurrentEnvelope(
                current,
                _signatureProcessingOptions.RawSmoothingEnabled,
                _signatureProcessingOptions.EnvelopeSmoothingWindow);
            var windowFeatures = SignatureSignalProcessor.ComputeCurrentFeatures(current, envelope, _signatureProcessingOptions);

            AppendPoints(rawCurrentPoints, current);
            AppendPoints(envelopePoints, envelope);
            rawValues.AddRange(window);
            currentValues.AddRange(current);
            envelopeValues.AddRange(envelope);
            rmsTrendPoints.Add(new PatternChartPointDto
            {
                X = windowIndex,
                Y = windowFeatures.CurrentRms
            });
            envelopeMeanTrendPoints.Add(new PatternChartPointDto
            {
                X = windowIndex,
                Y = windowFeatures.EnvelopeMean,
                WindowIndex = windowIndex,
                EnvelopeMean = windowFeatures.EnvelopeMean,
                EnvelopePeak = windowFeatures.EnvelopePeak,
                EnvelopeP95 = windowFeatures.EnvelopeP95,
                EnvelopeMax = windowFeatures.EnvelopeMax,
                CurrentRms = windowFeatures.CurrentRms
            });
            peakEnvelopeTrendPoints.Add(new PatternChartPointDto
            {
                X = windowIndex,
                Y = windowFeatures.EnvelopePeak,
                WindowIndex = windowIndex,
                EnvelopeMean = windowFeatures.EnvelopeMean,
                EnvelopePeak = windowFeatures.EnvelopePeak,
                EnvelopeP95 = windowFeatures.EnvelopeP95,
                EnvelopeMax = windowFeatures.EnvelopeMax,
                CurrentRms = windowFeatures.CurrentRms
            });
        }

        ApplySmoothedTrend(peakEnvelopeTrendPoints, _signatureProcessingOptions.PeakTrendSmoothingWindow);
        features = SignatureSignalProcessor.ComputeCurrentFeatures(currentValues, envelopeValues, _signatureProcessingOptions);
        LogSeriesDiagnostics(sourceName, windows, metadata, rawValues, currentValues, features);

        return new ParsedSeries(
            rawValues,
            currentValues,
            envelopeValues,
            rawCurrentPoints,
            envelopePoints,
            rmsTrendPoints,
            envelopeMeanTrendPoints,
            peakEnvelopeTrendPoints,
            metadata,
            features ?? new SignatureCurrentFeaturesDto());
    }

    private static void LogSeriesDiagnostics(
        string sourceName,
        IReadOnlyCollection<List<double>> windows,
        SignatureProcessingMetadataDto metadata,
        IReadOnlyList<double> rawValues,
        IReadOnlyList<double> currentValues,
        SignatureCurrentFeaturesDto features)
    {
        if (rawValues.Count == 0 || currentValues.Count == 0)
        {
            return;
        }

        Console.WriteLine(
            "[peak-envelope][{0}] inputUnit={1} unit={2} virtualGround={3:F4} ctRatio={4:F4} burdenOhm={5:F4} adcReferenceV={6:F4} adcResolutionBits={7} windows={8} raw[min={9:F4} max={10:F4} mean={11:F4}] current[min={12:F4} max={13:F4} mean={14:F4}] currentRms={15:F4} envelopeMean={16:F4} envelopePeak={17:F4} envelopeP95={18:F4} envelopeMax={19:F4}",
            sourceName,
            metadata.InputUnit,
            metadata.Unit,
            metadata.VirtualGround,
            metadata.CtRatio,
            metadata.BurdenOhm,
            metadata.AdcReferenceV,
            metadata.AdcResolutionBits,
            windows.Count,
            rawValues.Min(),
            rawValues.Max(),
            rawValues.Average(),
            currentValues.Min(),
            currentValues.Max(),
            currentValues.Average(),
            features.CurrentRms,
            features.EnvelopeMean,
            features.EnvelopePeak,
            features.EnvelopeP95,
            features.EnvelopeMax);

        if (features.EnvelopePeak < features.EnvelopeMean)
        {
            Console.WriteLine("[peak-envelope][warning][{0}] envelopePeak < envelopeMean", sourceName);
        }

        if (features.EnvelopePeak < features.CurrentRms * 0.8)
        {
            Console.WriteLine("[peak-envelope][warning][{0}] envelopePeak < currentRms * 0.8", sourceName);
        }

        if (features.EnvelopePeak > 0.0 && features.EnvelopeMax / features.EnvelopePeak >= 1.5)
        {
            Console.WriteLine("[peak-envelope][warning][{0}] envelopeMax significantly exceeds envelopePeak", sourceName);
        }
    }

    private static void LogResponseSummary(ParsedSeries patternSeries, ParsedSeries cycleSeries)
    {
        Console.WriteLine(
            "[compare-chart][summary] patternRms={0} cycleRms={1} patternPeakEnvelope={2} cyclePeakEnvelope={3} patternEnvelopeMean={4} cycleEnvelopeMean={5} patternRawCurrent={6} cycleRawCurrent={7} patternWindowShape={8} cycleWindowShape={9}",
            patternSeries.RmsTrendPoints.Count,
            cycleSeries.RmsTrendPoints.Count,
            patternSeries.PeakEnvelopeTrendPoints.Count,
            cycleSeries.PeakEnvelopeTrendPoints.Count,
            patternSeries.EnvelopeMeanTrendPoints.Count,
            cycleSeries.EnvelopeMeanTrendPoints.Count,
            patternSeries.RawCurrentPoints.Count,
            cycleSeries.RawCurrentPoints.Count,
            patternSeries.EnvelopePoints.Count,
            cycleSeries.EnvelopePoints.Count);
    }

    private static void ApplySmoothedTrend(IReadOnlyList<PatternChartPointDto> points, int smoothingWindow)
    {
        if (points.Count == 0)
        {
            return;
        }

        var smoothed = SignatureSignalProcessor.SmoothTrend(points.Select(point => point.Y).ToArray(), smoothingWindow);
        for (var index = 0; index < points.Count && index < smoothed.Length; index++)
        {
            points[index].Y = smoothed[index];
            points[index].EnvelopePeak = smoothed[index];
            points[index].EnvelopeP95 = smoothed[index];
        }
    }

    private static void AppendPoints(ICollection<PatternChartPointDto> target, IReadOnlyList<double> values)
    {
        for (var index = 0; index < values.Count; index++)
        {
            target.Add(new PatternChartPointDto
            {
                X = index,
                Y = values[index]
            });
        }
    }

    private static int? TryReadInt(JsonElement root, string propertyName)
    {
        return root.TryGetProperty(propertyName, out var property) &&
               property.ValueKind == JsonValueKind.Number &&
               property.TryGetInt32(out var value)
            ? value
            : null;
    }

    private sealed record ParsedSeries(
        List<double> RawValues,
        List<double> CurrentValues,
        List<double> EnvelopeValues,
        List<PatternChartPointDto> RawCurrentPoints,
        List<PatternChartPointDto> EnvelopePoints,
        List<PatternChartPointDto> RmsTrendPoints,
        List<PatternChartPointDto> EnvelopeMeanTrendPoints,
        List<PatternChartPointDto> PeakEnvelopeTrendPoints,
        SignatureProcessingMetadataDto Metadata,
        SignatureCurrentFeaturesDto Features)
    {
        public static ParsedSeries Empty(SignatureProcessingOptions defaults)
        {
            return new ParsedSeries(
                [],
                [],
                [],
                [],
                [],
                [],
                [],
                [],
                SignatureSignalProcessor.BuildMetadata(defaults),
                new SignatureCurrentFeaturesDto());
        }
    }
}
