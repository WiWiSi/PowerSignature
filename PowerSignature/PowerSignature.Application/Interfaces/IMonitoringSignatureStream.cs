using System.Net.WebSockets;

namespace PowerSignature.Application.Interfaces;

public interface IMonitoringSignatureStream
{
    const string AllEquipmentKey = "*";

    Task<Guid> AddClientAsync(string equipmentId, WebSocket socket, CancellationToken cancellationToken = default);
    Task RemoveClientAsync(string equipmentId, Guid clientId);
    Task UpdateLeaderAsync(
        string equipmentId,
        string activeProgram,
        double confidence,
        CancellationToken cancellationToken = default);
    Task PublishStatusAsync(
        string equipmentId,
        string statusName,
        DateTimeOffset changedAtUtc,
        CancellationToken cancellationToken = default);
    Task PublishWindowAsync(
        string equipmentId,
        IReadOnlyList<double> values,
        DateTimeOffset sampledAtUtc,
        CancellationToken cancellationToken = default);
}
