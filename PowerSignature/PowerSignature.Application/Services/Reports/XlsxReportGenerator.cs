using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using PowerSignature.Application.Interfaces;
using PowerSignature.Application.Models.Reports;
using A = DocumentFormat.OpenXml.Drawing;
using C = DocumentFormat.OpenXml.Drawing.Charts;
using Xdr = DocumentFormat.OpenXml.Drawing.Spreadsheet;

namespace PowerSignature.Application.Services.Reports;

public sealed class XlsxReportGenerator : IReportGenerator
{
    private const uint StyleDefault = 0;
    private const uint StyleTitle = 1;
    private const uint StyleHeader = 2;
    private const uint StyleText = 3;
    private const uint StyleDecimal = 4;
    private const uint StyleInteger = 5;
    private const uint StyleDate = 6;
    private const uint StyleDateTime = 7;
    private const uint StyleMarkerBlue = 8;
    private const uint StyleMarkerOrange = 9;
    private const uint StyleMarkerGreen = 10;
    private const uint StyleMarkerRed = 11;
    private const uint StyleCardLabel = 12;
    private const uint StyleCardValueBlue = 13;
    private const uint StyleCardValueOrange = 14;
    private const uint StyleCardValueRed = 15;
    private const uint StyleCardValueGreen = 16;
    private const uint StyleCardValueNeutral = 17;
    private const uint StyleProblemZone = 18;
    private const uint StyleConclusion = 19;

    private const uint DxfRed = 0;
    private const uint DxfOrange = 1;
    private const uint DxfGreen = 2;
    private const uint DxfCritical = 3;

    public ReportExportFormat Format => ReportExportFormat.Xlsx;

    public Task<ReportExportFile> GenerateAsync(ReportDocumentData report, CancellationToken ct)
    {
        if (report.ReportType != ReportType.EnterpriseAnalytics || report.EnterpriseAnalytics is null)
        {
            throw new NotImplementedException($"XLSX export for report type '{report.ReportType}' is not implemented.");
        }

        var analytics = report.EnterpriseAnalytics;

        using var stream = new MemoryStream();
        using (var document = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook, true))
        {
            var workbookPart = document.AddWorkbookPart();
            workbookPart.Workbook = new Workbook();
            workbookPart.AddNewPart<WorkbookStylesPart>().Stylesheet = CreateStylesheet();

            var sheets = workbookPart.Workbook.AppendChild(new Sheets());
            uint sheetId = 1;

            BuildSummarySheet(workbookPart, sheets, ref sheetId, report, analytics);
            BuildTimeStructureSheet(workbookPart, sheets, ref sheetId, analytics);
            BuildLoadDynamicsSheet(workbookPart, sheets, ref sheetId, analytics);
            BuildGroupsSheet(workbookPart, sheets, ref sheetId, analytics);
            BuildUnknownCyclesSheet(workbookPart, sheets, ref sheetId, analytics);
            BuildProblemsSheet(workbookPart, sheets, ref sheetId, analytics);

            workbookPart.Workbook.Save();
        }

        return Task.FromResult(new ReportExportFile
        {
            FileName = ReportExportShared.BuildFileName(report.Request, "xlsx"),
            ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            Content = stream.ToArray()
        });
    }

    private static void BuildSummarySheet(WorkbookPart workbookPart, Sheets sheets, ref uint sheetId, ReportDocumentData report, EnterpriseAnalyticsReportData analytics)
    {
        var ctx = CreateSheet(workbookPart, sheets, ref sheetId, "Сводка");
        ctx.AddTitle("Сводка аналитики предприятия", 1);

        var periodValue = report.Filters.FirstOrDefault(x => string.Equals(x.Label, "Период", StringComparison.OrdinalIgnoreCase))?.Value
            ?? $"{report.Request.DateFrom:dd.MM.yyyy HH:mm} - {report.Request.DateTo:dd.MM.yyyy HH:mm}";

        ctx.AddRow(
            CellSpec.Text("Тип отчёта", StyleHeader),
            CellSpec.Text(FormatMode(report.Request.ReportType), StyleText),
            CellSpec.Text("Тип группировки", StyleHeader),
            CellSpec.Text(analytics.GroupType ?? "-", StyleText),
            CellSpec.Text("Период отчёта", StyleHeader),
            CellSpec.Text(periodValue, StyleText),
            CellSpec.Text("Дата формирования", StyleHeader),
            CellSpec.Date(report.GeneratedAt.LocalDateTime, StyleDateTime));
        ctx.SetColumnWidth(8, 22);
        ctx.AddRow(
            CellSpec.Text("Пользователь", StyleHeader),
            CellSpec.Text(report.GeneratedBy.DisplayName, StyleText),
            CellSpec.Text("Статус периода", StyleHeader),
            CellSpec.Text(analytics.PeriodAssessment, StyleText),
            CellSpec.Text(string.Empty, StyleText),
            CellSpec.Text(string.Empty, StyleText),
            CellSpec.Text(string.Empty, StyleText),
            CellSpec.Text(string.Empty, StyleText));

        ctx.AddRow(
            CellSpec.Text("Средняя загрузка, %", StyleCardLabel),
            CellSpec.Text(" ", StyleCardLabel),
            CellSpec.Text("Общий простой", StyleCardLabel),
            CellSpec.Text(" ", StyleCardLabel),
            CellSpec.Text("Производственные циклы", StyleCardLabel),
            CellSpec.Text(" ", StyleCardLabel),
            CellSpec.Text("Неопознанные циклы, %", StyleCardLabel),
            CellSpec.Text(" ", StyleCardLabel));

        ctx.AddRow(
            CellSpec.Text($"{analytics.Summary.AvgUtilizationPercent:F1}", GetCardValueStyle(GetUtilizationBand(analytics.Summary.AvgUtilizationPercent))),
            CellSpec.Text(" ", GetCardValueStyle(GetUtilizationBand(analytics.Summary.AvgUtilizationPercent))),
            CellSpec.Text(analytics.Summary.TotalIdleText, analytics.Summary.TotalIdleSec > 0 ? StyleCardValueOrange : StyleCardValueNeutral),
            CellSpec.Text(" ", analytics.Summary.TotalIdleSec > 0 ? StyleCardValueOrange : StyleCardValueNeutral),
            CellSpec.Text(analytics.Summary.ProductionCyclesCount.ToString(CultureInfo.InvariantCulture), StyleCardValueNeutral),
            CellSpec.Text(" ", StyleCardValueNeutral),
            CellSpec.Text($"{analytics.Summary.UnknownCyclesPercent:F1}", analytics.Summary.UnknownCyclesPercent > 0 ? StyleCardValueOrange : StyleCardValueNeutral),
            CellSpec.Text(" ", analytics.Summary.UnknownCyclesPercent > 0 ? StyleCardValueOrange : StyleCardValueNeutral));

        ctx.AddRow(
            CellSpec.Text("Средняя достоверность, %", StyleCardLabel),
            CellSpec.Text(" ", StyleCardLabel),
            CellSpec.Text("Средний цикл", StyleCardLabel),
            CellSpec.Text(" ", StyleCardLabel),
            CellSpec.Text(" ", StyleText),
            CellSpec.Text(" ", StyleText),
            CellSpec.Text(" ", StyleText),
            CellSpec.Text(" ", StyleText));

        ctx.AddRow(
            CellSpec.Text($"{analytics.Summary.AvgConfidencePercent:F1}", GetCardValueStyle(GetConfidenceBand(analytics.Summary.AvgConfidencePercent))),
            CellSpec.Text(" ", GetCardValueStyle(GetConfidenceBand(analytics.Summary.AvgConfidencePercent))),
            CellSpec.Text(analytics.Summary.AvgCycleText, StyleCardValueNeutral),
            CellSpec.Text(" ", StyleCardValueNeutral),
            CellSpec.Text(" ", StyleText),
            CellSpec.Text(" ", StyleText),
            CellSpec.Text(" ", StyleText),
            CellSpec.Text(" ", StyleText));

        ctx.AddRow(
            CellSpec.Text("Проблемные зоны и выводы", StyleHeader),
            CellSpec.Text(" ", StyleHeader),
            CellSpec.Text(" ", StyleHeader),
            CellSpec.Text(" ", StyleHeader),
            CellSpec.Text(" ", StyleHeader),
            CellSpec.Text(" ", StyleHeader),
            CellSpec.Text(" ", StyleHeader),
            CellSpec.Text(" ", StyleHeader));

        foreach (var problem in analytics.ProblemZones.Take(3))
        {
            ctx.AddRow(
                CellSpec.Text(problem, StyleProblemZone),
                CellSpec.Text(" ", StyleProblemZone),
                CellSpec.Text(" ", StyleProblemZone),
                CellSpec.Text(" ", StyleProblemZone),
                CellSpec.Text(" ", StyleProblemZone),
                CellSpec.Text(" ", StyleProblemZone),
                CellSpec.Text(" ", StyleProblemZone),
                CellSpec.Text(" ", StyleProblemZone));
        }

        foreach (var conclusion in analytics.Conclusions.Take(3))
        {
            ctx.AddRow(
                CellSpec.Text(conclusion, StyleConclusion),
                CellSpec.Text(" ", StyleConclusion),
                CellSpec.Text(" ", StyleConclusion),
                CellSpec.Text(" ", StyleConclusion),
                CellSpec.Text(" ", StyleConclusion),
                CellSpec.Text(" ", StyleConclusion),
                CellSpec.Text(" ", StyleConclusion),
                CellSpec.Text(" ", StyleConclusion));
        }

        AddDoughnutChart(
            ctx.WorksheetPart,
            "Структура времени",
            "Структура времени",
            BuildRangeFormula("Структура времени", "F", 3, (uint)(2 + analytics.TimeStructure.Count)),
            BuildRangeFormula("Структура времени", "C", 3, (uint)(2 + analytics.TimeStructure.Count)),
            analytics.TimeStructure.Select(x => ReportExportShared.GetTimeStructureColor(x.Name)).ToArray(),
            0, 15, 1, 28);


        var groupsCount = analytics.SummaryTable.Count;
        const string groupSourceColumn = "A";
        const string groupValueColumn = "D";
        const string groupSheet = "Группы";

        AddBarChart(
            ctx.WorksheetPart,
            "Загрузка по группам",
            groupSheet,
            BuildRangeFormula(groupSheet, groupSourceColumn, 3, (uint)(2 + groupsCount)),
            BuildRangeFormula(groupSheet, groupValueColumn, 3, (uint)(2 + groupsCount)),
            "2F7AB5",
            Math.Max(100, analytics.SummaryTable.Count > 0 ? analytics.SummaryTable.Max(x => x.UtilizationPercent) * 1.12 : 100),
            1, 15, 5, 28);

        AddLineChart(
            ctx.WorksheetPart,
            "Динамика загрузки",
            "Динамика загрузки",
            BuildRangeFormula("Динамика загрузки", "A", 3, (uint)(2 + analytics.LoadDynamics.Count)),
            [
                new ChartSeries("Загрузка, %", BuildRangeFormula("Динамика загрузки", "B", 3, (uint)(2 + analytics.LoadDynamics.Count)), "2F7AB5"),
                new ChartSeries("Простой, %", BuildRangeFormula("Динамика загрузки", "C", 3, (uint)(2 + analytics.LoadDynamics.Count)), "F59E0B"),
                new ChartSeries("Нет связи, %", BuildRangeFormula("Динамика загрузки", "D", 3, (uint)(2 + analytics.LoadDynamics.Count)), "22C55E"),
                new ChartSeries("Нужна проверка, %", BuildRangeFormula("Динамика загрузки", "E", 3, (uint)(2 + analytics.LoadDynamics.Count)), "EF4444")
            ],
            0, 29, 8, 49);

        FinalizeSheet(ctx);
    }

    private static void BuildTimeStructureSheet(WorkbookPart workbookPart, Sheets sheets, ref uint sheetId, EnterpriseAnalyticsReportData analytics)
    {
        var ctx = CreateSheet(workbookPart, sheets, ref sheetId, "Структура времени");
        ctx.AddTitle("Структура времени", 5);
        ctx.AddHeaderRow("Маркер", "Состояние", "Доля, %", "Длительность, сек", "Длительность текстом");
        ctx.SetColumnWidth(1, 8);
        ctx.HideColumn(6);

        var firstDataRow = ctx.CurrentRow + 1;
        foreach (var item in analytics.TimeStructure)
        {
            ctx.AddRow(
                CellSpec.Blank(GetMarkerStyle(item.Name)),
                CellSpec.Text(item.Name, StyleText),
                CellSpec.Number(item.Percent, StyleDecimal),
                CellSpec.Number(item.DurationSec, StyleInteger),
                CellSpec.Text(string.IsNullOrWhiteSpace(item.DurationText) ? FormatDuration(item.DurationSec) : item.DurationText, StyleText),
                CellSpec.Text(BuildLegendLabel(item.Name, item.Percent), StyleText));
        }

        var lastDataRow = ctx.CurrentRow;
        ctx.ApplyTableLayout(5, firstDataRow - 1, lastDataRow, freezeRows: 0);
        AddDoughnutChart(
            ctx.WorksheetPart,
            "Структура времени",
            "Структура времени",
            BuildRangeFormula("Структура времени", "F", firstDataRow, lastDataRow),
            BuildRangeFormula("Структура времени", "C", firstDataRow, lastDataRow),
            analytics.TimeStructure.Select(x => ReportExportShared.GetTimeStructureColor(x.Name)).ToArray(),
            7, 1, 14, 14);
        FinalizeSheet(ctx);
    }

    private static void BuildLoadDynamicsSheet(WorkbookPart workbookPart, Sheets sheets, ref uint sheetId, EnterpriseAnalyticsReportData analytics)
    {
        var ctx = CreateSheet(workbookPart, sheets, ref sheetId, "Динамика загрузки");
        ctx.AddTitle("Динамика загрузки", 5);
        ctx.AddHeaderRow("Дата", "Загрузка, %", "Простой, %", "Нет связи, %", "Нужна проверка, %");

        var firstDataRow = ctx.CurrentRow + 1;
        foreach (var item in analytics.LoadDynamics)
        {
            ctx.AddRow(
                CellSpec.Date(item.Date.ToDateTime(TimeOnly.MinValue), StyleDate),
                CellSpec.Number(item.LoadPercent, StyleDecimal),
                CellSpec.Number(item.IdlePercent, StyleDecimal),
                CellSpec.Number(item.NoConnectionPercent, StyleDecimal),
                CellSpec.Number(item.NeedCheckPercent, StyleDecimal));
        }

        var lastDataRow = ctx.CurrentRow;
        ctx.ApplyTableLayout(5, firstDataRow - 1, lastDataRow, freezeRows: 0);
        AddLessThanConditionalFormatting(ctx.Worksheet, BuildRange("B", firstDataRow, lastDataRow), 30, DxfRed);
        AddBetweenConditionalFormatting(ctx.Worksheet, BuildRange("B", firstDataRow, lastDataRow), 30, 60, DxfOrange);
        AddGreaterOrEqualConditionalFormatting(ctx.Worksheet, BuildRange("B", firstDataRow, lastDataRow), 60, DxfGreen);
        AddGreaterThanConditionalFormatting(ctx.Worksheet, BuildRange("C", firstDataRow, lastDataRow), 0, DxfOrange);
        AddGreaterThanConditionalFormatting(ctx.Worksheet, BuildRange("D", firstDataRow, lastDataRow), 0, DxfRed);
        AddGreaterThanConditionalFormatting(ctx.Worksheet, BuildRange("E", firstDataRow, lastDataRow), 0, DxfRed);
        AddLineChart(
            ctx.WorksheetPart,
            "Динамика загрузки",
            "Динамика загрузки",
            BuildRangeFormula("Динамика загрузки", "A", firstDataRow, lastDataRow),
            [
                new ChartSeries("Загрузка, %", BuildRangeFormula("Динамика загрузки", "B", firstDataRow, lastDataRow), "2F7AB5"),
                new ChartSeries("Простой, %", BuildRangeFormula("Динамика загрузки", "C", firstDataRow, lastDataRow), "F59E0B"),
                new ChartSeries("Нет связи, %", BuildRangeFormula("Динамика загрузки", "D", firstDataRow, lastDataRow), "22C55E"),
                new ChartSeries("Нужна проверка, %", BuildRangeFormula("Динамика загрузки", "E", firstDataRow, lastDataRow), "EF4444")
            ],
            7, 1, 20, 20);
        FinalizeSheet(ctx);
    }

    private static void BuildGroupsSheet(WorkbookPart workbookPart, Sheets sheets, ref uint sheetId, EnterpriseAnalyticsReportData analytics)
    {
        var ctx = CreateSheet(workbookPart, sheets, ref sheetId, "Группы");
        ctx.AddTitle("Аналитика по группам", 10);
        ctx.AddHeaderRow("Группа", "Станки", "Циклы", "Загрузка, %", "Работа", "Простой", "Нет связи", "Неопознанные циклы", "Unknown, %", "Confidence, %");

        var firstDataRow = ctx.CurrentRow + 1;
        foreach (var item in analytics.SummaryTable)
        {
            ctx.AddRow(
                CellSpec.Text(item.Name, StyleText),
                CellSpec.Number(item.MachinesCount, StyleInteger),
                CellSpec.Number(item.CyclesCount, StyleInteger),
                CellSpec.Number(item.UtilizationPercent, StyleDecimal),
                CellSpec.Text(item.WorkTimeText, StyleText),
                CellSpec.Text(item.IdleTimeText, StyleText),
                CellSpec.Text(item.OfflineTimeText, StyleText),
                CellSpec.Number(item.UnknownCycles, StyleInteger),
                CellSpec.Number(item.UnknownPercent, StyleDecimal),
                CellSpec.Number(item.ConfidencePercent, StyleDecimal));
        }

        var lastDataRow = ctx.CurrentRow;
        ctx.ApplyTableLayout(10, firstDataRow - 1, lastDataRow, freezeRows: 0);
        AddLessThanConditionalFormatting(ctx.Worksheet, BuildRange("D", firstDataRow, lastDataRow), 30, DxfRed);
        AddBetweenConditionalFormatting(ctx.Worksheet, BuildRange("D", firstDataRow, lastDataRow), 30, 60, DxfOrange);
        AddGreaterOrEqualConditionalFormatting(ctx.Worksheet, BuildRange("D", firstDataRow, lastDataRow), 60, DxfGreen);
        AddTextNotEqualConditionalFormatting(ctx.Worksheet, BuildRange("F", firstDataRow, lastDataRow), "0 мин", DxfOrange);
        AddTextNotEqualConditionalFormatting(ctx.Worksheet, BuildRange("G", firstDataRow, lastDataRow), "0 мин", DxfRed);
        AddGreaterThanConditionalFormatting(ctx.Worksheet, BuildRange("H", firstDataRow, lastDataRow), 0, DxfOrange);
        AddLessThanConditionalFormatting(ctx.Worksheet, BuildRange("J", firstDataRow, lastDataRow), 60, DxfRed);
        AddBetweenConditionalFormatting(ctx.Worksheet, BuildRange("J", firstDataRow, lastDataRow), 60, 80, DxfOrange);
        AddGreaterOrEqualConditionalFormatting(ctx.Worksheet, BuildRange("J", firstDataRow, lastDataRow), 80, DxfGreen);
        AddBarChart(
            ctx.WorksheetPart,
            "Загрузка по группам",
            "Группы",
            BuildRangeFormula("Группы", "A", firstDataRow, lastDataRow),
            BuildRangeFormula("Группы", "D", firstDataRow, lastDataRow),
            "2F7AB5",
            Math.Max(100, analytics.SummaryTable.Count > 0 ? analytics.SummaryTable.Max(x => x.UtilizationPercent) * 1.12 : 100),
            11, 1, 21, 20);
        FinalizeSheet(ctx);
    }

    private static void BuildUnknownCyclesSheet(WorkbookPart workbookPart, Sheets sheets, ref uint sheetId, EnterpriseAnalyticsReportData analytics)
    {
        var ctx = CreateSheet(workbookPart, sheets, ref sheetId, "Неопознанные циклы");
        ctx.AddTitle("Неопознанные циклы", 7);
        ctx.AddHeaderRow("Станок", "Цех", "Участок", "Время", "Длительность", "Confidence, %", "Файл");

        var firstDataRow = ctx.CurrentRow + 1;
        foreach (var item in analytics.UnknownCycles)
        {
            ctx.AddRow(
                CellSpec.Text(item.Machine, StyleText),
                CellSpec.Text(item.Workshop, StyleText),
                CellSpec.Text(item.Section, StyleText),
                CellSpec.Text(item.TimeText, StyleText),
                CellSpec.Text(item.DurationText, StyleText),
                CellSpec.Number(item.ConfidencePercent, StyleDecimal),
                CellSpec.Text(item.FileName, StyleText));
        }

        var lastDataRow = ctx.CurrentRow;
        ctx.ApplyTableLayout(7, firstDataRow - 1, lastDataRow, freezeRows: 0);
        AddLessThanConditionalFormatting(ctx.Worksheet, BuildRange("F", firstDataRow, lastDataRow), 60, DxfRed);
        FinalizeSheet(ctx);
    }

    private static void BuildProblemsSheet(WorkbookPart workbookPart, Sheets sheets, ref uint sheetId, EnterpriseAnalyticsReportData analytics)
    {
        var ctx = CreateSheet(workbookPart, sheets, ref sheetId, "Проблемные зоны");
        ctx.AddTitle("Проблемные зоны и выводы", 2);
        ctx.AddHeaderRow("Тип", "Описание");
        ctx.SetColumnWidth(2, 60);

        var problems = analytics.ProblemZones.Count > 0 ? analytics.ProblemZones : BuildFallbackProblems(analytics);
        var conclusions = analytics.Conclusions.Count > 0 ? analytics.Conclusions : ["Выводы отсутствуют."];

        var firstDataRow = ctx.CurrentRow + 1;
        foreach (var problem in problems)
        {
            ctx.AddRow(CellSpec.Text("Проблемная зона", StyleProblemZone), CellSpec.Text(problem, StyleText));
        }

        foreach (var conclusion in conclusions)
        {
            ctx.AddRow(CellSpec.Text("Вывод", StyleConclusion), CellSpec.Text(conclusion, StyleText));
        }

        var lastDataRow = ctx.CurrentRow;
        ctx.ApplyTableLayout(2, firstDataRow - 1, lastDataRow, freezeRows: 0);
        FinalizeSheet(ctx);
    }

    private static SheetContext CreateSheet(WorkbookPart workbookPart, Sheets sheets, ref uint sheetId, string sheetName)
    {
        var worksheetPart = workbookPart.AddNewPart<WorksheetPart>();
        var sheetData = new SheetData();
        var worksheet = new Worksheet();
        worksheet.Append(new SheetViews(new SheetView { WorkbookViewId = 0U }));
        worksheet.Append(sheetData);
        worksheetPart.Worksheet = worksheet;

        var relationshipId = workbookPart.GetIdOfPart(worksheetPart);
        sheets.Append(new Sheet
        {
            Id = relationshipId,
            SheetId = sheetId++,
            Name = sheetName
        });

        return new SheetContext(worksheetPart, worksheet, sheetData);
    }

    private static void FinalizeSheet(SheetContext ctx)
    {
        var autoFilter = ctx.Worksheet.Elements<AutoFilter>().FirstOrDefault();
        var mergeCells = ctx.Worksheet.Elements<MergeCells>().FirstOrDefault();
        var conditionalFormatting = ctx.Worksheet.Elements<ConditionalFormatting>().ToList();
        var drawing = ctx.Worksheet.Elements<DocumentFormat.OpenXml.Spreadsheet.Drawing>().FirstOrDefault();

        autoFilter?.Remove();
        mergeCells?.Remove();
        drawing?.Remove();
        foreach (var item in conditionalFormatting)
        {
            item.Remove();
        }

        var columns = new Columns();
        for (var index = 0; index < ctx.Widths.Count; index++)
        {
            columns.Append(new Column
            {
                Min = (uint)(index + 1),
                Max = (uint)(index + 1),
                Width = Math.Min(Math.Max(ctx.Widths[index] + 2, 10), 80),
                CustomWidth = true,
                Hidden = ctx.HiddenColumns.Contains(index + 1)
            });
        }

        ctx.Worksheet.InsertAt(columns, 1);

        OpenXmlElement? anchor = ctx.Worksheet.GetFirstChild<SheetData>();
        if (anchor is not null)
        {
            if (autoFilter is not null)
            {
                ctx.Worksheet.InsertAfter(autoFilter, anchor);
                anchor = autoFilter;
            }

            if (mergeCells is not null)
            {
                ctx.Worksheet.InsertAfter(mergeCells, anchor);
                anchor = mergeCells;
            }

            foreach (var item in conditionalFormatting)
            {
                ctx.Worksheet.InsertAfter(item, anchor);
                anchor = item;
            }

            if (drawing is not null)
            {
                ctx.Worksheet.InsertAfter(drawing, anchor);
            }
        }

        ctx.Worksheet.Save();
    }

    private static CellSpec CreateValueCell(object? value, uint style)
    {
        return value switch
        {
            DateTime dateTime => CellSpec.Date(dateTime, style),
            DateTimeOffset dto => CellSpec.Date(dto.LocalDateTime, style),
            double doubleValue => CellSpec.Number(doubleValue, style),
            int intValue => CellSpec.Number(intValue, style),
            _ => CellSpec.Text(value?.ToString() ?? "-", style)
        };
    }

    private static uint GetMarkerStyle(string name)
    {
        return ReportExportShared.GetTimeStructureColor(name) switch
        {
            "2F7AB5" => StyleMarkerBlue,
            "F59E0B" => StyleMarkerOrange,
            "22C55E" => StyleMarkerGreen,
            _ => StyleMarkerRed
        };
    }

    private static string FormatMode(ReportType reportType) =>
        reportType switch
        {
            ReportType.EnterpriseAnalytics => "enterpriseAnalytics",
            ReportType.EventLog => "eventLog",
            ReportType.SignatureAnalysis => "signatureAnalysis",
            _ => reportType.ToString()
        };

    private static IReadOnlyList<string> BuildFallbackProblems(EnterpriseAnalyticsReportData analytics)
    {
        var problems = new List<string>();

        if (analytics.Summary.AvgUtilizationPercent < 30)
        {
            problems.Add($"Низкая загрузка оборудования: {analytics.Summary.AvgUtilizationPercent:F1}%");
        }

        var worstIdle = analytics.SummaryTable.OrderByDescending(x => x.IdleSec).FirstOrDefault();
        if (analytics.Summary.TotalIdleSec > 0 && worstIdle is not null && worstIdle.IdleSec > 0)
        {
            problems.Add($"{worstIdle.Name} - высокий простой: {worstIdle.IdleTimeText}");
        }

        foreach (var offline in analytics.SummaryTable.Where(x => x.OfflineSec > 0))
        {
            problems.Add($"{offline.Name} - потери связи: {offline.OfflineTimeText}");
        }

        if (analytics.UnknownCycles.Count > 0)
        {
            problems.Add($"Обнаружены неопознанные циклы: {analytics.UnknownCycles.Count}");
        }

        return problems.Count == 0 ? ["Проблемные зоны не выявлены."] : problems;
    }

    private static string FormatDuration(int durationSec)
    {
        if (durationSec <= 0)
        {
            return "0 мин";
        }

        var timeSpan = TimeSpan.FromSeconds(durationSec);
        if (timeSpan.TotalHours >= 1)
        {
            return $"{(int)timeSpan.TotalHours} ч {timeSpan.Minutes} мин";
        }

        return $"{timeSpan.Minutes} мин {timeSpan.Seconds} сек";
    }

    private static string BuildLegendLabel(string name, double percent) =>
        $"{name} - {percent.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',')}%";

    private static void AddLessThanConditionalFormatting(Worksheet worksheet, string range, double threshold, uint dxfId) =>
        AddFormulaConditionalFormatting(worksheet, range, $"{GetRangeStartCell(range)}<{threshold.ToString(CultureInfo.InvariantCulture)}", dxfId);

    private static void AddGreaterThanConditionalFormatting(Worksheet worksheet, string range, double threshold, uint dxfId) =>
        AddFormulaConditionalFormatting(worksheet, range, $"{GetRangeStartCell(range)}>{threshold.ToString(CultureInfo.InvariantCulture)}", dxfId);

    private static void AddGreaterOrEqualConditionalFormatting(Worksheet worksheet, string range, double threshold, uint dxfId) =>
        AddFormulaConditionalFormatting(worksheet, range, $"{GetRangeStartCell(range)}>={threshold.ToString(CultureInfo.InvariantCulture)}", dxfId);

    private static void AddBetweenConditionalFormatting(Worksheet worksheet, string range, double minValue, double maxValue, uint dxfId) =>
        AddFormulaConditionalFormatting(
            worksheet,
            range,
            $"AND({GetRangeStartCell(range)}>={minValue.ToString(CultureInfo.InvariantCulture)},{GetRangeStartCell(range)}<{maxValue.ToString(CultureInfo.InvariantCulture)})",
            dxfId);

    private static void AddTextEqualsConditionalFormatting(Worksheet worksheet, string cellReference, string value, uint dxfId) =>
        AddFormulaConditionalFormatting(worksheet, cellReference, $"EXACT({cellReference},\"{value}\")", dxfId);

    private static void AddTextNotEqualConditionalFormatting(Worksheet worksheet, string range, string value, uint dxfId) =>
        AddFormulaConditionalFormatting(worksheet, range, $"{GetRangeStartCell(range)}<>\"{value}\"", dxfId);

    private static void AddFormulaConditionalFormatting(Worksheet worksheet, string range, string formula, uint dxfId)
    {
        var rule = new ConditionalFormattingRule
        {
            Type = ConditionalFormatValues.Expression,
            FormatId = dxfId,
            Priority = worksheet.Descendants<ConditionalFormattingRule>().Count() + 1
        };
        rule.Append(new Formula(formula));

        worksheet.Append(new ConditionalFormatting(rule)
        {
            SequenceOfReferences = new ListValue<StringValue> { InnerText = range }
        });
    }

    private static string BuildRange(string column, uint firstRow, uint lastRow) => $"{column}{firstRow}:{column}{Math.Max(firstRow, lastRow)}";
    private static string GetRangeStartCell(string range) => range.Split(':')[0];

    private static Stylesheet CreateStylesheet()
    {
        var numberingFormats = new NumberingFormats(
            new NumberingFormat { NumberFormatId = 164, FormatCode = StringValue.FromString("0.0") },
            new NumberingFormat { NumberFormatId = 165, FormatCode = StringValue.FromString("dd.mm.yyyy") },
            new NumberingFormat { NumberFormatId = 166, FormatCode = StringValue.FromString("dd.mm.yyyy hh:mm") })
        { Count = 3U };

        var fonts = new Fonts(
            new Font(new FontSize { Val = 11D }, new Color { Rgb = ToArgb("0F172A") }, new FontName { Val = "Calibri" }),
            new Font(new Bold(), new FontSize { Val = 14D }, new Color { Rgb = ToArgb("0F172A") }, new FontName { Val = "Calibri" }),
            new Font(new Bold(), new FontSize { Val = 11D }, new Color { Rgb = ToArgb("0F172A") }, new FontName { Val = "Calibri" }))
        { Count = 3U };

        var fills = new Fills(
            new Fill(new PatternFill { PatternType = PatternValues.None }),
            new Fill(new PatternFill { PatternType = PatternValues.Gray125 }),
            CreateSolidFill("F1F5F9"),
            CreateSolidFill("2F7AB5"),
            CreateSolidFill("F59E0B"),
            CreateSolidFill("22C55E"),
            CreateSolidFill("EF4444"),
            CreateSolidFill("FEE2E2"),
            CreateSolidFill("FEF3C7"),
            CreateSolidFill("DCFCE7"),
            CreateSolidFill("DBEAFE"),
            CreateSolidFill("EFF6FF"))
        { Count = 12U };

        var borders = new Borders(
            new Border(),
            CreateThinBorder("E2E8F0"))
        { Count = 2U };

        var cellFormats = new CellFormats(
            CreateCellFormat(),
            CreateCellFormat(fontId: 1, applyAlignment: true, horizontal: HorizontalAlignmentValues.Left),
            CreateCellFormat(fontId: 2, fillId: 2, borderId: 1, applyFill: true, applyBorder: true, applyAlignment: true, horizontal: HorizontalAlignmentValues.Center),
            CreateCellFormat(borderId: 1, applyBorder: true),
            CreateCellFormat(borderId: 1, applyBorder: true, numberFormatId: 164, applyNumberFormat: true),
            CreateCellFormat(borderId: 1, applyBorder: true, numberFormatId: 1, applyNumberFormat: true),
            CreateCellFormat(borderId: 1, applyBorder: true, numberFormatId: 165, applyNumberFormat: true),
            CreateCellFormat(borderId: 1, applyBorder: true, numberFormatId: 166, applyNumberFormat: true),
            CreateCellFormat(fillId: 3, borderId: 1, applyFill: true, applyBorder: true),
            CreateCellFormat(fillId: 4, borderId: 1, applyFill: true, applyBorder: true),
            CreateCellFormat(fillId: 5, borderId: 1, applyFill: true, applyBorder: true),
            CreateCellFormat(fillId: 6, borderId: 1, applyFill: true, applyBorder: true),
            CreateCellFormat(fontId: 2, fillId: 11, borderId: 1, applyFill: true, applyBorder: true),
            CreateCellFormat(fontId: 1, fillId: 11, borderId: 1, applyFill: true, applyBorder: true, applyAlignment: true, horizontal: HorizontalAlignmentValues.Center),
            CreateCellFormat(fontId: 1, fillId: 8, borderId: 1, applyFill: true, applyBorder: true, applyAlignment: true, horizontal: HorizontalAlignmentValues.Center),
            CreateCellFormat(fontId: 1, fillId: 9, borderId: 1, applyFill: true, applyBorder: true, applyAlignment: true, horizontal: HorizontalAlignmentValues.Center),
            CreateCellFormat(fontId: 1, fillId: 10, borderId: 1, applyFill: true, applyBorder: true, applyAlignment: true, horizontal: HorizontalAlignmentValues.Center),
            CreateCellFormat(fontId: 1, fillId: 3, borderId: 1, applyFill: true, applyBorder: true, applyAlignment: true, horizontal: HorizontalAlignmentValues.Center),
            CreateCellFormat(fillId: 9, borderId: 1, applyFill: true, applyBorder: true),
            CreateCellFormat(fillId: 11, borderId: 1, applyFill: true, applyBorder: true))
        { Count = 20U };

        var differentialFormats = new DifferentialFormats(
            new DifferentialFormat(
                new Font(new Bold(), new Color { Rgb = ToArgb("991B1B") }),
                new DocumentFormat.OpenXml.Spreadsheet.Fill(new PatternFill(new ForegroundColor { Rgb = ToArgb("FEE2E2") }) { PatternType = PatternValues.Solid })),
            new DifferentialFormat(
                new Font(new Bold(), new Color { Rgb = ToArgb("92400E") }),
                new DocumentFormat.OpenXml.Spreadsheet.Fill(new PatternFill(new ForegroundColor { Rgb = ToArgb("FEF3C7") }) { PatternType = PatternValues.Solid })),
            new DifferentialFormat(
                new Font(new Bold(), new Color { Rgb = ToArgb("166534") }),
                new DocumentFormat.OpenXml.Spreadsheet.Fill(new PatternFill(new ForegroundColor { Rgb = ToArgb("DCFCE7") }) { PatternType = PatternValues.Solid })),
            new DifferentialFormat(
                new Font(new Bold(), new Color { Rgb = ToArgb("991B1B") }),
                new DocumentFormat.OpenXml.Spreadsheet.Fill(new PatternFill(new ForegroundColor { Rgb = ToArgb("FEE2E2") }) { PatternType = PatternValues.Solid })))
        { Count = 4U };

        return new Stylesheet(numberingFormats, fonts, fills, borders, new CellStyleFormats(new CellFormat()), cellFormats, differentialFormats);
    }

    private static DocumentFormat.OpenXml.Spreadsheet.Fill CreateSolidFill(string hexColor) =>
        new(new PatternFill(new ForegroundColor { Rgb = ToArgb(hexColor) }, new BackgroundColor { Indexed = 64U }) { PatternType = PatternValues.Solid });

    private static Border CreateThinBorder(string color) =>
        new(
            new LeftBorder { Style = BorderStyleValues.Thin, Color = new Color { Rgb = ToArgb(color) } },
            new RightBorder { Style = BorderStyleValues.Thin, Color = new Color { Rgb = ToArgb(color) } },
            new TopBorder { Style = BorderStyleValues.Thin, Color = new Color { Rgb = ToArgb(color) } },
            new BottomBorder { Style = BorderStyleValues.Thin, Color = new Color { Rgb = ToArgb(color) } },
            new DiagonalBorder());

    private static string ToArgb(string color) =>
        color.Length == 6 ? $"FF{color}" : color;

    private static CellFormat CreateCellFormat(
        uint fontId = 0,
        uint fillId = 0,
        uint borderId = 0,
        uint numberFormatId = 0,
        bool applyFill = false,
        bool applyBorder = false,
        bool applyNumberFormat = false,
        bool applyAlignment = false,
        HorizontalAlignmentValues? horizontal = null)
    {
        var cellFormat = new CellFormat
        {
            FontId = fontId,
            FillId = fillId,
            BorderId = borderId,
            NumberFormatId = numberFormatId,
            ApplyFill = applyFill,
            ApplyBorder = applyBorder,
            ApplyNumberFormat = applyNumberFormat,
            ApplyAlignment = applyAlignment
        };

        if (applyAlignment)
        {
            cellFormat.Alignment = new Alignment
            {
                Horizontal = horizontal ?? HorizontalAlignmentValues.Left,
                Vertical = VerticalAlignmentValues.Center
            };
        }

        return cellFormat;
    }

    private sealed class SheetContext(WorksheetPart worksheetPart, Worksheet worksheet, SheetData sheetData)
    {
        public WorksheetPart WorksheetPart { get; } = worksheetPart;
        public Worksheet Worksheet { get; } = worksheet;
        public SheetData SheetData { get; } = sheetData;
        public uint CurrentRow { get; private set; }
        public List<double> Widths { get; } = [];
        public HashSet<int> HiddenColumns { get; } = [];

        public void AddTitle(string title, int columnCount)
        {
            AddRow(CellSpec.Text(title, StyleTitle));

            if (columnCount > 1)
            {
                AddMerge($"A1:{GetColumnName(columnCount)}1");
            }
        }

        public void AddMerge(string range)
        {
            var mergeCells = Worksheet.Elements<MergeCells>().FirstOrDefault();
            if (mergeCells is null)
            {
                mergeCells = new MergeCells();
                Worksheet.Append(mergeCells);
            }

            mergeCells.Append(new MergeCell { Reference = range });
        }

        public void AddHeaderRow(params string[] headers)
        {
            AddRow(headers.Select(x => CellSpec.Text(x, StyleHeader)).ToArray());
        }

        public void HideColumn(int columnIndex)
        {
            HiddenColumns.Add(columnIndex);
        }

        public void SetColumnWidth(int columnIndex, double width)
        {
            while (Widths.Count < columnIndex)
            {
                Widths.Add(10);
            }

            Widths[columnIndex - 1] = Math.Max(Widths[columnIndex - 1], width);
        }

        public void AddRow(params CellSpec[] cells)
        {
            CurrentRow++;
            var row = new Row { RowIndex = CurrentRow };

            for (var index = 0; index < cells.Length; index++)
            {
                var cellReference = $"{GetColumnName(index + 1)}{CurrentRow}";
                row.Append(cells[index].ToCell(cellReference));
                TrackWidth(index, cells[index].DisplayText);
            }

            SheetData.Append(row);
        }

        public void ApplyTableLayout(int columnCount, uint headerRow, uint lastRow, uint freezeRows)
        {
            if (lastRow < headerRow)
            {
                lastRow = headerRow;
            }

            var sheetView = Worksheet.GetFirstChild<SheetViews>()?.GetFirstChild<SheetView>();
            if (sheetView is not null)
            {
                if (freezeRows > 0)
                {
                    sheetView.Pane = new Pane
                    {
                        VerticalSplit = freezeRows,
                        TopLeftCell = $"A{freezeRows + 1}",
                        ActivePane = PaneValues.BottomLeft,
                        State = PaneStateValues.Frozen
                    };
                }
                else
                {
                    sheetView.Pane?.Remove();
                }
            }

            Worksheet.Append(new AutoFilter { Reference = $"A{headerRow}:{GetColumnName(columnCount)}{lastRow}" });
        }

        private void TrackWidth(int columnIndex, string displayText)
        {
            while (Widths.Count <= columnIndex)
            {
                Widths.Add(10);
            }

            Widths[columnIndex] = Math.Max(Widths[columnIndex], displayText.Length);
        }
    }

    private readonly record struct CellSpec(string DisplayText, Func<string, Cell> Factory)
    {
        public Cell ToCell(string cellReference) => Factory(cellReference);

        public static CellSpec Text(string value, uint styleIndex) =>
            new(value, cellReference => new Cell
            {
                CellReference = cellReference,
                StyleIndex = styleIndex,
                DataType = CellValues.InlineString,
                InlineString = new InlineString(new Text(value ?? string.Empty))
            });

        public static CellSpec Number(double value, uint styleIndex) =>
            new(value.ToString("0.###", CultureInfo.InvariantCulture), cellReference => new Cell
            {
                CellReference = cellReference,
                StyleIndex = styleIndex,
                CellValue = new CellValue(value.ToString(CultureInfo.InvariantCulture))
            });

        public static CellSpec Number(int value, uint styleIndex) =>
            new(value.ToString(CultureInfo.InvariantCulture), cellReference => new Cell
            {
                CellReference = cellReference,
                StyleIndex = styleIndex,
                CellValue = new CellValue(value.ToString(CultureInfo.InvariantCulture))
            });

        public static CellSpec Date(DateTime value, uint styleIndex) =>
            new(value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture), cellReference => new Cell
            {
                CellReference = cellReference,
                StyleIndex = styleIndex,
                CellValue = new CellValue(value.ToOADate().ToString(CultureInfo.InvariantCulture))
            });

        public static CellSpec Blank(uint styleIndex) =>
            new(" ", cellReference => new Cell
            {
                CellReference = cellReference,
                StyleIndex = styleIndex,
                DataType = CellValues.InlineString,
                InlineString = new InlineString(new Text(" "))
            });
    }

    // private static C.Layout CreateManualLayout(double x, double y, double width, double height)
    // {
    //     return new C.Layout(
    //         new C.ManualLayout(
    //             new C.LayoutTarget { Val = C.LayoutTargetValues.Inner },
    //             new C.LeftMode { Val = C.LayoutModeValues.Edge },
    //             new C.TopMode { Val = C.LayoutModeValues.Edge },
    //             new C.WidthMode { Val = C.LayoutModeValues.Factor },
    //             new C.HeightMode { Val = C.LayoutModeValues.Factor },
    //             new C.Left { Val = x },
    //             new C.Top { Val = y },
    //             new C.Width { Val = width },
    //             new C.Height { Val = height }
    //         )
    //     );
    // }
    
    private static void AddDoughnutChart(
        WorksheetPart worksheetPart,
        string chartTitle,
        string seriesName,
        string categoryRange,
        string valuesRange,
        string[] colors,
        int fromColumn,
        int fromRow,
        int toColumn,
        int toRow)
    {
        var chartPart = AddChartPart(worksheetPart, fromColumn, fromRow, toColumn, toRow);
        var chartSpace = new C.ChartSpace(new C.EditingLanguage { Val = "ru-RU" });
        var chart = chartSpace.AppendChild(new C.Chart());
        chart.Append(CreateChartTitle(chartTitle));
        chart.Append(new C.AutoTitleDeleted { Val = false });

        var plotArea = chart.AppendChild(new C.PlotArea());
        plotArea.AppendChild(new C.Layout());

        var doughnutChart = plotArea.AppendChild(new C.DoughnutChart(new C.VaryColors { Val = true }));

        var series = new C.PieChartSeries(
            new C.Index { Val = 0U },
            new C.Order { Val = 0U },
            new C.SeriesText(new C.StringReference(new C.Formula($"\"{seriesName}\""))));

        for (uint index = 0; index < colors.Length; index++)
        {
            series.Append(new C.DataPoint(
                new C.Index { Val = index },
                new C.ChartShapeProperties(new A.SolidFill(new A.RgbColorModelHex { Val = colors[index] }))));
        }

        series.Append(new C.CategoryAxisData(new C.StringReference(new C.Formula(categoryRange))));
        series.Append(new C.Values(new C.NumberReference(new C.Formula(valuesRange))));
        doughnutChart.Append(series);
        doughnutChart.Append(new C.FirstSliceAngle { Val = 0 });
        doughnutChart.Append(new C.HoleSize { Val = 62 });

        chart.Append(new C.Legend(
            new C.LegendPosition { Val = C.LegendPositionValues.Right },
            new C.Overlay { Val = false }));
        chart.Append(new C.PlotVisibleOnly { Val = false });

        chartPart.ChartSpace = chartSpace;
        chartPart.ChartSpace.Save();
    }

    private static void AddBarChart(
        WorksheetPart worksheetPart,
        string chartTitle,
        string sheetName,
        string categoryRange,
        string valuesRange,
        string color,
        double maxYAxis,
        int fromColumn,
        int fromRow,
        int toColumn,
        int toRow)
    {
        var chartPart = AddChartPart(worksheetPart, fromColumn, fromRow, toColumn, toRow);
        var chartSpace = new C.ChartSpace(new C.EditingLanguage { Val = "ru-RU" });
        var chart = chartSpace.AppendChild(new C.Chart());
        chart.Append(CreateChartTitle(chartTitle));

        var plotArea = chart.AppendChild(new C.PlotArea());
        plotArea.AppendChild(new C.Layout());

        const uint categoryAxisId = 48650112U;
        const uint valueAxisId = 48672768U;

        var barChart = plotArea.AppendChild(new C.BarChart(
            new C.BarDirection { Val = C.BarDirectionValues.Column },
            new C.BarGrouping { Val = C.BarGroupingValues.Clustered },
            new C.VaryColors { Val = false }));

        barChart.AppendChild(new C.BarChartSeries(
            new C.Index { Val = 0U },
            new C.Order { Val = 0U },
            new C.SeriesText(new C.StringReference(new C.Formula($"'{sheetName}'!$D$2"))),
            new C.ChartShapeProperties(new A.SolidFill(new A.RgbColorModelHex { Val = color })),
            new C.CategoryAxisData(new C.StringReference(new C.Formula(categoryRange))),
            new C.Values(new C.NumberReference(new C.Formula(valuesRange)))));
        barChart.Append(new C.DataLabels(
            new C.ShowLegendKey { Val = false },
            new C.ShowValue { Val = true },
            new C.ShowCategoryName { Val = false },
            new C.ShowSeriesName { Val = false },
            new C.ShowPercent { Val = false }));
        barChart.Append(new C.AxisId { Val = categoryAxisId });
        barChart.Append(new C.AxisId { Val = valueAxisId });

        plotArea.Append(
            new C.CategoryAxis(
                new C.AxisId { Val = categoryAxisId },
                new C.Scaling(new C.Orientation { Val = C.OrientationValues.MinMax }),
                new C.Delete { Val = false },
                new C.AxisPosition { Val = C.AxisPositionValues.Bottom },
                new C.TickLabelPosition { Val = C.TickLabelPositionValues.NextTo },
                new C.CrossingAxis { Val = valueAxisId },
                new C.Crosses { Val = C.CrossesValues.AutoZero },
                new C.AutoLabeled { Val = true },
                new C.LabelAlignment { Val = C.LabelAlignmentValues.Center },
                new C.LabelOffset { Val = 100 }),
            new C.ValueAxis(
                new C.AxisId { Val = valueAxisId },
                new C.Scaling(
                    new C.Orientation { Val = C.OrientationValues.MinMax },
                    new C.MaxAxisValue { Val = maxYAxis },
                    new C.MinAxisValue { Val = 0D }),
                new C.Delete { Val = false },
                new C.AxisPosition { Val = C.AxisPositionValues.Left },
                new C.MajorGridlines(),
                new C.NumberingFormat { FormatCode = "0.0", SourceLinked = false },
                new C.TickLabelPosition { Val = C.TickLabelPositionValues.NextTo },
                new C.CrossingAxis { Val = categoryAxisId },
                new C.Crosses { Val = C.CrossesValues.AutoZero },
                new C.CrossBetween { Val = C.CrossBetweenValues.Between }));

        chart.Append(new C.PlotVisibleOnly { Val = true });

        chartPart.ChartSpace = chartSpace;
        chartPart.ChartSpace.Save();
    }

    private static void AddLineChart(
        WorksheetPart worksheetPart,
        string chartTitle,
        string sheetName,
        string categoryRange,
        IReadOnlyList<ChartSeries> seriesList,
        int fromColumn,
        int fromRow,
        int toColumn,
        int toRow)
    {
        var chartPart = AddChartPart(worksheetPart, fromColumn, fromRow, toColumn, toRow);
        var chartSpace = new C.ChartSpace(new C.EditingLanguage { Val = "ru-RU" });
        var chart = chartSpace.AppendChild(new C.Chart());
        chart.Append(CreateChartTitle(chartTitle));

        var plotArea = chart.AppendChild(new C.PlotArea());
        plotArea.AppendChild(new C.Layout());

        const uint categoryAxisId = 48650112U;
        const uint valueAxisId = 48672768U;

        var lineChart = plotArea.AppendChild(new C.LineChart(
            new C.Grouping { Val = C.GroupingValues.Standard },
            new C.VaryColors { Val = false }));

        for (uint index = 0; index < seriesList.Count; index++)
        {
            var series = seriesList[(int)index];
            lineChart.AppendChild(new C.LineChartSeries(
                new C.Index { Val = index },
                new C.Order { Val = index },
                new C.SeriesText(new C.StringReference(new C.Formula($"\"{series.Name}\""))),
                new C.ChartShapeProperties(new A.Outline(new A.SolidFill(new A.RgbColorModelHex { Val = series.Color })) { Width = 19050 }),
                new C.CategoryAxisData(new C.StringReference(new C.Formula(categoryRange))),
                new C.Values(new C.NumberReference(new C.Formula(series.ValuesRange)))));
        }

        lineChart.Append(new C.AxisId { Val = categoryAxisId });
        lineChart.Append(new C.AxisId { Val = valueAxisId });

        plotArea.Append(
            new C.CategoryAxis(
                new C.AxisId { Val = categoryAxisId },
                new C.Scaling(new C.Orientation { Val = C.OrientationValues.MinMax }),
                new C.Delete { Val = false },
                new C.AxisPosition { Val = C.AxisPositionValues.Bottom },
                new C.TickLabelPosition { Val = C.TickLabelPositionValues.NextTo },
                new C.CrossingAxis { Val = valueAxisId },
                new C.Crosses { Val = C.CrossesValues.AutoZero },
                new C.AutoLabeled { Val = true },
                new C.LabelAlignment { Val = C.LabelAlignmentValues.Center },
                new C.LabelOffset { Val = 100 }),
            new C.ValueAxis(
                new C.AxisId { Val = valueAxisId },
                new C.Scaling(new C.Orientation { Val = C.OrientationValues.MinMax }),
                new C.Delete { Val = false },
                new C.AxisPosition { Val = C.AxisPositionValues.Left },
                new C.MajorGridlines(),
                new C.NumberingFormat { FormatCode = "0.0", SourceLinked = false },
                new C.TickLabelPosition { Val = C.TickLabelPositionValues.NextTo },
                new C.CrossingAxis { Val = categoryAxisId },
                new C.Crosses { Val = C.CrossesValues.AutoZero },
                new C.CrossBetween { Val = C.CrossBetweenValues.Between }));

        chart.Append(new C.Legend(
            new C.LegendPosition { Val = C.LegendPositionValues.Right },
            new C.Overlay { Val = false }));
        chart.Append(new C.PlotVisibleOnly { Val = true });

        chartPart.ChartSpace = chartSpace;
        chartPart.ChartSpace.Save();
    }

    private static ChartPart AddChartPart(WorksheetPart worksheetPart, int fromColumn, int fromRow, int toColumn, int toRow)
    {
        var drawingsPart = worksheetPart.DrawingsPart ?? worksheetPart.AddNewPart<DrawingsPart>();
        drawingsPart.WorksheetDrawing ??= new Xdr.WorksheetDrawing();

        if (!worksheetPart.Worksheet.Elements<DocumentFormat.OpenXml.Spreadsheet.Drawing>().Any())
        {
            worksheetPart.Worksheet.Append(new DocumentFormat.OpenXml.Spreadsheet.Drawing { Id = worksheetPart.GetIdOfPart(drawingsPart) });
        }

        var chartPart = drawingsPart.AddNewPart<ChartPart>();
        var chartId = drawingsPart.GetIdOfPart(chartPart);

        var twoCellAnchor = new Xdr.TwoCellAnchor(
            new Xdr.FromMarker(
                new Xdr.ColumnId(fromColumn.ToString(CultureInfo.InvariantCulture)),
                new Xdr.ColumnOffset("0"),
                new Xdr.RowId(fromRow.ToString(CultureInfo.InvariantCulture)),
                new Xdr.RowOffset("0")),
            new Xdr.ToMarker(
                new Xdr.ColumnId(toColumn.ToString(CultureInfo.InvariantCulture)),
                new Xdr.ColumnOffset("0"),
                new Xdr.RowId(toRow.ToString(CultureInfo.InvariantCulture)),
                new Xdr.RowOffset("0")),
            new Xdr.GraphicFrame(
                new Xdr.NonVisualGraphicFrameProperties(
                    new Xdr.NonVisualDrawingProperties { Id = (UInt32Value)(uint)(drawingsPart.WorksheetDrawing.ChildElements.Count + 1), Name = "Chart" },
                    new Xdr.NonVisualGraphicFrameDrawingProperties()),
                new Xdr.Transform(new A.Offset { X = 0L, Y = 0L }, new A.Extents { Cx = 0L, Cy = 0L }),
                new A.Graphic(
                    new A.GraphicData(
                        new C.ChartReference { Id = chartId })
                    { Uri = "http://schemas.openxmlformats.org/drawingml/2006/chart" })),
            new Xdr.ClientData());

        drawingsPart.WorksheetDrawing.Append(twoCellAnchor);
        drawingsPart.WorksheetDrawing.Save();
        return chartPart;
    }

    // private static C.Title CreateChartTitle(string titleText)
    // {
    //     return new C.Title(
    //         new C.ChartText(
    //             new C.RichText(
    //                 new A.BodyProperties(),
    //                 new A.ListStyle(),
    //                 new A.Paragraph(
    //                     new A.Run(
    //                         new A.RunProperties { Language = "ru-RU" },
    //                         new A.Text(titleText))))),
    //         new C.Layout());
    // }
    
    private static C.Title CreateChartTitle(string titleText)
    {
        return new C.Title(
            new C.ChartText(
                new C.RichText(
                    new A.BodyProperties(),
                    new A.ListStyle(),
                    new A.Paragraph(
                        new A.Run(
                            new A.RunProperties { Language = "ru-RU" },
                            new A.Text(titleText))))),
            new C.Layout(),
            new C.Overlay { Val = false });
    }

    private static string BuildRangeFormula(string sheetName, string column, uint firstRow, uint lastRow)
    {
        var safeLastRow = Math.Max(firstRow, lastRow);
        return $"'{sheetName}'!${column}${firstRow}:${column}${safeLastRow}";
    }

    private static uint GetCardValueStyle(ValueBand band) =>
        band switch
        {
            ValueBand.Red => StyleCardValueRed,
            ValueBand.Orange => StyleCardValueOrange,
            ValueBand.Green => StyleCardValueGreen,
            _ => StyleCardValueNeutral
        };

    private static ValueBand GetUtilizationBand(double value) =>
        value < 30 ? ValueBand.Red : value < 60 ? ValueBand.Orange : ValueBand.Green;

    private static ValueBand GetConfidenceBand(double value) =>
        value < 60 ? ValueBand.Red : value < 80 ? ValueBand.Orange : ValueBand.Green;

    private static string GetColumnName(int columnNumber)
    {
        var dividend = columnNumber;
        var columnName = string.Empty;

        while (dividend > 0)
        {
            var modulo = (dividend - 1) % 26;
            columnName = Convert.ToChar(65 + modulo) + columnName;
            dividend = (dividend - modulo) / 26;
        }

        return columnName;
    }

    private readonly record struct ChartSeries(string Name, string ValuesRange, string Color);
    private enum ValueBand
    {
        Neutral,
        Red,
        Orange,
        Green
    }
}
