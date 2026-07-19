using System.Text;
using System.Text.Json;
using Npgsql;
using PowerSignature.Application.DTO;
using PowerSignature.Application.Interfaces;
using PowerSignature.Core.Abstractions;
using PowerSignature.Domain.Entities;

namespace PowerSignature.Core.Endpoints.Registers;

public sealed class RegisterEndpoints : IEndpointModule
{
    private static readonly JsonSerializerOptions EnterpriseAnalyticsJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").RequireAuthorization();

        group.MapGet("/equipment-register", async (IEquipmentRegisterRepository repo, CancellationToken ct) =>
            {
                var items = await repo.GetAllAsync(ct);
                return Results.Ok(items);
            })
            .WithTags("Machines")
            .WithSummary("Возвращает реестр оборудования.")
            .WithDescription("Отдает список оборудования с привязкой к цехам, участкам и базовыми характеристиками.")
            .Produces<IReadOnlyList<EquipmentRegister>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapGet("/waiting-controller", async (IWaitingControllerRepository repo, CancellationToken ct) =>
            {
                var items = await repo.GetAllAsync(ct);
                return Results.Ok(items);
            })
            .WithTags("Microcontrollers")
            .WithSummary("Возвращает микроконтроллеры, ожидающие привязки.")
            .WithDescription("Список устройств мониторинга, прошедших регистрацию, но еще не закрепленных за оборудованием.")
            .Produces<IReadOnlyList<WaitingСontroller>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapGet("/monitoring-register", async (IMonitoringRegistersRepository repo, CancellationToken ct) =>
            {
                var items = await repo.GetAllAsync(ct);
                var response = items.Select(x => new MonitoringRegisterResponseDto
                {
                    Id = x.Id,
                    MachineName = x.MachineName,
                    WorkshopName = x.WorkshopName,
                    NameSection = x.NameSection,
                    StatusName = x.StatusName,
                    TypeName = x.TypeName,
                    EndAt = x.EndAt,
                    MicroName = x.MicroName,
                    MicroIp = x.MicroIp,
                    Uid = ToUidString(x.Uid)
                });

                return Results.Ok(response);
            })
            .WithTags("Monitoring")
            .WithSummary("Возвращает список оборудования с текущими статусами.")
            .WithDescription("Сводный реестр мониторинга: оборудование, его состояние и сведения о подключенном микроконтроллере. Данные фильтруются с учетом роли пользователя и его привязок к производственным участкам. Идентификатор пользователя определяется на основании JWT-токена.")
            .Produces<IEnumerable<MonitoringRegisterResponseDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapGet("/list-workshop-section", async (IListWorkshopSectionRepository repo, CancellationToken ct) =>
            {
                var items = await repo.GetAllAsync(ct);
                return Results.Ok(items);
            })
            .WithTags("Users")
            .WithSummary("Возвращает список цехов и участков.")
            .WithDescription("Используется при управлении пользователями и привязками к производственным зонам.")
            .Produces<IReadOnlyList<ListWorkshopSection>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapGet("/roles", async (IRoleRepository repo, CancellationToken ct) =>
            {
                var items = await repo.GetAllAsync(ct);
                return Results.Ok(items);
            })
            .WithTags("Users")
            .WithSummary("Возвращает доступные роли пользователей.")
            .WithDescription("Справочник ролей для настройки прав доступа.")
            .Produces<IReadOnlyList<Role>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapGet("/workshop", async (IWorkshopRepository repo, CancellationToken ct) =>
            {
                var items = await repo.GetAllAsync(ct);
                return Results.Ok(items);
            })
            .WithTags("Users")
            .WithSummary("Возвращает список цехов.")
            .WithDescription("Справочник цехов предприятия для выбора в интерфейсе и фильтрах.")
            .Produces<IReadOnlyList<Workshop>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapGet("/machine-type", async (IMachineTypeRepository repo, CancellationToken ct) =>
            {
                var items = await repo.GetAllAsync(ct);
                return Results.Ok(items);
            })
            .WithTags("Machines")
            .WithSummary("Возвращает список типов оборудования.")
            .WithDescription("Справочник типов оборудования, используемый при регистрации и аналитике.")
            .Produces<IReadOnlyList<MachineType>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapGet("/waiting-machine", async (IWaitingMachineRepository repo, CancellationToken ct) =>
            {
                var items = await repo.GetAllAsync(ct);
                return Results.Ok(items);
            })
            .WithTags("Machines")
            .WithSummary("Возвращает оборудование, ожидающее подключения устройств.")
            .WithDescription("Список станков и машин, для которых еще не назначен микроконтроллер мониторинга.")
            .Produces<IReadOnlyList<WaitingMachine>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapPost("/add-machine-types", async (AddMachineTypesDto request, IMachineTypeRepository repo, CancellationToken ct) =>
            {
                try
                {
                    await repo.ExecuteAddMachineTypesAsync(request, ct);
                    return Results.Ok(new OperationResultDto(true, "Выполнено"));
                }
                catch (PostgresException ex)
                {
                    return Results.BadRequest(new ErrorResponseDto(false, ex.MessageText));
                }
            })
            .WithTags("Machines")
            .WithSummary("Добавляет новый тип оборудования.")
            .WithDescription("Создает запись в справочнике типов оборудования.")
            .Produces<OperationResultDto>(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status409Conflict);

        group.MapGet("/pattern-registers", async (IPatternRegistersRepository repo, CancellationToken ct) =>
            {
                var items = await repo.GetAllAsync(ct);
                return Results.Ok(items);
            })
            .WithTags("Patterns")
            .WithSummary("Возвращает реестр эталонных паттернов.")
            .WithDescription("Список сохраненных эталонных токовых сигнатур и связанных с ними производственных сущностей.")
            .Produces<IReadOnlyList<PatternRegister>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapGet("/attention-equipment", async (IAttentionEquipmentRepository repo, CancellationToken ct) =>
            {
                var items = await repo.GetAttentionEquipmentAsync(ct);
                return Results.Ok(items);
            })
            .WithTags("Monitoring")
            .WithSummary("Возвращает оборудование, требующее внимания.")
            .WithDescription("Список оборудования с признаками отклонений или состояний, требующих проверки. Данные фильтруются с учетом роли пользователя и его привязок к производственным участкам. Идентификатор пользователя определяется на основании JWT-токена.")
            .Produces<IReadOnlyList<AttentionEquipment>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapGet("/info-dashboards", async (IInfoDashboardRepository repo, CancellationToken ct) =>
            {
                var items = await repo.GetInfoDashboardAsync(ct);
                return Results.Ok(items);
            })
            .WithTags("Dashboard")
            .WithSummary("Возвращает сводные данные для главной панели.")
            .WithDescription("Используется для отображения ключевых KPI и счетчиков на дашборде системы. Данные фильтруются с учетом роли пользователя и его привязок к производственным участкам. Идентификатор пользователя определяется на основании JWT-токена.")
            .Produces<IReadOnlyList<InfoDashboard>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapGet("/problem-equipment", async (IProblemEquipmentRepository repo, CancellationToken ct) =>
            {
                var items = await repo.GetAllProblemAsync(ct);
                return Results.Ok(items);
            })
            .WithTags("Monitoring")
            .WithSummary("Возвращает проблемное оборудование.")
            .WithDescription("Список единиц оборудования с зарегистрированными проблемами, простоями или отклонениями. Данные фильтруются с учетом роли пользователя и его привязок к производственным участкам. Идентификатор пользователя определяется на основании JWT-токена.")
            .Produces<IReadOnlyList<ProblemEquipment>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapPost("/event-log", async (GetEventLogRequestDto request, IEventLogRepository repo, CancellationToken ct) =>
            {
                if (request.DateFrom > request.DateTo)
                {
                    return Results.BadRequest(new ErrorResponseDto(false, "DateFrom must be less than or equal to DateTo."));
                }

                var items = await repo.GetEventLogAsync(request.DateFrom, request.DateTo, ct);
                return Results.Ok(items);
            })
            .WithTags("EventLog")
            .WithSummary("Возвращает журнал событий за выбранный период.")
            .WithDescription("Выбирает события системы в заданном диапазоне времени. Данные фильтруются с учетом роли пользователя и его привязок к производственным участкам. Идентификатор пользователя определяется на основании JWT-токена.")
            .Produces<IReadOnlyList<EventLog>>(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapPost("/enterprise-analytics", async (
                GetEnterpriseAnalyticsRequestDto request,
                IEnterpriseAnalyticsRepository repo,
                CancellationToken ct) =>
            {
                if (request.DateFrom > request.DateTo)
                {
                    return Results.BadRequest(new ErrorResponseDto(false, "DateFrom must be less than or equal to DateTo."));
                }

                try
                {
                    var payload = await repo.GetEnterpriseAnalyticsAsync(
                        request.DateFrom,
                        request.DateTo,
                        request.WorkshopId,
                        request.MachineTypeId,
                        ct);

                    var response = JsonSerializer.Deserialize<EnterpriseAnalyticsResponseDto>(
                        payload,
                        EnterpriseAnalyticsJsonOptions);

                    if (response is null)
                    {
                        return Results.StatusCode(StatusCodes.Status500InternalServerError);
                    }

                    return Results.Ok(response);
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.StatusCode(StatusCodes.Status403Forbidden);
                }
                catch (JsonException)
                {
                    return Results.StatusCode(StatusCodes.Status500InternalServerError);
                }
            })
            .WithTags("Analytics")
            .WithSummary("Возвращает аналитические показатели по предприятию или выбранному цеху.")
            .WithDescription("Формирует агрегированные показатели по загрузке, простоям и структуре работы оборудования за период. Данные фильтруются с учетом роли пользователя и его привязок к производственным участкам. Идентификатор пользователя определяется на основании JWT-токена.")
            .Produces<EnterpriseAnalyticsResponseDto>(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces<ErrorResponseDto>(StatusCodes.Status500InternalServerError);
    }

    private static string? ToUidString(byte[]? uid)
    {
        if (uid is null || uid.Length == 0)
        {
            return null;
        }

        if (uid.All(static b =>
                (b >= (byte)'0' && b <= (byte)'9') ||
                (b >= (byte)'A' && b <= (byte)'F') ||
                (b >= (byte)'a' && b <= (byte)'f')))
        {
            return Encoding.ASCII.GetString(uid).ToUpperInvariant();
        }

        return Convert.ToHexString(uid);
    }
}
