using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Models.Reports;

public sealed class ReportDocumentData
{
    public required ReportType ReportType { get; init; }
    public required string Title { get; init; }
    public required ReportExportRequest Request { get; init; }
    public required DateTimeOffset GeneratedAt { get; init; }
    public required ReportUserInfo GeneratedBy { get; init; }
    public required IReadOnlyList<ReportFilterItem> Filters { get; init; }
    public EnterpriseAnalyticsReportData? EnterpriseAnalytics { get; init; }
    public IReadOnlyList<EventLog> EventLogItems { get; init; } = [];
}

public sealed class ReportUserInfo
{
    public required Guid Id { get; init; }
    public required string Login { get; init; }
    public required string DisplayName { get; init; }
    public string? RoleName { get; init; }
}

public sealed class ReportFilterItem
{
    public required string Label { get; init; }
    public required string Value { get; init; }
}
