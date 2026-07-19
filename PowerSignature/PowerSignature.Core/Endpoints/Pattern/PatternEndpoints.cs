using PowerSignature.Application.DTO;
using PowerSignature.Application.DTO.Pattern;
using PowerSignature.Application.Interfaces;
using PowerSignature.Application.Services;
using PowerSignature.Core.Abstractions;

namespace PowerSignature.Core.Endpoints.Pattern;

public sealed class PatternEndpoints : IEndpointModule
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").RequireAuthorization().WithTags("Patterns");

        group.MapPost("/pattern-chart", async (
                GetPatternChartRequestDto request,
                PatternChartService service,
                CancellationToken ct) =>
            {
                try
                {
                    var response = await service.GetChartAsync(request, ct);
                    return Results.Ok(response);
                }
                catch (ArgumentException ex)
                {
                    return Results.BadRequest(new ErrorResponseDto(false, ex.Message));
                }
                catch (FileNotFoundException ex)
                {
                    return Results.NotFound(new ErrorResponseDto(false, ex.Message));
                }
                catch (InvalidDataException ex)
                {
                    return Results.UnprocessableEntity(new ErrorResponseDto(false, ex.Message));
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.StatusCode(StatusCodes.Status403Forbidden);
                }
                catch (IOException)
                {
                    return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
                }
            })
            .WithSummary("Возвращает точки графика эталонной токовой сигнатуры.")
            .WithDescription("Читает сохраненный raw-файл сигнатуры и формирует набор точек для визуализации в интерфейсе.")
            .Produces<GetPatternChartResponseDto>(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/pattern-compare-chart", async (
                ComparePatternCycleChartRequestDto request,
                PatternCompareChartService service,
                CancellationToken ct) =>
            {
                try
                {
                    var response = await service.GetComparisonAsync(request, ct);
                    return Results.Ok(response);
                }
                catch (ArgumentException ex)
                {
                    return Results.BadRequest(new ErrorResponseDto(false, ex.Message));
                }
                catch (FileNotFoundException ex)
                {
                    return Results.NotFound(new ErrorResponseDto(false, ex.Message));
                }
                catch (InvalidDataException ex)
                {
                    return Results.UnprocessableEntity(new ErrorResponseDto(false, ex.Message));
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.StatusCode(StatusCodes.Status403Forbidden);
                }
                catch (IOException)
                {
                    return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
                }
                catch (System.Text.Json.JsonException ex)
                {
                    return Results.UnprocessableEntity(new ErrorResponseDto(false, ex.Message));
                }
            })
            .WithSummary("Сравнивает эталонную сигнатуру с выбранным производственным циклом.")
            .WithDescription("Возвращает два набора точек для совместного отображения: эталон и фактический цикл.")
            .Produces<ComparePatternCycleChartResponseDto>(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/patterns", async (
                AddPatternRequest request,
                AddPatternService service,
                CancellationToken ct) =>
            {
                try
                {
                    var response = await service.AddAsync(request, ct);
                    return Results.Ok(response);
                }
                catch (ArgumentException ex)
                {
                    return Results.BadRequest(new ErrorResponseDto(false, ex.Message));
                }
                catch (InvalidDataException ex)
                {
                    return Results.BadRequest(new ErrorResponseDto(false, ex.Message));
                }
                catch (FileNotFoundException ex)
                {
                    return Results.NotFound(new ErrorResponseDto(false, ex.Message));
                }
                catch (UnauthorizedAccessException ex)
                {
                    return Results.Json(
                        new ErrorResponseDto(false, ex.Message),
                        statusCode: StatusCodes.Status401Unauthorized);
                }
                catch (IOException)
                {
                    return Results.StatusCode(StatusCodes.Status500InternalServerError);
                }
                catch
                {
                    return Results.StatusCode(StatusCodes.Status500InternalServerError);
                }
            })
            .RequireAuthorization(policy => policy.RequireRole("admin", "inspector"))
            .WithSummary("Сохраняет новый эталонный паттерн.")
            .WithDescription("Формирует и сохраняет эталонную токовую сигнатуру на основе выбранного производственного цикла. Идентификатор текущего пользователя извлекается серверной частью из JWT-токена. Передача userId в теле запроса не требуется.")
            .Produces<AddPatternResponse>(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponseDto>(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status500InternalServerError);

        group.MapPost("/patterns/unknown-cycle", async (
                AddUnknownCyclePatternRequest request,
                AddUnknownCyclePatternService service,
                CancellationToken ct) =>
            {
                try
                {
                    var response = await service.AddAsync(request, ct);
                    return Results.Ok(response);
                }
                catch (ArgumentException ex)
                {
                    return Results.BadRequest(new ErrorResponseDto(false, ex.Message));
                }
                catch (InvalidDataException ex)
                {
                    return Results.BadRequest(new ErrorResponseDto(false, ex.Message));
                }
                catch (FileNotFoundException ex)
                {
                    return Results.NotFound(new ErrorResponseDto(false, ex.Message));
                }
                catch (UnauthorizedAccessException ex)
                {
                    return Results.Json(
                        new ErrorResponseDto(false, ex.Message),
                        statusCode: StatusCodes.Status401Unauthorized);
                }
                catch (IOException)
                {
                    return Results.StatusCode(StatusCodes.Status500InternalServerError);
                }
                catch
                {
                    return Results.StatusCode(StatusCodes.Status500InternalServerError);
                }
            })
            .RequireAuthorization(policy => policy.RequireRole("admin", "inspector"))
            .WithSummary("Добавляет неизвестный цикл как новый паттерн для существующей детали.")
            .WithDescription("Создает новую версию паттерна для существующей детали на основе выбранного производственного цикла и привязывает цикл к созданному паттерну. Идентификатор текущего пользователя извлекается серверной частью из JWT-токена. Передача userId в теле запроса не требуется.")
            .Produces<AddUnknownCyclePatternResponse>(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponseDto>(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status500InternalServerError);

        group.MapGet("/pattern-all-info", async (IProductionCyclePatternCompareRepository repo, CancellationToken ct) =>
            {
                var items = await repo.GetAllByProductionCycleAsync(ct);
                var response = items.Select(x => new PatternAllInfoResponseDto
                {
                    ProductionCycleId = x.ProductionCycleId,
                    StartAt = x.StartAt,
                    EndAt = x.EndAt,
                    DurationSec = x.DurationSec,
                    MachineDeviceId = x.MachineDeviceId,
                    MachineId = x.MachineId,
                    MachineName = x.MachineName,
                    WorkshopName = x.WorkshopName,
                    NameSection = x.NameSection,
                    PatternId = x.PatternId,
                    PatternRawUri = x.PatternRawUri,
                    CycleRawUri = x.CycleRawUri,
                    Similarity = Math.Round(x.Similarity * 100, 2),
                    PartId = x.PartId,
                    PartName = x.PartName,
                    PartCode = x.PartCode
                }).ToList();

                return Results.Ok(response);
            })
            .WithSummary("Возвращает список сравнений производственных циклов с эталонными паттернами.")
            .WithDescription("Используется для отображения информации по найденным паттернам и коэффициенту сходства. Данные фильтруются с учетом роли пользователя и его привязок к производственным участкам. Идентификатор пользователя определяется на основании JWT-токена.")
            .Produces<List<PatternAllInfoResponseDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);
    }
}
