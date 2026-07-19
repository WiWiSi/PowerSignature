namespace PowerSignature.Application.Interfaces;

public interface IActualSignatureStorage
{
    Task<string> SaveFinalResultAsync(
        string deviceId,
        Guid processId,
        object finalResult,
        object aggregation,
        CancellationToken cancellationToken = default);
}
