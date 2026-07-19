using PowerSignature.Application.Models.Reports;

namespace PowerSignature.Application.Interfaces;

public interface IReportDataBuilder
{
    ReportType ReportType { get; }

    Task<ReportDocumentData> BuildAsync(ReportExportRequest request, CancellationToken ct);
}
