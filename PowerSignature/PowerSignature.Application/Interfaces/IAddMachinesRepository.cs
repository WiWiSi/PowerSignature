using PowerSignature.Application.DTO;

namespace PowerSignature.Application.Interfaces;

public interface IAddMachinesRepository
{
    Task ExecuteAddMachinesAsync(AddMachines request, CancellationToken ct);
}