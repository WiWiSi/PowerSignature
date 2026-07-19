using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using PowerSignature.Application.DTO;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace PowerSignature.Core.OpenApi;

public sealed class SwaggerOperationCustomizationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var relativePath = context.ApiDescription.RelativePath ?? string.Empty;

        RemoveUnusedResponses(operation);
        ApplyParameterDescriptions(operation);
        ApplyRequestBodyDescriptions(operation, relativePath);
        ApplyResponseConventions(operation, context, relativePath);
        ApplyDomainDescriptions(operation, relativePath);
    }

    private static void RemoveUnusedResponses(OpenApiOperation operation)
    {
        operation.Responses.Remove("501");
    }

    private static void ApplyParameterDescriptions(OpenApiOperation operation)
    {
        foreach (var parameter in operation.Parameters)
        {
            switch (parameter.Name)
            {
                case "userId":
                    parameter.Description = "Идентификатор пользователя.";
                    SetParameterExample(parameter, "11111111-1111-1111-1111-111111111111");
                    break;
                case "machineId":
                    parameter.Description = "Идентификатор оборудования.";
                    SetParameterExample(parameter, "11111111-1111-1111-1111-111111111111");
                    break;
                case "microcontrollerId":
                    parameter.Description = "Идентификатор микроконтроллера.";
                    SetParameterExample(parameter, "22222222-2222-2222-2222-222222222222");
                    break;
                case "patternId":
                    parameter.Description = "Идентификатор эталонного паттерна.";
                    SetParameterExample(parameter, "66666666-6666-6666-6666-666666666666");
                    break;
                case "workshopId":
                    parameter.Description = "Идентификатор цеха.";
                    SetParameterExample(parameter, "77777777-7777-7777-7777-777777777777");
                    break;
                case "sectionId":
                    parameter.Description = "Идентификатор участка.";
                    SetParameterExample(parameter, "88888888-8888-8888-8888-888888888888");
                    break;
                case "bindingId":
                    parameter.Description = "Идентификатор привязки оборудования к микроконтроллеру.";
                    SetParameterExample(parameter, "33333333-3333-3333-3333-333333333333");
                    break;
                case "uid":
                    parameter.Description = "UID микроконтроллера.";
                    SetParameterExample(parameter, "004700383434510B32393532");
                    break;
            }
        }
    }

    private static void ApplyRequestBodyDescriptions(OpenApiOperation operation, string relativePath)
    {
        if (operation.RequestBody is null)
        {
            return;
        }

        operation.RequestBody.Description = relativePath switch
        {
            "auth/login" => "Учетные данные пользователя для входа в систему.",
            "api/users" => "Данные для создания пользователя, назначения роли и закрепления за производственными участками.",
            "api/users/{userId:guid}" => "Изменяемые данные пользователя без идентификатора. Идентификатор пользователя передается в маршруте.",
            "api/add-machines" => "Данные для регистрации новой единицы оборудования в системе.",
            "api/machines/{machineId:guid}" => "Изменяемые поля оборудования. Идентификатор оборудования передается в маршруте.",
            "api/add-bindings" => "Параметры для привязки микроконтроллера к оборудованию. Идентификатор текущего пользователя извлекается серверной частью из JWT-токена. Передача userId в теле запроса не требуется.",
            "api/change-bindings" => "Параметры для изменения существующей привязки оборудования и микроконтроллера. Идентификатор текущего пользователя извлекается серверной частью из JWT-токена. Передача userId в теле запроса не требуется.",
            "api/event-log" => "Период, за который требуется получить журнал событий.",
            "api/enterprise-analytics" => "Параметры фильтрации аналитических показателей по периоду, цеху и типу оборудования.",
            "api/reports/export" => "Параметры формирования и экспорта аналитического отчета.",
            "api/pattern-chart" => "Параметры получения точек графика эталонного паттерна.",
            "api/pattern-compare-chart" => "Параметры сравнения эталонного паттерна с фактическим производственным циклом.",
            "api/patterns" => "Данные для сохранения нового эталонного паттерна. Идентификатор текущего пользователя извлекается серверной частью из JWT-токена. Передача userId в теле запроса не требуется.",
            "api/patterns/unknown-cycle" => "Данные для добавления неизвестного производственного цикла как нового паттерна. Идентификатор текущего пользователя извлекается серверной частью из JWT-токена. Передача userId в теле запроса не требуется.",
            _ => operation.RequestBody.Description
        };
    }

    private static void ApplyResponseConventions(OpenApiOperation operation, OperationFilterContext context, string relativePath)
    {
        var errorSchema = context.SchemaGenerator.GenerateSchema(typeof(ErrorResponseDto), context.SchemaRepository);

        foreach (var response in operation.Responses)
        {
            switch (response.Key)
            {
                case "400":
                    SetErrorContent(response.Value, errorSchema, "Некорректные входные данные.");
                    break;
                case "401":
                case "403":
                    response.Value.Content?.Clear();
                    break;
                case "404":
                    SetErrorContent(response.Value, errorSchema, "Запрашиваемый объект не найден.");
                    break;
                case "409":
                    SetErrorContent(response.Value, errorSchema, "Конфликт данных.");
                    break;
                case "500":
                    SetErrorContent(response.Value, errorSchema, "Внутренняя ошибка сервера.");
                    break;
            }
        }

        if (relativePath == "api/provision/{uid}" && operation.Responses.TryGetValue("409", out var conflictResponse))
        {
            SetErrorContent(conflictResponse, errorSchema, "Конфликт данных.");
        }
    }

    private static void ApplyDomainDescriptions(OpenApiOperation operation, string relativePath)
    {
        if (relativePath is
            "api/monitoring-register" or
            "api/attention-equipment" or
            "api/problem-equipment" or
            "api/info-dashboards" or
            "api/event-log" or
            "api/enterprise-analytics" or
            "api/reports/export" or
            "api/pattern-all-info")
        {
            const string jwtNote = " Данные фильтруются с учетом роли пользователя и его привязок к производственным участкам. Идентификатор пользователя определяется на основании JWT-токена.";

            if (string.IsNullOrWhiteSpace(operation.Description))
            {
                operation.Description = jwtNote.Trim();
            }
            else if (!operation.Description.Contains("JWT-токена", StringComparison.Ordinal))
            {
                operation.Description += jwtNote;
            }
        }
    }

    private static void SetParameterExample(IOpenApiParameter parameter, string example)
    {
        if (parameter is OpenApiParameter openApiParameter)
        {
            openApiParameter.Example = JsonValue.Create(example);
        }
    }

    private static void SetErrorContent(IOpenApiResponse response, IOpenApiSchema errorSchema, string message)
    {
        response.Content.Clear();
        response.Content["application/json"] = new OpenApiMediaType
        {
            Schema = errorSchema,
            Example = SwaggerExampleFactory.Error(message)
        };
    }
}
