using PowerSignature.Application.DTO.Signal;
using PowerSignature.Application.Interfaces;

namespace PowerSignature.Tests.Infrastructure;

internal sealed class InMemoryProcessAggregationStore : IProcessAggregationStore
{
    private readonly Dictionary<Guid, ProcessAggregationDto> _items = new();

    public Task<ProcessAggregationDto?> GetAsync(Guid processId, CancellationToken cancellationToken = default)
    {
        _items.TryGetValue(processId, out var item);
        return Task.FromResult(item);
    }

    public Task SetAsync(ProcessAggregationDto aggregation, CancellationToken cancellationToken = default)
    {
        _items[aggregation.ProcessId] = aggregation;
        return Task.CompletedTask;
    }

    public Task RemoveAsync(Guid processId, CancellationToken cancellationToken = default)
    {
        _items.Remove(processId);
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryProcessStateStore : IProcessStateStore
{
    private readonly Dictionary<string, ProcessStateDto> _items = new(StringComparer.OrdinalIgnoreCase);

    public Task<ProcessStateDto?> GetAsync(string deviceId, CancellationToken cancellationToken = default)
    {
        _items.TryGetValue(deviceId, out var item);
        return Task.FromResult(item);
    }

    public Task<IReadOnlyList<ProcessStateDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<ProcessStateDto>>(_items.Values.ToList());
    }

    public Task SetAsync(ProcessStateDto state, CancellationToken cancellationToken = default)
    {
        _items[state.DeviceId] = state;
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string deviceId, CancellationToken cancellationToken = default)
    {
        _items.Remove(deviceId);
        return Task.CompletedTask;
    }
}
