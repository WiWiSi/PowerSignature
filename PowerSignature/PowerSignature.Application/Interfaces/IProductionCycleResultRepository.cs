namespace PowerSignature.Application.Interfaces;

public interface IProductionCycleResultRepository
{
    Task SaveProductionCycleResultAsync(
        Guid processId,
        string deviceUid,
        DateTimeOffset startedAt,
        DateTimeOffset endedAt,
        string predictedClass,
        bool isUnknown,
        double confidence,
        string rawUri,
        CancellationToken cancellationToken = default);
}
