using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PowerSignature.Application.DTO.Pattern;
using PowerSignature.Application.DTO.Signal;
using PowerSignature.Application.Interfaces;

namespace PowerSignature.Application.Services;

public sealed class AddPatternService(
    IAddPatternRepository addPatternRepository,
    IPatternStorageReader patternStorageReader,
    IPatternStorageWriter patternStorageWriter,
    IRabbitMqPublisher rabbitMqPublisher,
    IHttpContextAccessor httpContextAccessor,
    IOptions<SignatureProcessingOptions> signatureProcessingOptions,
    ILogger<AddPatternService> logger)
{
    private static readonly Regex InvalidPartCodeCharsRegex = new("[^a-z0-9_-]+", RegexOptions.Compiled);
    private static readonly Regex MultiUnderscoreRegex = new("_+", RegexOptions.Compiled);
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };
    private readonly SignatureProcessingOptions _signatureProcessingOptions = signatureProcessingOptions.Value;

    public async Task<AddPatternResponse> AddAsync(AddPatternRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.PartName))
        {
            throw new ArgumentException("partName is required.", nameof(request.PartName));
        }

        if (string.IsNullOrWhiteSpace(request.PartCode))
        {
            throw new ArgumentException("partCode is required.", nameof(request.PartCode));
        }

        if (request.ProductionCycleId == Guid.Empty)
        {
            throw new ArgumentException("productionCycleId is required.", nameof(request.ProductionCycleId));
        }

        var userId = GetCurrentUserId();

        if (request.MachineId is { } machineId &&
            !await addPatternRepository.MachineExistsAsync(machineId, ct))
        {
            throw new FileNotFoundException($"Machine '{machineId}' was not found.");
        }

        var productionCycle = await addPatternRepository.GetProductionCycleRawUriAsync(request.ProductionCycleId, ct);
        if (!productionCycle.Found)
        {
            throw new FileNotFoundException($"Production cycle '{request.ProductionCycleId}' was not found.");
        }

        if (string.IsNullOrWhiteSpace(productionCycle.RawUri))
        {
            throw new ArgumentException("Requested production cycle does not contain rawUri.");
        }

        var sourceJson = await patternStorageReader.ReadRawJsonAsync(productionCycle.RawUri, ct);

        var normalizedPartCode = NormalizePartCode(request.PartCode);
        var version = await addPatternRepository.GetNextPatternVersionAsync(request.PartCode, normalizedPartCode, ct);
        var patternKey = $"{normalizedPartCode}_v{version}";
        var rawUri = $"patterns/{normalizedPartCode}/{patternKey}.json";
        var pattern = BuildPattern(sourceJson, normalizedPartCode, patternKey, _signatureProcessingOptions);
        var patternJson = JsonSerializer.Serialize(pattern, SerializerOptions);

        await patternStorageWriter.WriteRawJsonAsync(rawUri, patternJson, "application/json", ct);

        try
        {
            var result = await addPatternRepository.AddPatternAsync(
                request.PartName,
                request.PartCode,
                request.PartDescription,
                request.MachineId,
                userId,
                rawUri,
                request.DeactivatePrevious,
                ct);

            await rabbitMqPublisher.PublishPatternsUpdateAsync(ct);

            return new AddPatternResponse
            {
                PartId = result.PartId,
                PatternId = result.PatternId,
                RawUri = rawUri
            };
        }
        catch
        {
            try
            {
                await patternStorageWriter.DeleteAsync(rawUri, ct);
            }
            catch (Exception compensationEx)
            {
                logger.LogWarning(compensationEx, "Failed to delete pattern file '{RawUri}' after DB error.", rawUri);
            }

            throw;
        }
    }

    public static string NormalizePartCode(string partCode)
    {
        if (string.IsNullOrWhiteSpace(partCode))
        {
            throw new ArgumentException("partCode is required.", nameof(partCode));
        }

        var normalized = partCode.Trim().ToLowerInvariant();
        normalized = normalized.Replace(' ', '_');
        normalized = InvalidPartCodeCharsRegex.Replace(normalized, string.Empty);
        normalized = MultiUnderscoreRegex.Replace(normalized, "_").Trim('_', '-');

        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("partCode cannot be normalized to a valid storage key.", nameof(partCode));
        }

        return normalized;
    }

    public static Guid GetCurrentUserId(IHttpContextAccessor httpContextAccessor)
    {
        string? userIdRaw = httpContextAccessor.HttpContext?
            .User
            .FindFirst(ClaimTypes.NameIdentifier)?
            .Value;

        if (!Guid.TryParse(userIdRaw, out var userId))
        {
            throw new UnauthorizedAccessException("User id claim is missing in JWT token.");
        }

        return userId;
    }

    private Guid GetCurrentUserId()
    {
        return GetCurrentUserId(httpContextAccessor);
    }

    public static PatternJsonDto BuildPattern(
        string sourceJson,
        string className,
        string patternId,
        SignatureProcessingOptions? defaultOptions = null)
    {
        defaultOptions ??= new SignatureProcessingOptions();
        using var document = JsonDocument.Parse(sourceJson);
        var sourceRoot = document.RootElement;
        var root = SignatureSignalProcessor.GetSignalContainer(sourceRoot);
        var metadata = SignatureSignalProcessor.ResolveMetadata(sourceRoot, defaultOptions);
        var sampleRateHz = TryReadInt(root, "sampleRateHz") ?? 1000;
        var sourceCount = TryReadInt(root, "count");
        var windows = SignatureSignalProcessor.ExtractWindows(root, sourceCount);
        if (windows.Count == 0)
        {
            throw new InvalidDataException("Signal windows were not found in source JSON.");
        }

        var count = sourceCount ?? windows[0].Count;
        if (count <= 0)
        {
            count = 50;
        }

        return new PatternJsonDto
        {
            PatternId = patternId,
            ClassName = className,
            SampleRateHz = sampleRateHz,
            Count = count,
            VirtualGround = metadata.VirtualGround,
            InputUnit = metadata.InputUnit,
            Unit = metadata.Unit,
            CtRatio = metadata.CtRatio,
            BurdenOhm = metadata.BurdenOhm,
            AdcReferenceV = metadata.AdcReferenceV,
            AdcResolutionBits = metadata.AdcResolutionBits,
            PreprocessingVersion = metadata.PreprocessingVersion,
            Normalize = true,
            Windows = windows
        };
    }

    private static int? TryReadInt(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var property))
        {
            return null;
        }

        return property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out var value)
            ? value
            : null;
    }

    private static double? TryReadDouble(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var property))
        {
            return null;
        }

        return property.ValueKind == JsonValueKind.Number && property.TryGetDouble(out var value)
            ? value
            : null;
    }
}
