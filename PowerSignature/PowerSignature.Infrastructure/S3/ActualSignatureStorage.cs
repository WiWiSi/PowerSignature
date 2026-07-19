using System.Text;
using System.Text.Json;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using PowerSignature.Application.DTO.Signal;
using PowerSignature.Application.Interfaces;
using PowerSignature.Application.Services;

namespace PowerSignature.Infrastructure.S3;

public sealed class ActualSignatureStorage(
    IAmazonS3 s3Client,
    IOptions<SignatureProcessingOptions> signatureProcessingOptions) : IActualSignatureStorage
{
    private const string FinalResultsBucketName = "works";
    private readonly SignatureProcessingOptions _signatureProcessingOptions = signatureProcessingOptions.Value;

    public async Task<string> SaveFinalResultAsync(
        string deviceId,
        Guid processId,
        object finalResult,
        object aggregation,
        CancellationToken cancellationToken = default)
    {
        var sampledAtUtc = DateTimeOffset.UtcNow;
        var prefix = ResolvePrefix(finalResult);
        var objectKey = $"{prefix}/{sampledAtUtc:yyyyMMdd_HHmmss}_{processId}.json";

        var payload = new
        {
            processId,
            deviceId,
            sampledAt = sampledAtUtc,
            processing = SignatureSignalProcessor.BuildMetadata(_signatureProcessingOptions),
            finalResult,
            aggregation
        };

        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        });

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        var bucketName = FinalResultsBucketName;
        var request = new PutObjectRequest
        {
            BucketName = bucketName,
            Key = objectKey,
            InputStream = stream,
            ContentType = "application/json"
        };

        await s3Client.PutObjectAsync(request, cancellationToken);
        var rawUri = $"s3://{bucketName}/{objectKey}";
        Console.WriteLine($"[S3] saved final process result | key={objectKey} | rawUri={rawUri}");
        return rawUri;
    }

    private static string ResolvePrefix(object finalResult)
    {
        if (finalResult is FinalProcessResultDto typed)
        {
            return NormalizePrefix(typed.PredictedClass);
        }

        if (finalResult is JsonElement element &&
            element.ValueKind == JsonValueKind.Object &&
            element.TryGetProperty("predictedClass", out var predictedClassProperty) &&
            predictedClassProperty.ValueKind == JsonValueKind.String)
        {
            return NormalizePrefix(predictedClassProperty.GetString());
        }

        return "unknown";
    }

    private static string NormalizePrefix(string? predictedClass)
    {
        if (string.IsNullOrWhiteSpace(predictedClass))
        {
            return "unknown";
        }

        var value = predictedClass.Trim().ToLowerInvariant();
        return string.IsNullOrWhiteSpace(value) ? "unknown" : value;
    }
}
