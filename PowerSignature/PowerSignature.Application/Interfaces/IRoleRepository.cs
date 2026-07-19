using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Interfaces;

public interface IRoleRepository
{
    Task<IReadOnlyList<Role>> GetAllAsync(CancellationToken ct);
}
