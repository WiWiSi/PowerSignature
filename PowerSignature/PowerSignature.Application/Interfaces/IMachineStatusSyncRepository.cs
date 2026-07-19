using PowerSignature.Application.DTO.Status;

namespace PowerSignature.Application.Interfaces;

public interface IMachineStatusSyncRepository
{
    Task<IReadOnlyList<ActiveMachineBindingStatusDto>> GetActiveBindingsAsync(CancellationToken cancellationToken = default);
    Task SetCurrentStatusAsync(Guid machineId, string statusName, CancellationToken cancellationToken = default);
    Task SetCurrentStatusAsync(Guid machineId, string statusName, DateTimeOffset effectiveAt, CancellationToken cancellationToken = default);
    Task SetCurrentStatusByDeviceAsync(string deviceId, string statusName, DateTimeOffset effectiveAt, CancellationToken cancellationToken = default);
}
