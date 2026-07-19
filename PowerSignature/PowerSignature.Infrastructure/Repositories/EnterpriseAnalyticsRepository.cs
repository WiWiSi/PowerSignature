using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PowerSignature.Application.Interfaces;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public sealed class EnterpriseAnalyticsRepository(AppDbContext db, IHttpContextAccessor httpContextAccessor)
    : IEnterpriseAnalyticsRepository
{
    public async Task<string> GetEnterpriseAnalyticsAsync(
        DateTimeOffset dateFrom,
        DateTimeOffset dateTo,
        Guid? workshopId,
        short? machineTypeId,
        CancellationToken ct)
    {
        var userIdRaw = httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdRaw, out _))
        {
            throw new UnauthorizedAccessException("User id claim is missing in JWT token.");
        }

        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "select power_signature.get_enterprise_analytics(@p_date_from, @p_date_to, @p_workshop_id, @p_machine_type_id)::text";

        command.Parameters.Add(new NpgsqlParameter("p_date_from", NpgsqlTypes.NpgsqlDbType.TimestampTz)
        {
            Value = dateFrom.ToUniversalTime()
        });
        command.Parameters.Add(new NpgsqlParameter("p_date_to", NpgsqlTypes.NpgsqlDbType.TimestampTz)
        {
            Value = dateTo.ToUniversalTime()
        });
        command.Parameters.Add(new NpgsqlParameter("p_workshop_id", NpgsqlTypes.NpgsqlDbType.Uuid)
        {
            Value = workshopId ?? (object)DBNull.Value
        });
        command.Parameters.Add(new NpgsqlParameter("p_machine_type_id", NpgsqlTypes.NpgsqlDbType.Smallint)
        {
            Value = machineTypeId ?? (object)DBNull.Value
        });

        if (command.Connection?.State != ConnectionState.Open)
        {
            await command.Connection!.OpenAsync(ct);
        }

        var result = await command.ExecuteScalarAsync(ct);
        return result as string ?? "{}";
    }
}
