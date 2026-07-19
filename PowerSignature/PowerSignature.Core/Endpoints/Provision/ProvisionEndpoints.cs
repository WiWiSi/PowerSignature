using PowerSignature.Application.DTO;
using PowerSignature.Application.Services;
using PowerSignature.Core.Abstractions;

namespace PowerSignature.Core.Endpoints.Provision;

public sealed class ProvisionEndpoints : IEndpointModule
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").WithTags("Provision");

        group.MapGet("/provision/{uid}", async (string uid, ProvisionService service) =>
            {
                try
                {
                    var result = await service.ProvisionAsync(uid);
                    return Results.Json(result);
                }
                catch (InvalidOperationException ex)
                {
                    return Results.Conflict(new ErrorResponseDto(false, ex.Message));
                }
            })
            .AllowAnonymous()
            .WithSummary("Выполняет первичную регистрацию микроконтроллера по UID.")
            .WithDescription("Создает учетные данные устройства, настраивает доступ к брокеру сообщений и возвращает параметры подключения.")
            .Produces<ResponseDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status500InternalServerError);
    }
}
