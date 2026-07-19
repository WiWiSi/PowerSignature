using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Interfaces;

public interface IInfoDashboardRepository
{
    Task<IReadOnlyList<InfoDashboard>> GetInfoDashboardAsync(CancellationToken ct);
}