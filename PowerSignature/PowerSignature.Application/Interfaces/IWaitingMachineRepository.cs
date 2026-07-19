using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Interfaces;

public interface IWaitingMachineRepository
{
    Task<IReadOnlyList<WaitingMachine>> GetAllAsync(CancellationToken ct);
}