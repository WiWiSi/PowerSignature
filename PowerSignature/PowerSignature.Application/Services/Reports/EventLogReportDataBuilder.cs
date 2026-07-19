using PowerSignature.Application.Interfaces;
using PowerSignature.Application.Models.Reports;

namespace PowerSignature.Application.Services.Reports;

public sealed class EventLogReportDataBuilder : IReportDataBuilder
{
    public ReportType ReportType => ReportType.EventLog;

    public Task<ReportDocumentData> BuildAsync(ReportExportRequest request, CancellationToken ct) =>
        throw new NotImplementedException("Экспорт eventLog будет реализован позже.");
}
