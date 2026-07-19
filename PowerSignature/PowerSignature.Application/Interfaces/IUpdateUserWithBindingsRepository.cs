using PowerSignature.Application.DTO;

namespace PowerSignature.Application.Interfaces;

public interface IUpdateUserWithBindingsRepository
{
    Task UpdateUserWithBindingsAsync(
        Guid userId,
        string firstName,
        string lastName,
        string? surname,
        string roleCode,
        IReadOnlyList<CreateUserBinding>? bindings,
        CancellationToken ct);
}
