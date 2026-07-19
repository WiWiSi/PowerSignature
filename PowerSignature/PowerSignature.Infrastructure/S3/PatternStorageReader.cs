using System.Text.Json;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using PowerSignature.Application.DTO.Pattern;
using PowerSignature.Application.Interfaces;

namespace PowerSignature.Infrastructure.S3;

public sealed class PatternStorageReader(
    IAmazonS3 s3Client,
    IOptions<S3Options> options) : IPatternStorageReader, IPatternStorageWriter
{
    private readonly S3Options _options = options.Value;

    public async Task<PatternJsonDto> ReadPatternAsync(string rawUri, CancellationToken cancellationToken = default)
    {
        var rawJson = await ReadRawJsonAsync(rawUri, cancellationToken);
        var model = JsonSerializer.Deserialize<PatternJsonDto>(rawJson, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (model is null)
        {
            throw new InvalidDataException("Pattern JSON is empty or invalid.");
        }

        return model;
    }

    public async Task<string> ReadRawJsonAsync(string rawUri, CancellationToken cancellationToken = default)
    {
        var (bucketName, objectKey) = ParseAndValidateRawUri(rawUri);

        var request = new GetObjectRequest
        {
            BucketName = bucketName,
            Key = objectKey
        };

        try
        {
            using var response = await s3Client.GetObjectAsync(request, cancellationToken);
            using var reader = new StreamReader(response.ResponseStream);
            return await reader.ReadToEndAsync(cancellationToken);
        }
        catch (AmazonS3Exception ex) when (string.Equals(ex.ErrorCode, "NoSuchKey", StringComparison.OrdinalIgnoreCase))
        {
            throw new FileNotFoundException($"Pattern object was not found for key '{objectKey}'.", ex);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            throw new FileNotFoundException($"Pattern object was not found for key '{objectKey}'.", ex);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.Forbidden || ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedAccessException("Access denied while reading pattern from storage.", ex);
        }
        catch (AmazonS3Exception ex)
        {
            throw new IOException("Storage request to S3-compatible service failed.", ex);
        }
    }

    public async Task WriteRawJsonAsync(
        string rawUri,
        string json,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        var (bucketName, objectKey) = ParseAndValidateRawUri(rawUri);
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json));

        var request = new PutObjectRequest
        {
            BucketName = bucketName,
            Key = objectKey,
            InputStream = stream,
            ContentType = contentType
        };

        try
        {
            await s3Client.PutObjectAsync(request, cancellationToken);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.Forbidden || ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedAccessException("Access denied while writing pattern to storage.", ex);
        }
        catch (AmazonS3Exception ex)
        {
            throw new IOException("Storage request to S3-compatible service failed.", ex);
        }
    }

    public async Task DeleteAsync(string rawUri, CancellationToken cancellationToken = default)
    {
        var (bucketName, objectKey) = ParseAndValidateRawUri(rawUri);

        try
        {
            await s3Client.DeleteObjectAsync(new DeleteObjectRequest
            {
                BucketName = bucketName,
                Key = objectKey
            }, cancellationToken);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.Forbidden || ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedAccessException("Access denied while deleting pattern from storage.", ex);
        }
        catch (AmazonS3Exception ex)
        {
            throw new IOException("Storage request to S3-compatible service failed.", ex);
        }
    }

    private (string BucketName, string ObjectKey) ParseAndValidateRawUri(string rawUri)
    {
        if (string.IsNullOrWhiteSpace(rawUri))
        {
            throw new ArgumentException("rawUri is required.", nameof(rawUri));
        }

        if (!Uri.TryCreate(rawUri, UriKind.Absolute, out var uri))
        {
            return ParseRelativeRawUri(rawUri);
        }

        if (!string.Equals(uri.Scheme, "s3", StringComparison.OrdinalIgnoreCase))
        {
            return ParseRelativeRawUri(rawUri);
        }

        var objectKey = uri.AbsolutePath.TrimStart('/');
        if (string.IsNullOrWhiteSpace(objectKey))
        {
            throw new ArgumentException("rawUri object key is empty.", nameof(rawUri));
        }

        var bucketName = string.IsNullOrWhiteSpace(uri.Host)
            ? _options.BucketName
            : uri.Host;

        if (string.IsNullOrWhiteSpace(bucketName))
        {
            throw new ArgumentException("rawUri bucket is empty and default bucket is not configured.", nameof(rawUri));
        }

        return (bucketName, objectKey);
    }

    private (string BucketName, string ObjectKey) ParseRelativeRawUri(string rawUri)
    {
        var objectKey = rawUri.Trim().TrimStart('/');

        var bucketPrefix = $"{_options.BucketName.Trim('/')}/";
        if (!string.IsNullOrWhiteSpace(_options.BucketName) &&
            objectKey.StartsWith(bucketPrefix, StringComparison.OrdinalIgnoreCase))
        {
            objectKey = objectKey[bucketPrefix.Length..];
        }

        if (string.IsNullOrWhiteSpace(objectKey))
        {
            throw new ArgumentException("rawUri object key is empty.", nameof(rawUri));
        }

        if (string.IsNullOrWhiteSpace(_options.BucketName))
        {
            throw new ArgumentException("Default bucket is not configured for relative rawUri.", nameof(rawUri));
        }

        return (_options.BucketName, objectKey);
    }
}
