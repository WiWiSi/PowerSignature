using System.IO.Compression;
using PowerSignature.Application.Interfaces;
using PowerSignature.Application.Models.Reports;

namespace PowerSignature.Application.Services.Reports;

public sealed class ZipReportGenerator(
    PdfReportGenerator pdfReportGenerator,
    DocxReportGenerator docxReportGenerator,
    XlsxReportGenerator xlsxReportGenerator) : IReportGenerator
{
    public ReportExportFormat Format => ReportExportFormat.Zip;

    public async Task<ReportExportFile> GenerateAsync(ReportDocumentData report, CancellationToken ct)
    {
        var generatedFiles = new List<ReportExportFile>(3)
        {
            await pdfReportGenerator.GenerateAsync(report, ct),
            await docxReportGenerator.GenerateAsync(report, ct),
            await xlsxReportGenerator.GenerateAsync(report, ct)
        };

        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var file in generatedFiles)
            {
                ct.ThrowIfCancellationRequested();

                var entry = archive.CreateEntry(file.FileName, CompressionLevel.Fastest);
                await using var entryStream = entry.Open();
                await entryStream.WriteAsync(file.Content, ct);
            }
        }

        return new ReportExportFile
        {
            FileName = ReportExportShared.BuildFileName(report.Request, "zip"),
            ContentType = "application/zip",
            Content = stream.ToArray()
        };
    }
}
