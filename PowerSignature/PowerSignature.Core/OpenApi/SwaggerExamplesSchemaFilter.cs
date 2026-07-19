using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using PowerSignature.Application.DTO;
using PowerSignature.Application.DTO.Pattern;
using PowerSignature.Application.DTO.Reports;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace PowerSignature.Core.OpenApi;

public sealed class SwaggerExamplesSchemaFilter : ISchemaFilter
{
    public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
    {
        if (schema is OpenApiSchema openApiSchema)
        {
            openApiSchema.Example = CreateExample(context.Type);
        }
    }

    private static JsonNode? CreateExample(Type type)
    {
        if (type == typeof(LoginRequest))
        {
            return new JsonObject
            {
                ["login"] = "admin",
                ["password"] = "password"
            };
        }

        if (type == typeof(CreateUserWithBindingsRequest))
        {
            return new JsonObject
            {
                ["login"] = "operator1",
                ["password"] = "Qwerty123!",
                ["firstName"] = "Иван",
                ["lastName"] = "Петров",
                ["surname"] = "Сергеевич",
                ["roleCode"] = "operator",
                ["bindings"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["workshopName"] = "Цех 15",
                        ["sectionNames"] = new JsonArray("Участок токарных станков")
                    }
                }
            };
        }

        if (type == typeof(UpdateUserWithBindingsRequest))
        {
            return new JsonObject
            {
                ["firstName"] = "Иван",
                ["lastName"] = "Петров",
                ["surname"] = "Сергеевич",
                ["roleCode"] = "operator",
                ["bindings"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["workshopName"] = "Цех 15",
                        ["sectionNames"] = new JsonArray("Участок токарных станков")
                    }
                }
            };
        }

        if (type == typeof(AddMachines))
        {
            return new JsonObject
            {
                ["pName"] = "Токарный станок 1",
                ["pInventoryName"] = "TOK-001",
                ["pTypeName"] = "Токарный станок",
                ["pWorkshopName"] = "Цех 15",
                ["pSectionName"] = "Участок токарных станков"
            };
        }

        if (type == typeof(UpdateMachineRequest))
        {
            return new JsonObject
            {
                ["workshopName"] = "Цех 15",
                ["sectionName"] = "Участок токарных станков",
                ["inventoryNumber"] = "TOK-001",
                ["name"] = "Токарный станок 1",
                ["type"] = 1
            };
        }

        if (type == typeof(AddBindings))
        {
            return new JsonObject
            {
                ["pMachineId"] = "11111111-1111-1111-1111-111111111111",
                ["pMicrocontrollerId"] = "22222222-2222-2222-2222-222222222222"
            };
        }

        if (type == typeof(UpdateUsersActiveRequest))
        {
            return new JsonObject
            {
                ["isActive"] = true
            };
        }

        if (type == typeof(AddMachineTypesDto))
        {
            return new JsonObject
            {
                ["typeName"] = "Токарный станок"
            };
        }

        if (type == typeof(ChangeBindings))
        {
            return new JsonObject
            {
                ["pId"] = "33333333-3333-3333-3333-333333333333",
                ["pMachineId"] = "11111111-1111-1111-1111-111111111111",
                ["pMicrocontrollerId"] = "22222222-2222-2222-2222-222222222222"
            };
        }

        if (type == typeof(GetPatternChartRequestDto))
        {
            return new JsonObject
            {
                ["rawUri"] = "patterns/val-001/val-001_v3.json"
            };
        }

        if (type == typeof(ComparePatternCycleChartRequestDto))
        {
            return new JsonObject
            {
                ["production_cycle_id"] = "44444444-4444-4444-4444-444444444444"
            };
        }

        if (type == typeof(GetEventLogRequestDto))
        {
            return new JsonObject
            {
                ["dateFrom"] = "2026-05-01T00:00:00Z",
                ["dateTo"] = "2026-05-18T23:59:59Z"
            };
        }

        if (type == typeof(GetEnterpriseAnalyticsRequestDto))
        {
            return new JsonObject
            {
                ["dateFrom"] = "2026-05-01T00:00:00Z",
                ["dateTo"] = "2026-05-18T23:59:59Z",
                ["workshopId"] = null,
                ["machineTypeId"] = null
            };
        }

        if (type == typeof(EnterpriseAnalyticsResponseDto))
        {
            return new JsonObject
            {
                ["mode"] = "enterprise",
                ["groupType"] = "workshop",
                ["summary"] = new JsonObject
                {
                    ["avgCycleSec"] = 211,
                    ["avgCycleText"] = "3 мин 31 сек",
                    ["totalIdleSec"] = 1742695,
                    ["totalIdleText"] = "484 ч 4 мин",
                    ["avgConfidencePercent"] = 83.9,
                    ["unknownCyclesPercent"] = 14.3,
                    ["avgUtilizationPercent"] = 1.4,
                    ["productionCyclesCount"] = 7
                },
                ["loadChart"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["id"] = "d26708bc-bf3f-4406-8a0a-cd5cb4efec27",
                        ["name"] = "Цех 15",
                        ["utilizationPercent"] = 1.4
                    }
                },
                ["loadDynamics"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["date"] = "2026-04-22",
                        ["idlePercent"] = 71.0,
                        ["loadPercent"] = 12.5,
                        ["needCheckPercent"] = 0.9,
                        ["noConnectionPercent"] = 15.6
                    }
                },
                ["summaryTable"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["id"] = "d26708bc-bf3f-4406-8a0a-cd5cb4efec27",
                        ["name"] = "Цех 15",
                        ["idleSec"] = 1742695,
                        ["workSec"] = 33000,
                        ["reviewSec"] = 2400,
                        ["offlineSec"] = 559648,
                        ["cyclesCount"] = 7,
                        ["idleTimeText"] = "484 ч 4 мин",
                        ["workTimeText"] = "9 ч 10 мин",
                        ["machinesCount"] = 9,
                        ["unknownCycles"] = 1,
                        ["unknownPercent"] = 14.3,
                        ["offlineTimeText"] = "155 ч 27 мин",
                        ["confidencePercent"] = 83.9,
                        ["utilizationPercent"] = 1.4
                    }
                },
                ["timeStructure"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["name"] = "В работе",
                        ["percent"] = 1.4,
                        ["durationSec"] = 33000
                    }
                },
                ["unknownCycles"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["machine"] = "Токарный станок 2",
                        ["section"] = "Участок токарных станков",
                        ["startAt"] = "2026-04-22T10:32:32.288189+05:00",
                        ["fileName"] = "tok002_unknown_001.json",
                        ["timeText"] = "22.04.2026 10:32",
                        ["workshop"] = "Цех 15",
                        ["machineId"] = "fe25f9a1-214f-4ca9-8d15-580280056354",
                        ["cycleRawUri"] = "s3://patterns/detail_28/detail_28_v3.json",
                        ["durationSec"] = 150,
                        ["durationText"] = "2 мин 30 сек",
                        ["confidencePercent"] = 41.0,
                        ["productionCycleId"] = "c73965cc-af51-4b71-829e-442eba398cd6"
                    }
                }
            };
        }

        if (type == typeof(ExportReportRequestDto))
        {
            return new JsonObject
            {
                ["reportType"] = "enterpriseAnalytics",
                ["format"] = "pdf",
                ["dateFrom"] = "2026-05-01T00:00:00Z",
                ["dateTo"] = "2026-05-18T23:59:59Z",
                ["workshopId"] = null,
                ["machineTypeId"] = null
            };
        }

        if (type == typeof(AddPatternRequest))
        {
            return new JsonObject
            {
                ["partName"] = "Вал приводной",
                ["partCode"] = "VAL-001",
                ["partDescription"] = "Эталонный паттерн для обработки приводного вала.",
                ["machineId"] = "11111111-1111-1111-1111-111111111111",
                ["productionCycleId"] = "44444444-4444-4444-4444-444444444444",
                ["deactivatePrevious"] = true
            };
        }

        if (type == typeof(AddUnknownCyclePatternRequest))
        {
            return new JsonObject
            {
                ["productionCycleId"] = "44444444-4444-4444-4444-444444444444",
                ["partId"] = "55555555-5555-5555-5555-555555555555"
            };
        }

        if (type == typeof(ErrorResponseDto))
        {
            return SwaggerExampleFactory.Error("Описание ошибки.");
        }

        return null;
    }
}
