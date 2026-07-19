using System.Text.Json;
using Microsoft.Extensions.Options;
using PowerSignature.Application.DTO.Pattern;
using PowerSignature.Application.DTO.Signal;
using PowerSignature.Application.Interfaces;

namespace PowerSignature.Application.Services;

public sealed class PatternChartService(
    IPatternStorageReader patternStorageReader,
    IOptions<SignatureProcessingOptions> signatureProcessingOptions)
{
    private readonly SignatureProcessingOptions _signatureProcessingOptions = signatureProcessingOptions.Value;

    public async Task<GetPatternChartResponseDto> GetChartAsync(
        GetPatternChartRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.RawUri))
        {
            throw new ArgumentException("rawUri is required.", nameof(request.RawUri));
        }

        var rawJson = await patternStorageReader.ReadRawJsonAsync(request.RawUri, cancellationToken);
        using var document = JsonDocument.Parse(rawJson);
        var sourceRoot = document.RootElement;
        var root = SignatureSignalProcessor.GetSignalContainer(sourceRoot);
        var metadata = SignatureSignalProcessor.ResolveMetadata(sourceRoot, _signatureProcessingOptions);
        var windows = SignatureSignalProcessor.ExtractWindows(root, sourceCount: TryReadInt(root, "count"));

        if (windows.Count == 0)
        {
            throw new InvalidDataException("Pattern contains no windows.");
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

        if (envelopePoints.Count == 0)
        {
            throw new InvalidDataException("Pattern windows are empty.");
        }

        ApplySmoothedTrend(peakEnvelopeTrendPoints, _signatureProcessingOptions.PeakTrendSmoothingWindow);
        features = SignatureSignalProcessor.ComputeCurrentFeatures(currentValues, envelopeValues, _signatureProcessingOptions);

        return new GetPatternChartResponseDto
        {
            Points = envelopePoints,
            Values = rawValues,
            CurrentValues = currentValues,
            EnvelopeValues = envelopeValues,
            RawCurrentPoints = rawCurrentPoints,
            EnvelopePoints = envelopePoints,
            RmsTrendPoints = rmsTrendPoints,
            EnvelopeMeanTrendPoints = envelopeMeanTrendPoints,
            PeakEnvelopeTrendPoints = peakEnvelopeTrendPoints,
            Processing = metadata,
            Features = features ?? new SignatureCurrentFeaturesDto()
        };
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
        for (var pointIndex = 0; pointIndex < values.Count; pointIndex++)
        {
            target.Add(new PatternChartPointDto
            {
                X = pointIndex,
                Y = values[pointIndex]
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
}
