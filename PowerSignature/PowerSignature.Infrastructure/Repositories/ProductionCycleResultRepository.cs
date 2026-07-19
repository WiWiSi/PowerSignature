using Microsoft.EntityFrameworkCore;
using Npgsql;
using PowerSignature.Application.Interfaces;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public sealed class ProductionCycleResultRepository(AppDbContext db) : IProductionCycleResultRepository
{
    public async Task SaveProductionCycleResultAsync(
        Guid processId,
        string deviceUid,
        DateTimeOffset startedAt,
        DateTimeOffset endedAt,
        string predictedClass,
        bool isUnknown,
        double confidence,
        string rawUri,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                """
                select *
                from power_signature.save_production_cycle_result(
                    p_process_id => {0}::uuid,
                    p_device_uid => {1}::text,
                    p_started_at => {2}::timestamptz,
                    p_ended_at => {3}::timestamptz,
                    p_predicted_class => {4}::text,
                    p_is_unknown => {5}::boolean,
                    p_confidence => {6}::real,
                    p_raw_uri => {7}::text
                );
                """,
                [processId, deviceUid, startedAt, endedAt, predictedClass, isUnknown, confidence, rawUri],
                cancellationToken);
        }
        catch (PostgresException ex) when (ex.SqlState == "42883")
        {
            await db.Database.ExecuteSqlRawAsync(
                """
                select *
                from power_signature.save_production_cycle_result(
                    {0}::uuid,
                    {1}::text,
                    {2}::timestamptz,
                    {3}::timestamptz,
                    {4}::text,
                    {5}::boolean,
                    {6}::real,
                    {7}::text
                );
                """,
                [processId, deviceUid, startedAt, endedAt, predictedClass, isUnknown, confidence, rawUri],
                cancellationToken);
        }
    }
}
