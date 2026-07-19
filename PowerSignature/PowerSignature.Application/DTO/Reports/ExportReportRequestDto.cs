namespace PowerSignature.Application.DTO.Reports;

/// <summary>
/// Параметры экспорта аналитического отчета.
/// </summary>
public sealed class ExportReportRequestDto
{
    /// <summary>
    /// Тип отчета: enterpriseAnalytics, eventLog или signatureAnalysis.
    /// </summary>
    public string? ReportType { get; set; }

    /// <summary>
    /// Формат файла: pdf, docx, xlsx или zip.
    /// </summary>
    public string? Format { get; set; }

    /// <summary>
    /// Начало периода отчета.
    /// </summary>
    public DateTimeOffset DateFrom { get; set; }

    /// <summary>
    /// Конец периода отчета.
    /// </summary>
    public DateTimeOffset DateTo { get; set; }

    /// <summary>
    /// Фильтр по цеху.
    /// </summary>
    public Guid? WorkshopId { get; set; }

    /// <summary>
    /// Фильтр по типу оборудования.
    /// </summary>
    public short? MachineTypeId { get; set; }
}
