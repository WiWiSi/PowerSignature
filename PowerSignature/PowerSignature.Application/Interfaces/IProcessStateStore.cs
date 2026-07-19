using PowerSignature.Application.DTO.Signal;

namespace PowerSignature.Application.Interfaces;

public interface IProcessStateStore
{
    Task<ProcessStateDto?> GetAsync(string deviceId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProcessStateDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task SetAsync(ProcessStateDto state, CancellationToken cancellationToken = default);
    Task RemoveAsync(string deviceId, CancellationToken cancellationToken = default);
}
