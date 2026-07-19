namespace PowerSignature.Application.Interfaces;

public interface IEnterpriseAnalyticsRepository
{
    Task<string> GetEnterpriseAnalyticsAsync(
        DateTimeOffset dateFrom,
        DateTimeOffset dateTo,
        Guid? workshopId,
        short? machineTypeId,
        CancellationToken ct);
}
