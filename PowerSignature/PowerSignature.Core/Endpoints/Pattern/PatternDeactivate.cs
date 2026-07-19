using PowerSignature.Application.DTO;
using PowerSignature.Application.DTO.Pattern;
using PowerSignature.Application.Interfaces;
using PowerSignature.Core.Abstractions;

namespace PowerSignature.Core.Endpoints.Pattern;

public sealed class PatternDeactivate : IEndpointModule
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api")
            .RequireAuthorization(policy => policy.RequireRole("admin", "inspector"))
            .WithTags("Patterns");

        group.MapPatch("/patterns/{patternId:guid}/active",
                async (
                    Guid patternId,
                    UpdatePatternActiveRequest request,
                    IPatternRepository repo,
                    IRabbitMqPublisher rabbitMqPublisher,
                    CancellationToken ct) =>
                {
                    if (patternId == Guid.Empty)
                    {
                        return Results.BadRequest(new ErrorResponseDto(false, "PatternId is required."));
                    }

                    var updated = await repo.SetIsActiveAsync(patternId, request.IsActive, ct);
                    if (!updated)
                    {
                        return Results.NotFound(new ErrorResponseDto(false, $"Pattern '{patternId}' not found."));
                    }

                    await rabbitMqPublisher.PublishPatternsUpdateAsync(ct);

                    var message = request.IsActive
                        ? "Все записи паттерна для детали активированы"
                        : "Все записи паттерна для детали деактивированы";
                    return Results.Ok(new OperationResultDto(true, message));
                })
            .WithSummary("Активирует или деактивирует все записи паттерна для детали.")
            .WithDescription("По patternId находит PartId, обновляет статус активности у всех записей паттерна этой детали и отправляет событие обновления паттернов.")
            .Produces<OperationResultDto>(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponseDto>(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);
    }
}
