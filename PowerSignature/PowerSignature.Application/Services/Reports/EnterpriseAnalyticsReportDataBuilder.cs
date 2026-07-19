using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using PowerSignature.Application.Interfaces;
using PowerSignature.Application.Models.Reports;

namespace PowerSignature.Application.Services.Reports;

public sealed class EnterpriseAnalyticsReportDataBuilder(
    IEnterpriseAnalyticsRepository enterpriseAnalyticsRepository,
    IWorkshopRepository workshopRepository,
    IMachineTypeRepository machineTypeRepository,
    IUserRepository userRepository,
    IHttpContextAccessor httpContextAccessor)
    : IReportDataBuilder
{
    public ReportType ReportType => ReportType.EnterpriseAnalytics;

    public async Task<ReportDocumentData> BuildAsync(ReportExportRequest request, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var user = await userRepository.GetByIdWithRoleAsync(userId, ct)
            ?? throw new UnauthorizedAccessException("Current user was not found.");

        var payload = await enterpriseAnalyticsRepository.GetEnterpriseAnalyticsAsync(
            request.DateFrom,
            request.DateTo,
            request.WorkshopId,
            request.MachineTypeId,
            ct);

        var analytics = ParseEnterpriseAnalytics(payload);
        var filters = await BuildFiltersAsync(request, ct);

        return new ReportDocumentData
        {
            ReportType = ReportType.EnterpriseAnalytics,
            Title = "Отчёт по эффективности оборудования",
            Request = request,
            GeneratedAt = DateTimeOffset.Now,
            GeneratedBy = new ReportUserInfo
            {
                Id = user.Id,
                Login = user.Login,
                DisplayName = BuildDisplayName(user.FirstName, user.LastName, user.Surname),
                RoleName = user.Role?.Name
            },
            Filters = filters,
            EnterpriseAnalytics = analytics
        };
    }

    private Guid GetCurrentUserId()
    {
        var userIdRaw = httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdRaw, out var userId))
        {
            throw new UnauthorizedAccessException("User id claim is missing in JWT token.");
        }

        return userId;
    }

    private async Task<IReadOnlyList<ReportFilterItem>> BuildFiltersAsync(ReportExportRequest request, CancellationToken ct)
    {
        var filters = new List<ReportFilterItem>
        {
            new()
            {
                Label = "Период",
                Value = $"{request.DateFrom:dd.MM.yyyy HH:mm} - {request.DateTo:dd.MM.yyyy HH:mm}"
            }
        };

        var workshops = request.WorkshopId is null
            ? null
            : await workshopRepository.GetAllAsync(ct);
        var machineTypes = request.MachineTypeId is null
            ? null
            : await machineTypeRepository.GetAllAsync(ct);

        filters.Add(new ReportFilterItem
        {
            Label = "Цех",
            Value = request.WorkshopId is null
                ? "Все цеха"
                : workshops?.FirstOrDefault(x => x.Id == request.WorkshopId)?.Name ?? request.WorkshopId.Value.ToString()
        });
        filters.Add(new ReportFilterItem
        {
            Label = "Тип оборудования",
            Value = request.MachineTypeId is null
                ? "Все типы"
                : machineTypes?.FirstOrDefault(x => x.Id == request.MachineTypeId.Value)?.TypeName ?? request.MachineTypeId.Value.ToString(CultureInfo.InvariantCulture)
        });

        return filters;
    }

    private static EnterpriseAnalyticsReportData ParseEnterpriseAnalytics(string json)
    {
        using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
        var root = document.RootElement;
        var summary = root.TryGetProperty("summary", out var summaryNode) ? summaryNode : default;

        var report = new EnterpriseAnalyticsReportData
        {
            Summary = new EnterpriseAnalyticsSummary
            {
                AvgCycleSec = GetInt32(summary, "avgCycleSec"),
                AvgCycleText = GetString(summary, "avgCycleText") ?? FormatDuration(GetInt32(summary, "avgCycleSec")),
                TotalIdleSec = GetInt32(summary, "totalIdleSec"),
                TotalIdleText = GetString(summary, "totalIdleText") ?? FormatDuration(GetInt32(summary, "totalIdleSec")),
                AvgConfidencePercent = GetDouble(summary, "avgConfidencePercent"),
                UnknownCyclesPercent = GetDouble(summary, "unknownCyclesPercent"),
                AvgUtilizationPercent = GetDouble(summary, "avgUtilizationPercent"),
                ProductionCyclesCount = GetInt32(summary, "productionCyclesCount")
            },
            GroupType = GetString(root, "groupType"),
            LoadChart = ReadArray(root, "loadChart", item => new AnalyticsLoadGroupItem
            {
                Id = GetString(item, "id") ?? string.Empty,
                Name = GetString(item, "name") ?? "Без названия",
                UtilizationPercent = GetDouble(item, "utilizationPercent")
            }),
            TimeStructure = ReadArray(root, "timeStructure", item => new AnalyticsTimeStructureItem
            {
                Name = GetString(item, "name") ?? "Без названия",
                Percent = GetDouble(item, "percent"),
                DurationSec = GetInt32(item, "durationSec"),
                DurationText = GetString(item, "durationText") ?? FormatDuration(GetInt32(item, "durationSec"))
            }),
            LoadDynamics = ReadArray(root, "loadDynamics", item => new AnalyticsLoadDynamicsItem
            {
                Date = ReadDateOnly(item, "date"),
                LoadPercent = GetDouble(item, "loadPercent"),
                IdlePercent = GetDouble(item, "idlePercent"),
                NoConnectionPercent = GetDouble(item, "noConnectionPercent"),
                NeedCheckPercent = GetDouble(item, "needCheckPercent")
            }),
            SummaryTable = ReadArray(root, "summaryTable", item => new AnalyticsSummaryTableItem
            {
                Id = GetString(item, "id") ?? string.Empty,
                Name = GetString(item, "name") ?? "Без названия",
                MachinesCount = GetInt32(item, "machinesCount"),
                CyclesCount = GetInt32(item, "cyclesCount"),
                UnknownCycles = GetInt32(item, "unknownCycles"),
                UnknownPercent = GetDouble(item, "unknownPercent"),
                ConfidencePercent = GetDouble(item, "confidencePercent"),
                UtilizationPercent = GetDouble(item, "utilizationPercent"),
                WorkSec = GetInt32(item, "workSec"),
                IdleSec = GetInt32(item, "idleSec"),
                OfflineSec = GetInt32(item, "offlineSec"),
                ReviewSec = GetInt32(item, "reviewSec"),
                WorkTimeText = GetString(item, "workTimeText") ?? FormatDuration(GetInt32(item, "workSec")),
                IdleTimeText = GetString(item, "idleTimeText") ?? FormatDuration(GetInt32(item, "idleSec")),
                OfflineTimeText = GetString(item, "offlineTimeText") ?? FormatDuration(GetInt32(item, "offlineSec"))
            }),
            UnknownCycles = ReadArray(root, "unknownCycles", item => new AnalyticsUnknownCycleItem
            {
                ProductionCycleId = GetGuid(item, "productionCycleId"),
                MachineId = TryGetGuid(item, "machineId"),
                Machine = GetString(item, "machine") ?? "Неизвестно",
                Workshop = GetString(item, "workshop") ?? "Неизвестно",
                Section = GetString(item, "section") ?? "Неизвестно",
                StartAt = TryGetDateTimeOffset(item, "startAt"),
                TimeText = GetString(item, "timeText") ?? string.Empty,
                FileName = GetString(item, "fileName") ?? string.Empty,
                CycleRawUri = GetString(item, "cycleRawUri"),
                DurationSec = GetInt32(item, "durationSec"),
                DurationText = GetString(item, "durationText") ?? FormatDuration(GetInt32(item, "durationSec")),
                ConfidencePercent = GetDouble(item, "confidencePercent")
            }),
            Conclusions = []
        };

        return new EnterpriseAnalyticsReportData
        {
            Summary = report.Summary,
            GroupType = report.GroupType,
            LoadChart = report.LoadChart,
            TimeStructure = report.TimeStructure,
            LoadDynamics = report.LoadDynamics,
            SummaryTable = report.SummaryTable,
            UnknownCycles = report.UnknownCycles,
            PeriodAssessment = BuildPeriodAssessment(report),
            ProblemZones = BuildProblemZones(report),
            Conclusions = BuildConclusions(report)
        };
    }

    private static IReadOnlyList<string> BuildProblemZones(EnterpriseAnalyticsReportData report)
    {
        var problems = new List<string>();

        var worstIdle = report.SummaryTable.OrderByDescending(x => x.IdleSec).FirstOrDefault();
        if (worstIdle is not null && worstIdle.IdleSec > 0)
        {
            problems.Add($"{worstIdle.Name} - высокий простой: {worstIdle.IdleTimeText}");
        }

        var worstOffline = report.SummaryTable.OrderByDescending(x => x.OfflineSec).FirstOrDefault();
        if (worstOffline is not null && worstOffline.OfflineSec > 0)
        {
            problems.Add($"{worstOffline.Name} - потери связи: {worstOffline.OfflineTimeText}");
        }

        if (report.UnknownCycles.Count > 0)
        {
            problems.Add($"Обнаружены неопознанные циклы: {report.UnknownCycles.Count}");
        }

        if (report.Summary.AvgUtilizationPercent < 40)
        {
            problems.Add($"Низкая средняя загрузка оборудования: {report.Summary.AvgUtilizationPercent:F1}%");
        }

        if (problems.Count == 0)
        {
            problems.Add("Критичных проблемных зон за выбранный период не выявлено.");
        }

        return problems;
    }

    private static string BuildPeriodAssessment(EnterpriseAnalyticsReportData report)
    {
        var noConnectionPercent = report.TimeStructure
            .FirstOrDefault(x => x.Name.Contains("связ", StringComparison.OrdinalIgnoreCase))
            ?.Percent ?? 0;

        if (noConnectionPercent > 20 || report.Summary.AvgUtilizationPercent < 20 || report.Summary.UnknownCyclesPercent > 20)
        {
            return "Критично";
        }

        if (report.Summary.AvgUtilizationPercent < 40 || noConnectionPercent > 10 || report.Summary.UnknownCyclesPercent > 5)
        {
            return "Требуется внимание";
        }

        return "Норма";
    }

    private static IReadOnlyList<string> BuildConclusions(EnterpriseAnalyticsReportData report)
    {
        var conclusions = new List<string>();

        var worstIdle = report.SummaryTable.OrderByDescending(x => x.IdleSec).FirstOrDefault();
        conclusions.Add(worstIdle is null || worstIdle.IdleSec == 0
            ? "Критичных зон по простою за выбранный период не обнаружено."
            : $"Максимальный простой зафиксирован в группе \"{worstIdle.Name}\": {worstIdle.IdleTimeText}.");

        conclusions.Add(report.UnknownCycles.Count == 0
            ? "Неопознанные циклы не обнаружены."
            : $"Обнаружено неопознанных циклов: {report.UnknownCycles.Count}. Требуется проверить классификацию и исходные данные.");

        var noConnection = report.TimeStructure.FirstOrDefault(x => x.Name.Contains("связ", StringComparison.OrdinalIgnoreCase));
        conclusions.Add(noConnection is null || noConnection.Percent <= 0
            ? "Проблемы со связью за период не выявлены."
            : $"Есть потери связи: {noConnection.Percent:F1}% времени ({noConnection.DurationText}).");

        conclusions.Add(report.Summary.AvgUtilizationPercent switch
        {
            >= 70 => "Общая загрузка оборудования высокая и стабильная.",
            >= 40 => "Общая загрузка оборудования находится на среднем уровне.",
            > 0 => "Общая загрузка оборудования низкая, рекомендуется проверить причины простоя.",
            _ => "Полезная загрузка оборудования за выбранный период не зафиксирована."
        });

        return conclusions;
    }

    private static string BuildDisplayName(string firstName, string lastName, string? surname)
    {
        var parts = new[] { lastName, firstName, surname }
            .Where(x => !string.IsNullOrWhiteSpace(x));
        var displayName = string.Join(' ', parts);

        return string.IsNullOrWhiteSpace(displayName) ? "Неизвестный пользователь" : displayName;
    }

    private static IReadOnlyList<T> ReadArray<T>(JsonElement root, string propertyName, Func<JsonElement, T> map)
    {
        if (!root.TryGetProperty(propertyName, out var arrayNode) || arrayNode.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var items = new List<T>();
        foreach (var item in arrayNode.EnumerateArray())
        {
            items.Add(map(item));
        }

        return items;
    }

    private static int GetInt32(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var value))
        {
            return 0;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetInt32(out var parsed) => parsed,
            JsonValueKind.Number => (int)value.GetDouble(),
            JsonValueKind.String when int.TryParse(value.GetString(), out var parsed) => parsed,
            _ => 0
        };
    }

    private static double GetDouble(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var value))
        {
            return 0;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number => value.GetDouble(),
            JsonValueKind.String when double.TryParse(value.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) => parsed,
            _ => 0
        };
    }

    private static string? GetString(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var value))
        {
            return null;
        }

        return value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
    }

    private static Guid GetGuid(JsonElement root, string propertyName)
    {
        var raw = GetString(root, propertyName);
        return Guid.TryParse(raw, out var parsed) ? parsed : Guid.Empty;
    }

    private static Guid? TryGetGuid(JsonElement root, string propertyName)
    {
        var raw = GetString(root, propertyName);
        return Guid.TryParse(raw, out var parsed) ? parsed : null;
    }

    private static DateTimeOffset? TryGetDateTimeOffset(JsonElement root, string propertyName)
    {
        var raw = GetString(root, propertyName);
        return DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
            ? parsed
            : null;
    }

    private static DateOnly ReadDateOnly(JsonElement root, string propertyName)
    {
        var raw = GetString(root, propertyName);
        return DateOnly.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : default;
    }

    private static string FormatDuration(int durationSec)
    {
        if (durationSec <= 0)
        {
            return "0 мин";
        }

        var timeSpan = TimeSpan.FromSeconds(durationSec);
        if (timeSpan.TotalHours >= 1)
        {
            return $"{(int)timeSpan.TotalHours} ч {timeSpan.Minutes} мин";
        }

        return $"{timeSpan.Minutes} мин {timeSpan.Seconds} сек";
    }
}
