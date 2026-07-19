using PowerSignature.Application.DTO.Pattern;

namespace PowerSignature.Application.Interfaces;

public interface IPatternStorageReader
{
    Task<PatternJsonDto> ReadPatternAsync(string rawUri, CancellationToken cancellationToken = default);
    Task<string> ReadRawJsonAsync(string rawUri, CancellationToken cancellationToken = default);
}
