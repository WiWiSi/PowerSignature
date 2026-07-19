using PowerSignature.Application.DTO;
using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Interfaces;

public interface IMachineTypeRepository
{
    Task<IReadOnlyList<MachineType>> GetAllAsync(CancellationToken ct);
    
    Task ExecuteAddMachineTypesAsync(AddMachineTypesDto request, CancellationToken ct);
}