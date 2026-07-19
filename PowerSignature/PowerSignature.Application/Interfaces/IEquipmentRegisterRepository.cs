using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Interfaces;

public interface IEquipmentRegisterRepository
{
    Task<IReadOnlyList<EquipmentRegister>> GetAllAsync(CancellationToken ct);
}