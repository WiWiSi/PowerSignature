namespace PowerSignature.Infrastructure.Postgresql.QueryModels;

public sealed class AddPatternDbResult
{
    public Guid PartId { get; init; }
    public Guid PatternId { get; init; }
}
