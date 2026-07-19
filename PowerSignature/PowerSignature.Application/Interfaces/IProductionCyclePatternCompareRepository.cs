using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Interfaces;

public interface IProductionCyclePatternCompareRepository
{
    Task<ProductionCyclePatternCompare?> GetByProductionCycleIdAsync(Guid productionCycleId, CancellationToken ct);
    Task<IReadOnlyList<ProductionCyclePatternCompare>> GetAllByProductionCycleAsync(CancellationToken ct);
}
