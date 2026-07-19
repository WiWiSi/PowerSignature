using PowerSignature.Application.Models.Reports;

namespace PowerSignature.Application.Interfaces;

public interface IReportGenerator
{
    ReportExportFormat Format { get; }

    Task<ReportExportFile> GenerateAsync(ReportDocumentData report, CancellationToken ct);
}
