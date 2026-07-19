using PowerSignature.Application.Models.Reports;

namespace PowerSignature.Application.Interfaces;

public interface IReportExportService
{
    Task<ReportExportFile> ExportAsync(ReportExportRequest request, CancellationToken ct);
}
