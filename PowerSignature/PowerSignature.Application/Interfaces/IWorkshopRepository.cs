using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Interfaces;

public interface IWorkshopRepository
{
    Task<IReadOnlyList<Workshop>> GetAllAsync(CancellationToken ct);
}