using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PowerSignature.Application.DTO.Pattern;
using PowerSignature.Application.DTO.Signal;
using PowerSignature.Application.Interfaces;

namespace PowerSignature.Application.Services;

public sealed class AddUnknownCyclePatternService(
    IAddUnknownCyclePatternRepository repository,
    IPatternStorageReader patternStorageReader,
    IPatternStorageWriter patternStorageWriter,
    IRabbitMqPublisher rabbitMqPublisher,
    IHttpContextAccessor httpContextAccessor,
    IOptions<SignatureProcessingOptions> signatureProcessingOptions,
    ILogger<AddUnknownCyclePatternService> logger)
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };
    private readonly SignatureProcessingOptions _signatureProcessingOptions = signatureProcessingOptions.Value;

    public async Task<AddUnknownCyclePatternResponse> AddAsync(
        AddUnknownCyclePatternRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.ProductionCycleId == Guid.Empty)
        {
            throw new ArgumentException("productionCycleId is required.", nameof(request.ProductionCycleId));
        }

        if (request.PartId == Guid.Empty)
        {
            throw new ArgumentException("partId is required.", nameof(request.PartId));
        }

        var seed = await repository.GetExistingPartPatternSeedAsync(request.PartId, ct);
        if (seed is null)
        {
            throw new FileNotFoundException($"Pattern seed for part '{request.PartId}' was not found.");
        }

        var productionCycle = await repository.GetProductionCycleRawUriAsync(request.ProductionCycleId, ct);
        if (!productionCycle.Found)
        {
            throw new FileNotFoundException($"Production cycle '{request.ProductionCycleId}' was not found.");
        }

        if (string.IsNullOrWhiteSpace(productionCycle.RawUri))
        {
            throw new ArgumentException("Requested production cycle does not contain rawUri.");
        }

        var userId = AddPatternService.GetCurrentUserId(httpContextAccessor);
        var sourceJson = await patternStorageReader.ReadRawJsonAsync(productionCycle.RawUri, ct);

        var normalizedPartCode = AddPatternService.NormalizePartCode(seed.PartCode);
        var version = await repository.GetNextPatternVersionAsync(seed.PartId, normalizedPartCode, ct);
        var patternKey = $"{normalizedPartCode}_v{version}";
        var rawUri = $"patterns/{normalizedPartCode}/{patternKey}.json";
        var pattern = AddPatternService.BuildPattern(sourceJson, normalizedPartCode, patternKey, _signatureProcessingOptions);
        var patternJson = JsonSerializer.Serialize(pattern, SerializerOptions);

        await patternStorageWriter.WriteRawJsonAsync(rawUri, patternJson, "application/json", ct);

        try
        {
            var patternId = await repository.CreatePatternAndAttachToProductionCycleAsync(
                seed.PartId,
                seed.MachineId,
                userId,
                rawUri,
                request.ProductionCycleId,
                ct);

            await rabbitMqPublisher.PublishPatternsUpdateAsync(ct);

            return new AddUnknownCyclePatternResponse
            {
                PartId = seed.PartId,
                PatternId = patternId,
                ProductionCycleId = request.ProductionCycleId,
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
}
