using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Interfaces;

public interface IPatternRepository
{
    Task<IReadOnlyList<Pattern>> GetAllAsync(CancellationToken ct);
    Task<bool> SetIsActiveAsync(Guid patternId, bool isActive, CancellationToken ct);
}
