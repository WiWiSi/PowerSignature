using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Interfaces;

public interface IEventLogRepository
{
    Task<IReadOnlyList<EventLog>> GetEventLogAsync(DateTimeOffset dateFrom, DateTimeOffset dateTo, CancellationToken ct);
}
