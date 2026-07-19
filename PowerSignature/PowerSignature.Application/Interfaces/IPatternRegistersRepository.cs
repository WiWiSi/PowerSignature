using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Interfaces;

public interface IPatternRegistersRepository
{
    Task<IReadOnlyList<PatternRegister>> GetAllAsync(CancellationToken ct);
}