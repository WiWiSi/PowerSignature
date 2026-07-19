using PowerSignature.Application.Interfaces;
using PowerSignature.Application.Models.Reports;

namespace PowerSignature.Application.Services.Reports;

public sealed class SignatureAnalysisReportDataBuilder : IReportDataBuilder
{
    public ReportType ReportType => ReportType.SignatureAnalysis;

    public Task<ReportDocumentData> BuildAsync(ReportExportRequest request, CancellationToken ct) =>
        throw new NotImplementedException("Экспорт signatureAnalysis будет реализован позже.");
}
