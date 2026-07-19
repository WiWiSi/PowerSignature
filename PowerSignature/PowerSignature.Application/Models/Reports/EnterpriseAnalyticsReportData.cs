namespace PowerSignature.Application.Models.Reports;

public sealed class EnterpriseAnalyticsReportData
{
    public EnterpriseAnalyticsSummary Summary { get; init; } = new();
    public string? GroupType { get; init; }
    public IReadOnlyList<AnalyticsLoadGroupItem> LoadChart { get; init; } = [];
    public IReadOnlyList<AnalyticsTimeStructureItem> TimeStructure { get; init; } = [];
    public IReadOnlyList<AnalyticsLoadDynamicsItem> LoadDynamics { get; init; } = [];
    public IReadOnlyList<AnalyticsSummaryTableItem> SummaryTable { get; init; } = [];
    public IReadOnlyList<AnalyticsUnknownCycleItem> UnknownCycles { get; init; } = [];
    public string PeriodAssessment { get; init; } = "Норма";
    public IReadOnlyList<string> ProblemZones { get; init; } = [];
    public IReadOnlyList<string> Conclusions { get; init; } = [];
}

public sealed class EnterpriseAnalyticsSummary
{
    public int AvgCycleSec { get; init; }
    public string AvgCycleText { get; init; } = "0 мин 0 сек";
    public int TotalIdleSec { get; init; }
    public string TotalIdleText { get; init; } = "0 ч 0 мин";
    public double AvgConfidencePercent { get; init; }
    public double UnknownCyclesPercent { get; init; }
    public double AvgUtilizationPercent { get; init; }
    public int ProductionCyclesCount { get; init; }
}

public sealed class AnalyticsLoadGroupItem
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = "Без названия";
    public double UtilizationPercent { get; init; }
}

public sealed class AnalyticsTimeStructureItem
{
    public string Name { get; init; } = "Без названия";
    public double Percent { get; init; }
    public int DurationSec { get; init; }
    public string DurationText { get; init; } = "0 мин";
}

public sealed class AnalyticsLoadDynamicsItem
{
    public DateOnly Date { get; init; }
    public double LoadPercent { get; init; }
    public double IdlePercent { get; init; }
    public double NoConnectionPercent { get; init; }
    public double NeedCheckPercent { get; init; }
}

public sealed class AnalyticsSummaryTableItem
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = "Без названия";
    public int MachinesCount { get; init; }
    public int CyclesCount { get; init; }
    public int UnknownCycles { get; init; }
    public double UnknownPercent { get; init; }
    public double ConfidencePercent { get; init; }
    public double UtilizationPercent { get; init; }
    public int WorkSec { get; init; }
    public int IdleSec { get; init; }
    public int OfflineSec { get; init; }
    public int ReviewSec { get; init; }
    public string WorkTimeText { get; init; } = "0 ч 0 мин";
    public string IdleTimeText { get; init; } = "0 ч 0 мин";
    public string OfflineTimeText { get; init; } = "0 ч 0 мин";
}

public sealed class AnalyticsUnknownCycleItem
{
    public Guid ProductionCycleId { get; init; }
    public Guid? MachineId { get; init; }
    public string Machine { get; init; } = "Неизвестно";
    public string Workshop { get; init; } = "Неизвестно";
    public string Section { get; init; } = "Неизвестно";
    public DateTimeOffset? StartAt { get; init; }
    public string TimeText { get; init; } = string.Empty;
    public string FileName { get; init; } = string.Empty;
    public string? CycleRawUri { get; init; }
    public int DurationSec { get; init; }
    public string DurationText { get; init; } = "0 мин 0 сек";
    public double ConfidencePercent { get; init; }
}
