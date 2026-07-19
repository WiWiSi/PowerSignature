using PowerSignature.Application.DTO;
using PowerSignature.Application.DTO.Reports;
using PowerSignature.Application.Interfaces;
using PowerSignature.Application.Models.Reports;
using PowerSignature.Core.Abstractions;

namespace PowerSignature.Core.Endpoints.Reports;

public sealed class ReportEndpoints : IEndpointModule
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reports").RequireAuthorization().WithTags("Reports");

        group.MapPost("/export", async (
                ExportReportRequestDto request,
                IReportExportService reportExportService,
                CancellationToken ct) =>
            {
                if (request.DateFrom == default)
                {
                    return Results.BadRequest(new ErrorResponseDto(false, "Дата начала периода обязательна."));
                }

                if (request.DateTo == default)
                {
                    return Results.BadRequest(new ErrorResponseDto(false, "Дата окончания периода обязательна."));
                }

                if (request.DateTo <= request.DateFrom)
                {
                    return Results.BadRequest(new ErrorResponseDto(false, "Дата окончания периода должна быть больше даты начала."));
                }

                if (!ReportExportParsing.TryParseFormat(request.Format, out var format))
                {
                    return Results.BadRequest(new ErrorResponseDto(false, "Неподдерживаемый формат. Допустимые значения: pdf, docx, xlsx, zip."));
                }

                if (!ReportExportParsing.TryParseReportType(request.ReportType, out var reportType))
                {
                    return Results.BadRequest(new ErrorResponseDto(false, "Неподдерживаемый тип отчета. Допустимые значения: enterpriseAnalytics, eventLog, signatureAnalysis."));
                }

                try
                {
                    var file = await reportExportService.ExportAsync(new ReportExportRequest
                    {
                        ReportType = reportType,
                        Format = format,
                        DateFrom = request.DateFrom,
                        DateTo = request.DateTo,
                        WorkshopId = request.WorkshopId,
                        MachineTypeId = request.MachineTypeId
                    }, ct);

                    return Results.File(file.Content, file.ContentType, file.FileName);
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.StatusCode(StatusCodes.Status403Forbidden);
                }
                catch (NotImplementedException)
                {
                    return Results.StatusCode(StatusCodes.Status501NotImplemented);
                }
                catch (ArgumentException ex)
                {
                    return Results.BadRequest(new ErrorResponseDto(false, ex.Message));
                }
                catch (Exception ex)
                {
                    return Results.Problem(
                        detail: ex.Message,
                        statusCode: StatusCodes.Status500InternalServerError,
                        title: "Не удалось сформировать отчет.");
                }
            })
            .WithSummary("Экспортирует аналитический отчет.")
            .WithDescription("Формирует аналитический отчет за выбранный период и возвращает файл в одном из поддерживаемых форматов. Данные фильтруются с учетом роли пользователя и его привязок к производственным участкам. Идентификатор пользователя определяется на основании JWT-токена.")
            .Produces(StatusCodes.Status200OK)
            .Produces<ErrorResponseDto>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
