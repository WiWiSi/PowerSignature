namespace PowerSignature.Application.Models.Reports;

public sealed class ReportExportRequest
{
    public required ReportType ReportType { get; init; }
    public required ReportExportFormat Format { get; init; }
    public required DateTimeOffset DateFrom { get; init; }
    public required DateTimeOffset DateTo { get; init; }
    public Guid? WorkshopId { get; init; }
    public short? MachineTypeId { get; init; }
}
