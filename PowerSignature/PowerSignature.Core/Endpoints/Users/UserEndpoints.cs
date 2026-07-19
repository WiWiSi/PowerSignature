using Npgsql;
using PowerSignature.Application.DTO;
using PowerSignature.Application.Interfaces;
using PowerSignature.Application.Services;
using PowerSignature.Core.Abstractions;
using PowerSignature.Domain.Entities;

namespace PowerSignature.Core.Endpoints.Users;

public sealed class UserEndpoints : IEndpointModule
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").RequireAuthorization("AdminOnly");

        group.MapPost("/users",
                async (CreateUserWithBindingsRequest request, UserManagementService service, CancellationToken ct) =>
                {
                    try
                    {
                        var userId = await service.CreateUserWithBindingsAsync(request, ct);
                        return Results.Ok(new CreateUserResponseDto(true, userId, "Выполнено"));
                    }
                    catch (PostgresException ex)
                    {
                        return Results.BadRequest(new ErrorResponseDto(false, ex.MessageText));
                    }
                })
            .WithTags("Users")
            .WithSummary("Создает пользователя с ролью и закреплениями по участкам.")
            .WithDescription("Используется администраторами для создания учетной записи пользователя и сохранения его производственных привязок.")
            .Produces<CreateUserResponseDto>(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        group.MapPut("/users/{userId:guid}",
                async (Guid userId, UpdateUserWithBindingsRequest request, UserManagementService service, CancellationToken ct) =>
                {
                    try
                    {
                        await service.UpdateUserWithBindingsAsync(userId, request, ct);
                        return Results.Ok(new OperationResultDto(true, "Выполнено"));
                    }
                    catch (PostgresException ex)
                    {
                        return Results.BadRequest(new ErrorResponseDto(false, ex.MessageText));
                    }
                })
            .WithTags("Users")
            .WithSummary("Обновляет данные пользователя и его закрепления.")
            .WithDescription("Изменяет ФИО, роль и набор участков, закрепленных за пользователем. Идентификатор пользователя передается в маршруте.")
            .Produces<OperationResultDto>(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        group.MapDelete("/users/{userId:guid}",
                async (Guid userId, IUserRepository repo, CancellationToken ct) =>
                {
                    try
                    {
                        await repo.DeleteUserAsync(userId, ct);
                        return Results.Ok(new OperationResultDto(true, "Выполнено"));
                    }
                    catch (PostgresException ex)
                    {
                        return Results.BadRequest(new ErrorResponseDto(false, ex.MessageText));
                    }
                })
            .WithTags("Users")
            .WithSummary("Удаляет пользователя.")
            .WithDescription("Удаляет учетную запись пользователя из системы. Идентификатор пользователя передается в маршруте.")
            .Produces<OperationResultDto>(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .ExcludeFromDescription();

        group.MapGet("/user-register", async (IUserRegisterRepository repo, CancellationToken ct) =>
            {
                var items = await repo.GetAllAsync(ct);
                return Results.Ok(items);
            })
            .WithTags("Users")
            .WithSummary("Возвращает реестр пользователей.")
            .WithDescription("Отдает список пользователей с ролями и привязками, доступный администраторам.")
            .Produces<IReadOnlyList<UserRegister>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        group.MapPatch("/users/{userId:guid}/active",
                async (Guid userId, UpdateUsersActiveRequest request, IUserRepository repo, CancellationToken ct) =>
                {
                    if (userId == Guid.Empty)
                    {
                        return Results.BadRequest(new ErrorResponseDto(false, "userId is required."));
                    }

                    var updated = await repo.SetIsActiveAsync(userId, request.IsActive, ct);
                    if (!updated)
                    {
                        return Results.NotFound(new ErrorResponseDto(false, $"User '{userId}' not found."));
                    }

                    var message = request.IsActive ? "Пользователь активирован" : "Пользователь деактивирован";
                    return Results.Ok(new OperationResultDto(true, message));
                })
            .WithTags("Users")
            .WithSummary("Активирует или блокирует учетную запись.")
            .WithDescription("Обновляет флаг isActive у выбранного пользователя. При блокировке отзывает активные сессии пользователя. Идентификатор пользователя передается в маршруте.")
            .Produces<OperationResultDto>(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponseDto>(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);
    }
}
