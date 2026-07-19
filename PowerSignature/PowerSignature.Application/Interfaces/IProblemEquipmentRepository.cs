using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Interfaces;

public interface IProblemEquipmentRepository
{
    Task<IReadOnlyList<ProblemEquipment>> GetAllProblemAsync(
        CancellationToken ct,
        int idleThresholdMinutes = 30,
        int unknownCyclesHours = 24,
        int limit = 10);
}