using System.Text.Json;
using Microsoft.Extensions.Options;
using PowerSignature.Application.DTO.Signal;
using PowerSignature.Application.Interfaces;
using StackExchange.Redis;

namespace PowerSignature.Infrastructure.Valkey;

public sealed class ValkeyProcessStateStore : IProcessStateStore
{
    private readonly ValkeyOptions _options;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly IConnectionMultiplexer _valkey;

    public ValkeyProcessStateStore(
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

    public async Task<ProcessStateDto?> GetAsync(
        string deviceId,
        CancellationToken cancellationToken = default)
    {
        var db = _valkey.GetDatabase(_options.DefaultDatabase);
        var key = BuildKey(deviceId);

        var value = await db.StringGetAsync(key);

        if (value.IsNullOrEmpty)
            return null;

        return JsonSerializer.Deserialize<ProcessStateDto>(value!.ToString(), _jsonOptions);
    }

    public async Task<IReadOnlyList<ProcessStateDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var endpoint = _valkey.GetEndPoints().FirstOrDefault()
                       ?? throw new InvalidOperationException("Valkey endpoint is not configured.");
        var server = _valkey.GetServer(endpoint);
        var db = _valkey.GetDatabase(_options.DefaultDatabase);
        var items = new List<ProcessStateDto>();

        await foreach (var key in server.KeysAsync(_options.DefaultDatabase, "process-state:*"))
        {
            var value = await db.StringGetAsync(key);
            if (value.IsNullOrEmpty)
            {
                continue;
            }

            var state = JsonSerializer.Deserialize<ProcessStateDto>(value.ToString(), _jsonOptions);
            if (state is not null)
            {
                items.Add(state);
            }
        }

        return items;
    }

    public async Task SetAsync(
        ProcessStateDto state,
        CancellationToken cancellationToken = default)
    {
        var db = _valkey.GetDatabase(_options.DefaultDatabase);
        var key = BuildKey(state.DeviceId);

        var json = JsonSerializer.Serialize(state, _jsonOptions);

        await db.StringSetAsync(key, json, expiry: TimeSpan.FromHours(1));
    }

    public async Task RemoveAsync(
        string deviceId,
        CancellationToken cancellationToken = default)
    {
        var db = _valkey.GetDatabase(_options.DefaultDatabase);
        var key = BuildKey(deviceId);

        await db.KeyDeleteAsync(key);
    }

    private static string BuildKey(string deviceId)
        => $"process-state:{deviceId}";
}
