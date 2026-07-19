using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.DTO.Status;
using PowerSignature.Application.Interfaces;
using PowerSignature.Infrastructure.Postgresql;
using PowerSignature.Infrastructure.Postgresql.QueryModels;

namespace PowerSignature.Infrastructure.Repositories;

public sealed class MachineStatusSyncRepository(AppDbContext db) : IMachineStatusSyncRepository
{
    private const string WorkStatusName = "В работе";
    private const string IdleStatusName = "Простой";
    private const string OfflineStatusName = "Нет связи";
    private const string ReviewStatusName = "Нужна проверка";

    public async Task<IReadOnlyList<ActiveMachineBindingStatusDto>> GetActiveBindingsAsync(
        CancellationToken cancellationToken = default)
    {
        var rows = await db.ActiveMachineBindingStatuses
            .FromSqlRaw(
                """
                select
                    mdb.machine_id,
                    mdb.id as binding_id,
                    mdb.microcontroller_id,
                    mc.username,
                    mc.topic,
                    status.current_status_name
                from power_signature.machine_device_bindings mdb
                join power_signature.microcontrollers mc
                    on mc.id = mdb.microcontroller_id
                left join lateral (
                    select mst.name as current_status_name
                    from power_signature.machine_status_intervals msi
                    join power_signature.machine_status_types mst
                        on mst.id = msi.status_type_id
                    where msi.machine_id = mdb.machine_id
                      and msi.end_at is null
                    order by msi.start_at desc, msi.id desc
                    limit 1
                ) status on true
                where mdb.end_at is null
                """)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new ActiveMachineBindingStatusDto
            {
                MachineId = row.MachineId,
                BindingId = row.BindingId,
                MicrocontrollerId = row.MicrocontrollerId,
                Username = row.Username,
                Topic = row.Topic,
                CurrentStatusName = row.CurrentStatusName
            })
            .ToList();
    }

    public async Task SetCurrentStatusAsync(
        Guid machineId,
        string statusName,
        CancellationToken cancellationToken = default)
    {
        await SetCurrentStatusAsync(machineId, statusName, DateTimeOffset.UtcNow, cancellationToken);
    }

    public async Task SetCurrentStatusAsync(
        Guid machineId,
        string statusName,
        DateTimeOffset effectiveAt,
        CancellationToken cancellationToken = default)
    {
        var statusTypeId = ResolveStatusTypeId(statusName);

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
              update power_signature.machine_status_intervals
              set end_at = {effectiveAt}
              where machine_id = {machineId}
                and end_at is null
                and exists (
                    select 1
                    from power_signature.machine_status_types mst
                    where mst.id = machine_status_intervals.status_type_id
                      and mst.name <> {statusName}
                );

              insert into power_signature.machine_status_intervals (
                  machine_id,
                  status_type_id,
                  start_at,
                  end_at,
                  confidence
              )
              select
                  {machineId},
                  {statusTypeId},
                  {effectiveAt},
                  null,
                  {1.0f}
              where not exists (
                  select 1
                  from power_signature.machine_status_intervals msi
                  join power_signature.machine_status_types mst
                      on mst.id = msi.status_type_id
                  where msi.machine_id = {machineId}
                    and msi.end_at is null
                    and mst.name = {statusName}
              );
              """,
            cancellationToken);
    }

    public async Task SetCurrentStatusByDeviceAsync(
        string deviceId,
        string statusName,
        DateTimeOffset effectiveAt,
        CancellationToken cancellationToken = default)
    {
        var statusTypeId = ResolveStatusTypeId(statusName);
        var deviceTopic = $"stm/{deviceId}/data";

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
              update power_signature.machine_status_intervals
              set end_at = {effectiveAt}
              where machine_id = (
                    select mdb.machine_id
                    from power_signature.machine_device_bindings mdb
                    join power_signature.microcontrollers mc
                        on mc.id = mdb.microcontroller_id
                    where mdb.end_at is null
                      and (
                          regexp_replace(trim(mc.username), '^device_', '') = {deviceId}
                          or mc.topic = {deviceTopic}
                      )
                    order by mdb.start_at desc
                    limit 1
                )
                and end_at is null
                and exists (
                    select 1
                    from power_signature.machine_status_types mst
                    where mst.id = machine_status_intervals.status_type_id
                      and mst.name <> {statusName}
                );

              insert into power_signature.machine_status_intervals (
                  machine_id,
                  status_type_id,
                  start_at,
                  end_at,
                  confidence
              )
              select
                  target_machine.machine_id,
                  {statusTypeId},
                  {effectiveAt},
                  null,
                  {1.0f}
              from (
                  select mdb.machine_id
                  from power_signature.machine_device_bindings mdb
                  join power_signature.microcontrollers mc
                      on mc.id = mdb.microcontroller_id
                  where mdb.end_at is null
                    and (
                        regexp_replace(trim(mc.username), '^device_', '') = {deviceId}
                        or mc.topic = {deviceTopic}
                    )
                  order by mdb.start_at desc
                  limit 1
              ) as target_machine
              where target_machine.machine_id is not null
                and not exists (
                    select 1
                    from power_signature.machine_status_intervals msi
                    join power_signature.machine_status_types mst
                        on mst.id = msi.status_type_id
                    where msi.machine_id = target_machine.machine_id
                      and msi.end_at is null
                      and mst.name = {statusName}
                );
              """,
            cancellationToken);
    }

    private static short ResolveStatusTypeId(string statusName)
    {
        return statusName switch
        {
            WorkStatusName => 1,
            IdleStatusName => 2,
            OfflineStatusName => 3,
            ReviewStatusName => 4,
            _ => throw new ArgumentOutOfRangeException(nameof(statusName), statusName, "Unknown machine status.")
        };
    }
}
