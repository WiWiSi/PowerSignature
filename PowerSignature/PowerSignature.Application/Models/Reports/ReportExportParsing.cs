namespace PowerSignature.Application.Models.Reports;

public static class ReportExportParsing
{
    public static bool TryParseFormat(string? value, out ReportExportFormat format)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "pdf":
                format = ReportExportFormat.Pdf;
                return true;
            case "docx":
                format = ReportExportFormat.Docx;
                return true;
            case "xlsx":
                format = ReportExportFormat.Xlsx;
                return true;
            case "zip":
                format = ReportExportFormat.Zip;
                return true;
            default:
                format = default;
                return false;
        }
    }

    public static bool TryParseReportType(string? value, out ReportType reportType)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "enterpriseanalytics":
                reportType = ReportType.EnterpriseAnalytics;
                return true;
            case "eventlog":
                reportType = ReportType.EventLog;
                return true;
            case "signatureanalysis":
                reportType = ReportType.SignatureAnalysis;
                return true;
            default:
                reportType = default;
                return false;
        }
    }
}
