using PowerSignature.Application.DTO;

namespace PowerSignature.Application.Interfaces;

public interface IChangeBindingsRepository
{
    Task ChangeBindingAsync(ChangeBindings request, CancellationToken ct);
}