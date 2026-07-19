using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Interfaces;

public interface IWaitingControllerRepository
{
    Task<IReadOnlyList<WaitingСontroller>> GetAllAsync(CancellationToken ct);
}