using System.Text.Json;
using Microsoft.Extensions.Options;
using PowerSignature.Application.DTO.Signal;
using PowerSignature.Application.Interfaces;
using StackExchange.Redis;

namespace PowerSignature.Infrastructure.Valkey;

public sealed class ValkeyProcessAggregationStore : IProcessAggregationStore
{
    private readonly ValkeyOptions _options;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly IConnectionMultiplexer _valkey;

    public ValkeyProcessAggregationStore(
        IOptions<ValkeyOptions> options,
        IConnectionMultiplexer valkey)
    {
        _options = options.Value;
        _valkey = valkey;

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };
    }

    public async Task<ProcessAggregationDto?> GetAsync(Guid processId, CancellationToken cancellationToken = default)
    {
        var db = _valkey.GetDatabase(_options.DefaultDatabase);
        var key = BuildKey(processId);

        var value = await db.StringGetAsync(key);

        if (value.IsNullOrEmpty)
            return null;

        return JsonSerializer.Deserialize<ProcessAggregationDto>(value.ToString(), _jsonOptions);
    }

    public async Task SetAsync(ProcessAggregationDto aggregation, CancellationToken cancellationToken = default)
    {
        var db = _valkey.GetDatabase(_options.DefaultDatabase);
        var key = BuildKey(aggregation.ProcessId);

        var json = JsonSerializer.Serialize(aggregation, _jsonOptions);

        await db.StringSetAsync(key, json, expiry: TimeSpan.FromHours(2));
    }

    public async Task RemoveAsync(Guid processId, CancellationToken cancellationToken = default)
    {
        var db = _valkey.GetDatabase(_options.DefaultDatabase);
        var key = BuildKey(processId);

        await db.KeyDeleteAsync(key);
    }

    private static string BuildKey(Guid processId)
        => $"process-aggregation:{processId}";
}
