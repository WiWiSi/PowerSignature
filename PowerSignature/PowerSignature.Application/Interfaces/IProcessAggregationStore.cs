using PowerSignature.Application.DTO.Signal;

namespace PowerSignature.Application.Interfaces;

public interface IProcessAggregationStore
{
    Task<ProcessAggregationDto?> GetAsync(Guid processId, CancellationToken cancellationToken = default);
    Task SetAsync(ProcessAggregationDto aggregation, CancellationToken cancellationToken = default);
    Task RemoveAsync(Guid processId, CancellationToken cancellationToken = default);
}