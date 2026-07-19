using PowerSignature.Application.DTO;

namespace PowerSignature.Application.Interfaces;

public interface ICreateUserWithBindingsRepository
{
    Task<Guid> CreateUserWithBindingsAsync(
        string login,
        string passwordHash,
        string firstName,
        string lastName,
        string? surname,
        string roleCode,
        IReadOnlyList<CreateUserBinding>? bindings,
        CancellationToken ct);
}
