using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Interfaces;

public interface IListWorkshopSectionRepository
{
    Task<IReadOnlyList<ListWorkshopSection>> GetAllAsync(CancellationToken ct);
}