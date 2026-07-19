using PowerSignature.Application.Interfaces;
using PowerSignature.Application.Models.Reports;

namespace PowerSignature.Application.Services.Reports;

public sealed class ReportExportService(
    IEnumerable<IReportDataBuilder> dataBuilders,
    IEnumerable<IReportGenerator> generators)
    : IReportExportService
{
    public async Task<ReportExportFile> ExportAsync(ReportExportRequest request, CancellationToken ct)
    {
        var dataBuilder = dataBuilders.FirstOrDefault(x => x.ReportType == request.ReportType)
            ?? throw new NotImplementedException($"Report type '{request.ReportType}' is not implemented.");

        var generator = generators.FirstOrDefault(x => x.Format == request.Format)
            ?? throw new NotImplementedException($"Format '{request.Format}' is not implemented.");

        var report = await dataBuilder.BuildAsync(request, ct);
        return await generator.GenerateAsync(report, ct);
    }
}
