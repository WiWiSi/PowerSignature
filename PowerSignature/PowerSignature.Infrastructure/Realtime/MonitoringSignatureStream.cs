using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using PowerSignature.Application.DTO.Signal;
using PowerSignature.Application.Interfaces;
using PowerSignature.Application.Services;

namespace PowerSignature.Infrastructure.Realtime;

public sealed class MonitoringSignatureStream(
    IOptions<SignatureProcessingOptions> signatureProcessingOptions) : IMonitoringSignatureStream
{
    private const int CycleLength = 300;
    private const string DefaultActiveProgram = "LIVE_CONTROLLER_SIGNAL";
    private const double DefaultConfidence = 1.0;

    private readonly ConcurrentDictionary<string, ConcurrentDictionary<Guid, WebSocket>> _clients = new();
    private readonly ConcurrentDictionary<string, long> _sequenceByEquipment = new();
    private readonly ConcurrentDictionary<string, LeaderState> _leaderByEquipment = new();
    private readonly ConcurrentDictionary<string, object> _locks = new();
    private readonly SignatureProcessingOptions _signatureProcessingOptions = signatureProcessingOptions.Value;
    private long _publishCounter;

    public Task<Guid> AddClientAsync(
        string equipmentId,
        WebSocket socket,
        CancellationToken cancellationToken = default)
    {
        var key = NormalizeEquipmentKey(equipmentId);
        var bucket = _clients.GetOrAdd(key, _ => []);
        var clientId = Guid.NewGuid();
        bucket[clientId] = socket;
        Console.WriteLine($"[WS-STREAM] client connected | key={key} | bucket={bucket.Count}");
        return Task.FromResult(clientId);
    }

    public Task RemoveClientAsync(string equipmentId, Guid clientId)
    {
        var key = NormalizeEquipmentKey(equipmentId);
        if (_clients.TryGetValue(key, out var bucket))
        {
            bucket.TryRemove(clientId, out _);
            if (bucket.IsEmpty)
            {
                _clients.TryRemove(key, out _);
            }
            Console.WriteLine($"[WS-STREAM] client removed | key={key} | bucket={bucket.Count}");
        }

        return Task.CompletedTask;
    }

    public Task UpdateLeaderAsync(
        string equipmentId,
        string activeProgram,
        double confidence,
        CancellationToken cancellationToken = default)
    {
        var key = NormalizeEquipmentKey(equipmentId);
        _leaderByEquipment[key] = new LeaderState
        {
            ActiveProgram = string.IsNullOrWhiteSpace(activeProgram) ? DefaultActiveProgram : activeProgram,
            Confidence = Math.Clamp(confidence, 0d, 1d),
        };

        return Task.CompletedTask;
    }

    public async Task PublishStatusAsync(
        string equipmentId,
        string statusName,
        DateTimeOffset changedAtUtc,
        CancellationToken cancellationToken = default)
    {
        var key = NormalizeEquipmentKey(equipmentId);
        var sockets = GetTargetSockets(key);
        if (sockets.Count == 0)
        {
            return;
        }

        var payload = JsonSerializer.Serialize(new
        {
            type = "status",
            equipmentId = key,
            statusName,
            changedAt = changedAtUtc
        });

        var bytes = Encoding.UTF8.GetBytes(payload);
        var brokenClients = new List<(string key, Guid id)>();

        foreach (var item in sockets)
        {
            if (item.socket.State != WebSocketState.Open)
            {
                brokenClients.Add((item.key, item.id));
                continue;
            }

            try
            {
                await item.socket.SendAsync(bytes, WebSocketMessageType.Text, true, cancellationToken);
            }
            catch (WebSocketException)
            {
                brokenClients.Add((item.key, item.id));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
        }

        foreach (var broken in brokenClients)
        {
            if (_clients.TryGetValue(broken.key, out var bucket))
            {
                bucket.TryRemove(broken.id, out _);
            }
        }
    }

    public async Task PublishWindowAsync(
        string equipmentId,
        IReadOnlyList<double> values,
        DateTimeOffset sampledAtUtc,
        CancellationToken cancellationToken = default)
    {
        if (values.Count == 0) return;

        var key = NormalizeEquipmentKey(equipmentId);
        var sockets = GetTargetSockets(key);
        if (sockets.Count == 0)
        {
            return;
        }
        var leader = _leaderByEquipment.TryGetValue(key, out var value)
            ? value
            : new LeaderState
            {
                ActiveProgram = DefaultActiveProgram,
                Confidence = DefaultConfidence
            };
        var processing = SignatureSignalProcessor.BuildMetadata(_signatureProcessingOptions);
        var currentValues = SignatureSignalProcessor.ConvertToCurrent(values, processing);

        var sync = _locks.GetOrAdd(key, _ => new object());
        long sequenceStart;

        lock (sync)
        {
            sequenceStart = _sequenceByEquipment.TryGetValue(key, out var seq) ? seq : 0;
            _sequenceByEquipment[key] = sequenceStart + currentValues.Length;
        }

        var brokenClients = new List<(string key, Guid id)>();

        for (var i = 0; i < currentValues.Length; i++)
        {
            var sequence = sequenceStart + i;
            var sample = (int)(sequence % CycleLength);
            var cycleId = (int)(sequence / CycleLength);
            var amp = Math.Round(currentValues[i], 3);

            var payload = JsonSerializer.Serialize(new
            {
                equipmentId = key,
                activeProgram = leader.ActiveProgram,
                confidence = leader.Confidence,
                unit = "A",
                sample,
                amp,
                cycleId,
                sampledAt = sampledAtUtc,
            });

            var bytes = Encoding.UTF8.GetBytes(payload);

            foreach (var item in sockets)
            {
                if (item.socket.State != WebSocketState.Open)
                {
                    brokenClients.Add((item.key, item.id));
                    continue;
                }

                try
                {
                    await item.socket.SendAsync(bytes, WebSocketMessageType.Text, true, cancellationToken);
                }
                catch (WebSocketException)
                {
                    brokenClients.Add((item.key, item.id));
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
            }
        }

        var publishNo = Interlocked.Increment(ref _publishCounter);
        if (publishNo <= 10 || publishNo % 100 == 0)
        {
            Console.WriteLine(
                $"[WS-STREAM] publish | key={key} | values={values.Count} | targets={sockets.Count} | totalPublishes={publishNo}");
        }

        foreach (var broken in brokenClients)
        {
            if (_clients.TryGetValue(broken.key, out var bucket))
            {
                bucket.TryRemove(broken.id, out _);
            }
        }
    }

    private List<(string key, Guid id, WebSocket socket)> GetTargetSockets(string key)
    {
        var result = new List<(string key, Guid id, WebSocket socket)>();

        if (_clients.TryGetValue(key, out var exactClients))
        {
            result.AddRange(exactClients.Select(item => (key, item.Key, item.Value)));
        }

        if (_clients.TryGetValue(IMonitoringSignatureStream.AllEquipmentKey, out var allClients))
        {
            result.AddRange(allClients.Select(item => (IMonitoringSignatureStream.AllEquipmentKey, item.Key, item.Value)));
        }

        return result;
    }

    private static string NormalizeEquipmentKey(string equipmentId)
    {
        return string.IsNullOrWhiteSpace(equipmentId)
            ? IMonitoringSignatureStream.AllEquipmentKey
            : equipmentId.Trim();
    }

    private sealed class LeaderState
    {
        public string ActiveProgram { get; init; } = DefaultActiveProgram;
        public double Confidence { get; init; } = DefaultConfidence;
    }
}
