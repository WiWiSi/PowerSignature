namespace PowerSignature.Application.Models.Reports;

public sealed class ReportExportFile
{
    public required string FileName { get; init; }
    public required string ContentType { get; init; }
    public required byte[] Content { get; init; }
}
