using System.Text.Json;
using PowerSignature.Application.DTO.Signal;

namespace PowerSignature.Application.Services;

public static class SignatureSignalProcessor
{
    private const double ZeroTolerance = 1e-12;

    public static SignatureProcessingMetadataDto BuildMetadata(
        SignatureProcessingOptions defaults,
        string? inputUnit = null,
        string? unit = null,
        double? virtualGround = null,
        double? ctRatio = null,
        double? burdenOhm = null,
        double? adcReferenceV = null,
        int? adcResolutionBits = null,
        string? preprocessingVersion = null)
    {
        var resolvedUnit = string.IsNullOrWhiteSpace(unit) ? defaults.Unit : unit.Trim();
        var resolvedInputUnit = string.IsNullOrWhiteSpace(inputUnit)
            ? resolvedUnit
            : inputUnit.Trim();

        return new SignatureProcessingMetadataDto
        {
            InputUnit = resolvedInputUnit,
            Unit = resolvedUnit,
            VirtualGround = virtualGround ?? defaults.VirtualGroundV,
            CtRatio = ctRatio ?? defaults.CtRatio,
            BurdenOhm = burdenOhm ?? defaults.BurdenOhm,
            AdcReferenceV = adcReferenceV ?? defaults.AdcReferenceV,
            AdcResolutionBits = adcResolutionBits ?? defaults.AdcResolutionBits,
            PreprocessingVersion = string.IsNullOrWhiteSpace(preprocessingVersion)
                ? defaults.PreprocessingVersion
                : preprocessingVersion.Trim(),
            CurrentUnit = "A"
        };
    }

    public static double[] ConvertToCurrent(
        IReadOnlyList<double> values,
        SignatureProcessingMetadataDto metadata)
    {
        var input = values.ToArray();
        var inputUnit = metadata.InputUnit.Trim().ToUpperInvariant();

        if (inputUnit is "A" or "AMP" or "AMPS")
        {
            return input;
        }

        if (metadata.BurdenOhm == 0.0)
        {
            throw new InvalidOperationException("Burden resistor must be non-zero.");
        }

        var voltageValues = inputUnit switch
        {
            "ADC" => input.Select(value =>
                value / (Math.Pow(2, metadata.AdcResolutionBits) - 1.0) * metadata.AdcReferenceV).ToArray(),
            _ => input
        };

        var gain = metadata.CtRatio / metadata.BurdenOhm;
        return voltageValues.Select(value => (value - metadata.VirtualGround) * gain).ToArray();
    }

    public static double[] BuildCurrentEnvelope(
        IReadOnlyList<double> current,
        bool rawSmoothingEnabled,
        int envelopeSmoothingWindow)
    {
        var values = current.ToArray();

        if (rawSmoothingEnabled && values.Length >= 3)
        {
            values = ConvolveWithEdgePadding(values, [0.25, 0.5, 0.25]);
        }

        var envelope = values.Select(Math.Abs).ToArray();

        if (envelopeSmoothingWindow >= 3 && envelope.Length >= envelopeSmoothingWindow)
        {
            var kernel = Enumerable.Repeat(1.0 / envelopeSmoothingWindow, envelopeSmoothingWindow).ToArray();
            envelope = ConvolveWithEdgePadding(envelope, kernel);
        }

        return envelope;
    }

    public static double[] SmoothTrend(IReadOnlyList<double> values, int smoothingWindow)
    {
        var array = values.ToArray();
        if (smoothingWindow < 2 || array.Length < smoothingWindow)
        {
            return array;
        }

        var kernel = Enumerable.Repeat(1.0 / smoothingWindow, smoothingWindow).ToArray();
        return ConvolveWithEdgePadding(array, kernel);
    }

    public static double[] NormalizeSignal(IReadOnlyList<double> values)
    {
        var array = values.ToArray();
        if (array.Length == 0)
        {
            return array;
        }

        var median = Median(array);
        var centered = array.Select(value => value - median).ToArray();
        var mad = Median(centered.Select(Math.Abs).ToArray());
        var robustStd = 1.4826 * mad;

        if (robustStd > ZeroTolerance)
        {
            return centered.Select(value => Math.Clamp(value / robustStd, -4.0, 4.0)).ToArray();
        }

        var mean = centered.Average();
        var variance = centered.Select(value => Math.Pow(value - mean, 2)).Average();
        var std = Math.Sqrt(variance);
        if (std <= ZeroTolerance)
        {
            return centered.Select(_ => 0.0).ToArray();
        }

        return centered.Select(value => Math.Clamp(value / std, -4.0, 4.0)).ToArray();
    }

    public static double[] Derivative(IReadOnlyList<double> values)
    {
        if (values.Count == 0)
        {
            return [];
        }

        var result = new double[values.Count];
        result[0] = 0.0;
        for (var index = 1; index < values.Count; index++)
        {
            result[index] = values[index] - values[index - 1];
        }

        return result;
    }

    public static SignatureCurrentFeaturesDto ComputeCurrentFeatures(
        IReadOnlyList<double> current,
        IReadOnlyList<double> envelope,
        SignatureProcessingOptions? options = null)
    {
        _ = envelope;
        var currentArray = current.ToArray();
        var rectifiedArray = currentArray.Select(Math.Abs).ToArray();
        var resolvedOptions = options ?? new SignatureProcessingOptions();

        var currentRms = currentArray.Length == 0
            ? 0.0
            : Math.Sqrt(currentArray.Select(value => value * value).Average());

        var (envelopePeak, envelopeP95, envelopeMax, envelopeMean) = ComputePeakEnvelopeStatistics(rectifiedArray, resolvedOptions);

        return new SignatureCurrentFeaturesDto
        {
            CurrentRms = currentRms,
            EnvelopeMean = envelopeMean,
            EnvelopePeak = envelopePeak,
            EnvelopeMax = envelopeMax,
            EnvelopeP95 = envelopeP95
        };
    }

    public static (double EnvelopePeak, double EnvelopeP95, double EnvelopeMax, double EnvelopeMean) ComputePeakEnvelopeStatistics(
        IReadOnlyList<double> rectified,
        SignatureProcessingOptions options)
    {
        var array = rectified.ToArray();
        if (array.Length == 0)
        {
            return (0.0, 0.0, 0.0, 0.0);
        }

        var envelopeMean = array.Average();
        var envelopeMax = array.Max();
        if (!options.PeakEnvelopeEnabled)
        {
            return (envelopeMean, envelopeMean, envelopeMax, envelopeMean);
        }

        var clipped = array;
        if (options.PeakUseDynamicClip)
        {
            var median = Median(array);
            var mad = Median(array.Select(value => Math.Abs(value - median)).ToArray());
            var robustStd = 1.4826 * mad;
            if (robustStd > ZeroTolerance)
            {
                var upperLimit = median + options.PeakClipMadK * robustStd;
                clipped = array.Select(value => Math.Min(value, upperLimit)).ToArray();
            }
        }

        var percentileRatio = Math.Clamp(options.PeakEnvelopePercentile / 100.0, 0.0, 1.0);
        var envelopeP95 = Percentile(clipped, percentileRatio);
        var useMaxMethod = string.Equals(options.PeakEnvelopeMethod, "MAX", StringComparison.OrdinalIgnoreCase);
        var envelopePeak = useMaxMethod ? envelopeMax : envelopeP95;
        return (
            envelopePeak,
            envelopeP95,
            envelopeMax,
            envelopeMean);
    }

    public static SignatureProcessingMetadataDto ResolveMetadata(
        JsonElement root,
        SignatureProcessingOptions defaults)
    {
        if (root.TryGetProperty("processing", out var processing) && processing.ValueKind == JsonValueKind.Object)
        {
            root = processing;
        }

        return BuildMetadata(
            defaults,
            inputUnit: TryReadString(root, "inputUnit"),
            unit: TryReadString(root, "unit"),
            virtualGround: TryReadDouble(root, "virtualGround"),
            ctRatio: TryReadDouble(root, "ctRatio"),
            burdenOhm: TryReadDouble(root, "burdenOhm"),
            adcReferenceV: TryReadDouble(root, "adcReferenceV"),
            adcResolutionBits: TryReadInt(root, "adcResolutionBits"),
            preprocessingVersion: TryReadString(root, "preprocessingVersion"));
    }

    public static JsonElement GetSignalContainer(JsonElement root)
    {
        if (root.TryGetProperty("aggregation", out var aggregation) &&
            aggregation.ValueKind == JsonValueKind.Object)
        {
            return aggregation;
        }

        return root;
    }

    public static List<List<double>> ExtractWindows(JsonElement root, int? sourceCount = null)
    {
        if (TryParseWindows(root, out var windows))
        {
            return windows;
        }

        if (TryParseValues(root, sourceCount ?? 50, out windows))
        {
            return windows;
        }

        return [];
    }

    private static bool TryParseWindows(JsonElement root, out List<List<double>> windows)
    {
        windows = [];

        if (!root.TryGetProperty("windows", out var windowsElement) || windowsElement.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        foreach (var windowElement in windowsElement.EnumerateArray())
        {
            if (windowElement.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            var window = new List<double>();
            foreach (var item in windowElement.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.Number && item.TryGetDouble(out var value))
                {
                    window.Add(value);
                }
            }

            if (window.Count > 0)
            {
                windows.Add(window);
            }
        }

        return windows.Count > 0;
    }

    private static bool TryParseValues(JsonElement root, int count, out List<List<double>> windows)
    {
        windows = [];

        if (!root.TryGetProperty("values", out var valuesElement) || valuesElement.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        var values = new List<double>();
        foreach (var item in valuesElement.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.Number && item.TryGetDouble(out var value))
            {
                values.Add(value);
            }
        }

        if (count <= 0)
        {
            count = values.Count;
        }

        for (var index = 0; index + count <= values.Count; index += count)
        {
            windows.Add(values.GetRange(index, count));
        }

        return windows.Count > 0;
    }

    private static double[] ConvolveWithEdgePadding(IReadOnlyList<double> values, IReadOnlyList<double> kernel)
    {
        var source = values.ToArray();
        var result = new double[source.Length];
        var radius = kernel.Count / 2;

        for (var index = 0; index < source.Length; index++)
        {
            double sum = 0.0;
            for (var k = 0; k < kernel.Count; k++)
            {
                var sourceIndex = Math.Clamp(index + k - radius, 0, source.Length - 1);
                sum += source[sourceIndex] * kernel[k];
            }

            result[index] = sum;
        }

        return result;
    }

    private static double Median(double[] values)
    {
        if (values.Length == 0)
        {
            return 0.0;
        }

        var sorted = values.OrderBy(value => value).ToArray();
        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 0
            ? (sorted[middle - 1] + sorted[middle]) / 2.0
            : sorted[middle];
    }

    private static double Percentile(double[] values, double percentile)
    {
        if (values.Length == 0)
        {
            return 0.0;
        }

        var sorted = values.OrderBy(value => value).ToArray();
        var position = Math.Clamp(percentile, 0.0, 1.0) * (sorted.Length - 1);
        var lowerIndex = (int)Math.Floor(position);
        var upperIndex = (int)Math.Ceiling(position);

        if (lowerIndex == upperIndex)
        {
            return sorted[lowerIndex];
        }

        var weight = position - lowerIndex;
        return sorted[lowerIndex] + (sorted[upperIndex] - sorted[lowerIndex]) * weight;
    }

    private static string? TryReadString(JsonElement root, string propertyName)
    {
        return root.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;
    }

    public static string DetectLikelyInputUnit(IReadOnlyList<double> values)
    {
        if (values.Count == 0)
        {
            return "UNKNOWN";
        }

        var min = values.Min();
        var max = values.Max();

        if (min >= 0.0 && max > 100.0)
        {
            return "ADC";
        }

        if (min >= 0.0 && max <= 5.0)
        {
            return "V";
        }

        return "A";
    }

    private static double? TryReadDouble(JsonElement root, string propertyName)
    {
        return root.TryGetProperty(propertyName, out var property) &&
               property.ValueKind == JsonValueKind.Number &&
               property.TryGetDouble(out var value)
            ? value
            : null;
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
