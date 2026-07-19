namespace PowerSignature.Application.Interfaces;

public interface IPatternStorageWriter
{
    Task WriteRawJsonAsync(string rawUri, string json, string contentType, CancellationToken cancellationToken = default);
    Task DeleteAsync(string rawUri, CancellationToken cancellationToken = default);
}
