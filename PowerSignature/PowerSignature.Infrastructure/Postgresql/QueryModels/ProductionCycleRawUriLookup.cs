namespace PowerSignature.Infrastructure.Postgresql.QueryModels;

public sealed class ProductionCycleRawUriLookup
{
    public Guid Id { get; init; }
    public string? RawUri { get; init; }
}
