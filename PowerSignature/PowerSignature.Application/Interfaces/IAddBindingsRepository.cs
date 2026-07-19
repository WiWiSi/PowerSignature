using PowerSignature.Application.DTO;

namespace PowerSignature.Application.Interfaces;

public interface IAddBindingsRepository
{
    Task ExecuteAddMachinesAsync(AddBindings request, CancellationToken ct);
}