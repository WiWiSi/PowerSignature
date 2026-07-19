namespace PowerSignature.Application.DTO.Pattern;

public sealed class AddPatternResponse
{
    public Guid PartId { get; init; }
    public Guid PatternId { get; init; }
    public string RawUri { get; init; } = null!;
}
