using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using PowerSignature.Application.Interfaces;
using PowerSignature.Application.DTO.Signal;

namespace PowerSignature.Infrastructure.RabbitMq;

public sealed class MachineStatusSyncService(
    IServiceScopeFactory serviceScopeFactory,
    IProcessStateStore processStateStore,
    IMonitoringSignatureStream monitoringSignatureStream,
    IOptions<RabbitMqOptions> options) : BackgroundService
{
    private const string WorkStatusName = "В работе";
    private const string OfflineStatusName = "Нет связи";
    private const string ReviewStatusName = "Нужна проверка";
    private static readonly TimeSpan SyncInterval = TimeSpan.FromSeconds(5);

    private readonly RabbitMqOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SyncStatusesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error while syncing machine statuses:");
                Console.WriteLine(ex);
            }

            await Task.Delay(SyncInterval, stoppingToken);
        }
    }

    private async Task SyncStatusesAsync(CancellationToken cancellationToken)
    {
        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var rabbitMqManagementService = scope.ServiceProvider.GetRequiredService<IRabbitMqManagementService>();
        var machineStatusSyncRepository = scope.ServiceProvider.GetRequiredService<IMachineStatusSyncRepository>();

        var connectedUsernames = await rabbitMqManagementService.GetConnectedUsernamesAsync(cancellationToken);
        var activeBindings = await machineStatusSyncRepository.GetActiveBindingsAsync(cancellationToken);
        var processStates = await processStateStore.GetAllAsync(cancellationToken);
        var activeProcessDeviceIds = BuildActiveProcessDeviceIds(processStates);

        foreach (var binding in activeBindings)
        {
            var isConnected = connectedUsernames.Contains(binding.Username, StringComparer.OrdinalIgnoreCase);
            var deviceId = ExtractDeviceId(binding.Topic, binding.Username);
            var hasActiveProcess = activeProcessDeviceIds.Contains(deviceId);

            string desiredStatus;
            if (!isConnected)
            {
                desiredStatus = OfflineStatusName;
            }
            else if (hasActiveProcess)
            {
                desiredStatus = WorkStatusName;
            }
            else
            {
                desiredStatus = ReviewStatusName;
            }

            if (string.Equals(binding.CurrentStatusName, desiredStatus, StringComparison.Ordinal))
            {
                continue;
            }

            await machineStatusSyncRepository.SetCurrentStatusAsync(binding.MachineId, desiredStatus, cancellationToken);
            await monitoringSignatureStream.PublishStatusAsync(
                deviceId,
                desiredStatus,
                DateTimeOffset.UtcNow,
                cancellationToken);
        }
    }

    private HashSet<string> BuildActiveProcessDeviceIds(IReadOnlyList<ProcessStateDto> processStates)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var deviceIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var processState in processStates)
        {
            if (now - processState.LastUpdatedAt > _options.ProcessTimeoutMs)
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(processState.DeviceId))
            {
                deviceIds.Add(processState.DeviceId.Trim());
            }
        }

        return deviceIds;
    }

    private static string ExtractDeviceId(string topic, string username)
    {
        if (!string.IsNullOrWhiteSpace(topic))
        {
            var normalizedTopic = topic.Replace('/', '.');
            var parts = normalizedTopic.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length >= 3 &&
                string.Equals(parts[0], "stm", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(parts[^1], "data", StringComparison.OrdinalIgnoreCase))
            {
                return parts[1];
            }
        }

        return NormalizeUsername(username);
    }

    private static string NormalizeUsername(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return string.Empty;
        }

        var normalized = username.Trim();
        const string prefix = "device_";
        return normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? normalized[prefix.Length..]
            : normalized;
    }
}
