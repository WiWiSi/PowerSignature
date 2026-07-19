using Npgsql;
using PowerSignature.Application.DTO;
using PowerSignature.Application.Interfaces;
using PowerSignature.Core.Abstractions;

namespace PowerSignature.Core.Endpoints.Device;

public sealed class DeviceEndpoint : IEndpointModule
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").RequireAuthorization("AdminOnly");

        group.MapPost("/add-machines",
                async (AddMachines request, IAddMachinesRepository repo, CancellationToken ct) =>
                {
                    try
                    {
                        await repo.ExecuteAddMachinesAsync(request, ct);
                        return Results.Ok(new OperationResultDto(true, "Выполнено"));
                    }
                    catch (PostgresException ex)
                    {
                        return Results.BadRequest(new ErrorResponseDto(false, ex.MessageText));
                    }
                })
            .WithTags("Machines")
            .WithSummary("Добавляет новое оборудование в реестр.")
            .WithDescription("Создает запись об оборудовании с типом, цехом и участком.")
            .Produces<OperationResultDto>(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict);

        group.MapPost("/add-bindings",
                async (AddBindings request, IAddBindingsRepository repo, CancellationToken ct) =>
                {
                    try
                    {
                        await repo.ExecuteAddMachinesAsync(request, ct);
                        return Results.Ok(new OperationResultDto(true, "Выполнено"));
                    }
                    catch (PostgresException ex)
                    {
                        return Results.BadRequest(new ErrorResponseDto(false, ex.MessageText));
                    }
                })
            .WithTags("Microcontrollers")
            .WithSummary("Привязывает микроконтроллер к оборудованию.")
            .WithDescription("Создает связь между устройством мониторинга и выбранной единицей оборудования. Идентификатор текущего пользователя извлекается серверной частью из JWT-токена. Передача userId в теле запроса не требуется.")
            .Produces<OperationResultDto>(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict);

        group.MapPost("/change-bindings",
                async (ChangeBindings request, IChangeBindingsRepository repo, CancellationToken ct) =>
                {
                    try
                    {
                        await repo.ChangeBindingAsync(request, ct);
                        return Results.Ok(new OperationResultDto(true, "Выполнено"));
                    }
                    catch (PostgresException ex)
                    {
                        return Results.BadRequest(new ErrorResponseDto(false, ex.MessageText));
                    }
                })
            .WithTags("Microcontrollers")
            .WithSummary("Изменяет привязку устройства мониторинга к оборудованию.")
            .WithDescription("Переназначает микроконтроллер или оборудование в существующей связи. Идентификатор текущего пользователя извлекается серверной частью из JWT-токена. Передача userId в теле запроса не требуется.")
            .Produces<OperationResultDto>(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPatch("/bindings/{bindingId:guid}/end-at",
                async (Guid bindingId, IUnbindMachineDeviceBindingRepository repo, CancellationToken ct) =>
                {
                    try
                    {
                        await repo.UnbindAsync(new UnbindMachineDeviceBindingRequest(bindingId), ct);
                        return Results.Ok(new OperationResultDto(true, "Выполнено"));
                    }
                    catch (InvalidOperationException ex)
                    {
                        return Results.BadRequest(new ErrorResponseDto(false, ex.Message));
                    }
                    catch (KeyNotFoundException ex)
                    {
                        return Results.NotFound(new ErrorResponseDto(false, ex.Message));
                    }
                })
            .WithTags("Microcontrollers")
            .WithSummary("Отвязывает микроконтроллер от оборудования.")
            .WithDescription("Устанавливает текущую дату в поле EndAt у выбранной привязки MachineDeviceBinding.")
            .Produces<OperationResultDto>(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponseDto>(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        group.MapPut("/machines/{machineId:guid}",
                async (Guid machineId, UpdateMachineRequest request, IMachineRepository repo, CancellationToken ct) =>
                {
                    try
                    {
                        await repo.UpdateAsync(
                            machineId,
                            request.WorkshopName,
                            request.SectionName,
                            request.InventoryNumber,
                            request.Name,
                            request.Type,
                            ct);

                        return Results.Ok(new OperationResultDto(true, "Выполнено"));
                    }
                    catch (InvalidOperationException ex)
                    {
                        return Results.BadRequest(new ErrorResponseDto(false, ex.Message));
                    }
                    catch (PostgresException ex)
                    {
                        return Results.BadRequest(new ErrorResponseDto(false, ex.MessageText));
                    }
                    catch (KeyNotFoundException ex)
                    {
                        return Results.NotFound(new ErrorResponseDto(false, ex.Message));
                    }
                })
            .WithTags("Machines")
            .WithSummary("Изменяет привязку и основные данные оборудования.")
            .WithDescription("Обновляет участок привязки, инвентарный номер, имя и тип оборудования. Идентификатор оборудования передается в маршруте.")
            .Produces<OperationResultDto>(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponseDto>(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);
    }
}
