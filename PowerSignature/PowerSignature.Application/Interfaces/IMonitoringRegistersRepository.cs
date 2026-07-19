using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Interfaces;

public interface IMonitoringRegistersRepository
{
    Task<IReadOnlyList<MonitoringRegisters>> GetAllAsync(CancellationToken ct);
}