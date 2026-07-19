using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Interfaces;

public interface IAttentionEquipmentRepository
{
    Task<IReadOnlyList<AttentionEquipment>> GetAttentionEquipmentAsync(CancellationToken ct);
}
