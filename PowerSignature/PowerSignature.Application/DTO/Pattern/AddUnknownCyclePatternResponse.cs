namespace PowerSignature.Application.DTO.Pattern;

public sealed class AddUnknownCyclePatternResponse
{
    public Guid PartId { get; init; }
    public Guid PatternId { get; init; }
    public Guid ProductionCycleId { get; init; }
    public string RawUri { get; init; } = null!;
}
