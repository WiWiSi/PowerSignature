using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using PowerSignature.Application.Interfaces;
using PowerSignature.Application.Models.Reports;

namespace PowerSignature.Application.Services.Reports;

public sealed class DocxReportGenerator : IReportGenerator
{
    private const string ColorTextPrimary = "0F172A";
    private const string ColorTextSecondary = "475569";
    private const string ColorTextMuted = "64748B";
    private const string ColorBorder = "E2E8F0";
    private const string ColorHeaderFill = "F1F5F9";
    private const string ColorBlue = "2F7AB5";
    private const string ColorOrange = "F59E0B";
    private const string ColorRed = "EF4444";
    private const string ColorBlueLight = "EFF6FF";
    private const string ColorOrangeLight = "FFF7ED";
    private const string ColorRedLight = "FEF2F2";

    private static readonly KeywordHighlight[] ProblemHighlights =
    [
        new("высокий простой", ColorOrange),
        new("потери связи", ColorRed),
        new("неопознанные циклы", ColorOrange),
        new("низкая загрузка", ColorRed),
        new("низкий confidence", ColorOrange)
    ];

    public ReportExportFormat Format => ReportExportFormat.Docx;

    public Task<ReportExportFile> GenerateAsync(ReportDocumentData report, CancellationToken ct)
    {
        if (report.ReportType != ReportType.EnterpriseAnalytics || report.EnterpriseAnalytics is null)
        {
            throw new NotImplementedException($"DOCX export for report type '{report.ReportType}' is not implemented.");
        }

        var analytics = report.EnterpriseAnalytics;
        var loadChart = ReportExportShared.RenderLoadChart(analytics);
        var timeStructureChart = ReportExportShared.RenderTimeStructureChart(analytics);
        var dynamicsChart = ReportExportShared.RenderDynamicsChart(analytics);
        var logoBytes = ReportExportShared.TryLoadHeaderLogo();
        var (loadChartTitle, loadChartSubtitle) = ReportExportShared.GetLoadChartTexts(analytics.GroupType);

        using var stream = new MemoryStream();
        using (var wordDocument = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document, true))
        {
            var mainPart = wordDocument.AddMainDocumentPart();
            mainPart.Document = new Document(new Body());
            var body = mainPart.Document.Body!;
            var footerPart = CreateFooterPart(mainPart, report.GeneratedAt);

            AppendHeader(body, mainPart, report, logoBytes);
            AppendParagraph(body, report.Title, ParagraphKind.Title);
            AppendParagraph(body, $"Период: {report.Request.DateFrom:dd.MM.yyyy HH:mm} - {report.Request.DateTo:dd.MM.yyyy HH:mm}");
            AppendParagraph(body, $"Дата формирования: {report.GeneratedAt:dd.MM.yyyy HH:mm}");
            AppendParagraph(body, $"Пользователь: {report.GeneratedBy.DisplayName}");

            AppendParagraph(body, "Применённые фильтры", ParagraphKind.Section);
            AppendFiltersTable(body, report.Filters);

            AppendParagraph(body, "Итоговая оценка периода", ParagraphKind.Section);
            AppendAssessmentBlock(body, analytics.PeriodAssessment);

            AppendParagraph(body, "Сводные показатели", ParagraphKind.Section);
            AppendSummaryCards(body, analytics);

            AppendParagraph(body, loadChartTitle, ParagraphKind.Section);
            AppendParagraph(body, loadChartSubtitle, ParagraphKind.BodySecondary);
            AppendImageOrFallback(body, mainPart, loadChart, "Load chart", 620, 216);

            AppendParagraph(body, "Структура времени", ParagraphKind.Section);
            AppendParagraph(body, "Распределение времени по работе, простою, отсутствию связи и зонам проверки.", ParagraphKind.BodySecondary);
            AppendImageOrFallback(body, mainPart, timeStructureChart, "Time structure chart", 420, 242);
            AppendTimeStructureTable(body, analytics);

            AppendParagraph(body, "Динамика загрузки", ParagraphKind.Section);
            AppendParagraph(body, "Изменение загрузки оборудования по дням отчётного периода.", ParagraphKind.BodySecondary);
            AppendImageOrFallback(body, mainPart, dynamicsChart, "Dynamics chart", 620, 202);

            AppendParagraph(body, "Сводная таблица по группам", ParagraphKind.Section);
            AppendAnalyticsSummaryTable(body, analytics);

            AppendParagraph(body, "Неопознанные циклы", ParagraphKind.Section);
            AppendUnknownCyclesTable(body, analytics);

            AppendParagraph(body, "Проблемные зоны", ParagraphKind.Section);
            AppendBulletList(body, analytics.ProblemZones, "Проблемные зоны для выбранного периода не выявлены.");

            AppendParagraph(body, "Краткие выводы", ParagraphKind.Section);
            AppendBulletList(body, analytics.Conclusions, "Выводы для выбранного периода отсутствуют.");

            body.AppendChild(new SectionProperties(
                new FooterReference { Type = HeaderFooterValues.Default, Id = mainPart.GetIdOfPart(footerPart) },
                new PageSize { Width = 11906U, Height = 16838U },
                new PageMargin { Top = 720, Right = 720U, Bottom = 720, Left = 720U, Header = 360U, Footer = 360U, Gutter = 0U }));
            mainPart.Document.Save();
        }

        return Task.FromResult(new ReportExportFile
        {
            FileName = ReportExportShared.BuildFileName(report.Request, "docx"),
            ContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            Content = stream.ToArray()
        });
    }

    private static void AppendHeader(Body body, MainDocumentPart mainPart, ReportDocumentData report, byte[]? logoBytes)
    {
        var table = CreateTable(borderless: true);
        var row = new TableRow();

        var leftCell = CreateCell();
        if (logoBytes is not null && logoBytes.Length > 0)
        {
            AppendImageOrFallback(leftCell, mainPart, logoBytes, "Header logo", 64, 48, appendFallback: false);
        }

        leftCell.Append(
            CreateParagraph("Power Signature", ParagraphKind.HeaderTitle),
            CreateParagraph(report.Title, ParagraphKind.BodySecondary));

        var rightCell = CreateCell(align: JustificationValues.Right);
        rightCell.Append(
            CreateParagraph("Система мониторинга", ParagraphKind.HeaderMeta, JustificationValues.Right),
            CreateParagraph("Формат: DOCX", ParagraphKind.BodySecondary, JustificationValues.Right));

        row.Append(leftCell, rightCell);
        table.Append(row);
        body.Append(table);
    }

    private static void AppendFiltersTable(Body body, IReadOnlyList<ReportFilterItem> filters)
    {
        if (filters.Count == 0)
        {
            AppendParagraph(body, "Фильтры не заданы.");
            return;
        }

        var table = CreateTable();
        foreach (var filter in filters)
        {
            table.Append(new TableRow(
                CreateCell(filter.Label, style: CellStyle.Label, shading: ColorBlueLight, color: "1D4ED8"),
                CreateCell(filter.Value)));
        }

        body.Append(table);
    }

    private static void AppendAssessmentBlock(Body body, string status)
    {
        var (fill, border, accent) = GetAssessmentPalette(status);
        var table = CreateTable(outerBorderColor: border, innerBorderColor: border);

        var headingCell = CreateCell(shading: fill);
        headingCell.Append(
            CreateParagraph("Итоговая оценка периода", ParagraphKind.CardLabel),
            CreateParagraph("Статус рассчитан на основе средней загрузки, времени без связи и доли неопознанных циклов.", ParagraphKind.Body));

        var valueCell = CreateCell(shading: fill, align: JustificationValues.Right);
        valueCell.Append(CreateParagraph(status, ParagraphKind.Status, JustificationValues.Right, accent));

        table.Append(new TableRow(headingCell, valueCell));
        body.Append(table);
    }

    private static void AppendSummaryCards(Body body, EnterpriseAnalyticsReportData analytics)
    {
        SummaryCard[] cards =
        [
            new("Средняя загрузка", $"{analytics.Summary.AvgUtilizationPercent:F1}%", "Средняя доля рабочего времени", GetUtilizationAccent(analytics.Summary.AvgUtilizationPercent), ColorRedLight),
            new("Общий простой", analytics.Summary.TotalIdleText, "Суммарное время простоя", analytics.Summary.TotalIdleSec >= 6 * 3600 ? ColorOrange : ColorTextPrimary, analytics.Summary.TotalIdleSec >= 6 * 3600 ? ColorOrangeLight : ColorHeaderFill),
            new("Производственные циклы", analytics.Summary.ProductionCyclesCount.ToString(), "Количество завершённых циклов", ColorTextPrimary, ColorHeaderFill),
            new("Неопознанные циклы", $"{analytics.Summary.UnknownCyclesPercent:F1}%", "Доля циклов без уверенного распознавания", GetUnknownAccent(analytics.Summary.UnknownCyclesPercent), ColorOrangeLight),
            new("Средняя достоверность", $"{analytics.Summary.AvgConfidencePercent:F1}%", "Средняя уверенность распознавания", GetConfidenceAccent(analytics.Summary.AvgConfidencePercent), ColorRedLight),
            new("Средний цикл", analytics.Summary.AvgCycleText, "Средняя длительность цикла", ColorTextPrimary, ColorHeaderFill)
        ];

        var table = CreateTable(borderless: true);
        for (var rowIndex = 0; rowIndex < cards.Length; rowIndex += 2)
        {
            table.Append(new TableRow(
                CreateSummaryCardCell(cards[rowIndex]),
                CreateSummaryCardCell(cards[rowIndex + 1])));
        }

        body.Append(table);
    }

    private static TableCell CreateSummaryCardCell(SummaryCard card)
    {
        var cell = CreateCell(shading: card.FillColor, borderColor: ColorBorder);
        cell.Append(
            CreateParagraph(card.Label, ParagraphKind.CardLabel, JustificationValues.Left, ColorTextSecondary),
            CreateParagraph(card.Value, ParagraphKind.CardValue, JustificationValues.Left, card.ValueColor),
            CreateParagraph(card.Hint, ParagraphKind.CardHint, JustificationValues.Left, ColorTextMuted));
        return cell;
    }

    private static void AppendTimeStructureTable(Body body, EnterpriseAnalyticsReportData analytics)
    {
        if (analytics.TimeStructure.Count == 0)
        {
            AppendParagraph(body, "Нет данных для расшифровки.");
            return;
        }

        var table = CreateTable();
        table.Append(new TableRow(
            CreateCell(" ", style: CellStyle.Header, align: JustificationValues.Center),
            CreateCell("Показатель", style: CellStyle.Header),
            CreateCell("Доля", style: CellStyle.Header, align: JustificationValues.Center),
            CreateCell("Длительность", style: CellStyle.Header, align: JustificationValues.Center)));

        foreach (var item in analytics.TimeStructure)
        {
            var color = ReportExportShared.GetTimeStructureColor(item.Name);
            table.Append(new TableRow(
                CreateMarkerCell(color),
                CreateCell(item.Name),
                CreateCell($"{item.Percent:F1}%", align: JustificationValues.Center, color: color),
                CreateCell(item.DurationSec > 0 ? item.DurationText : "-", align: JustificationValues.Center)));
        }

        body.Append(table);
    }

    private static void AppendAnalyticsSummaryTable(Body body, EnterpriseAnalyticsReportData analytics)
    {
        if (analytics.SummaryTable.Count == 0)
        {
            AppendParagraph(body, "Нет данных для построения сводной таблицы.");
            return;
        }

        var table = CreateTable();
        table.Append(new TableRow(
            CreateCell("Группа", style: CellStyle.Header),
            CreateCell("Станки", style: CellStyle.Header, align: JustificationValues.Center),
            CreateCell("Циклы", style: CellStyle.Header, align: JustificationValues.Center),
            CreateCell("Загрузка", style: CellStyle.Header, align: JustificationValues.Center),
            CreateCell("Простой", style: CellStyle.Header, align: JustificationValues.Center),
            CreateCell("Нет связи", style: CellStyle.Header, align: JustificationValues.Center),
            CreateCell("Confidence", style: CellStyle.Header, align: JustificationValues.Center)));

        foreach (var row in analytics.SummaryTable)
        {
            table.Append(new TableRow(
                CreateCell(row.Name),
                CreateCell(row.MachinesCount.ToString(), align: JustificationValues.Center),
                CreateCell(row.CyclesCount.ToString(), align: JustificationValues.Center),
                CreateAccentValueCell($"{row.UtilizationPercent:F1}%", GetUtilizationAccent(row.UtilizationPercent), GetUtilizationFill(row.UtilizationPercent)),
                CreateAccentValueCell(row.IdleTimeText, GetIdleAccent(row.IdleSec), GetIdleFill(row.IdleSec)),
                CreateAccentValueCell(row.OfflineTimeText, GetOfflineAccent(row.OfflineSec), GetOfflineFill(row.OfflineSec)),
                CreateAccentValueCell($"{row.ConfidencePercent:F1}%", GetConfidenceAccent(row.ConfidencePercent), GetConfidenceFill(row.ConfidencePercent))));
        }

        body.Append(table);
    }

    private static void AppendUnknownCyclesTable(Body body, EnterpriseAnalyticsReportData analytics)
    {
        if (analytics.UnknownCycles.Count == 0)
        {
            AppendParagraph(body, "Неопознанные циклы за выбранный период не обнаружены.");
            return;
        }

        var table = CreateTable();
        table.Append(new TableRow(
            CreateCell("Станок", style: CellStyle.Header),
            CreateCell("Цех / участок", style: CellStyle.Header),
            CreateCell("Время", style: CellStyle.Header, align: JustificationValues.Center),
            CreateCell("Длительность", style: CellStyle.Header, align: JustificationValues.Center),
            CreateCell("Confidence", style: CellStyle.Header, align: JustificationValues.Center)));

        foreach (var row in analytics.UnknownCycles.Take(12))
        {
            table.Append(new TableRow(
                CreateCell(row.Machine),
                CreateCell($"{row.Workshop}\n{row.Section}"),
                CreateCell(row.TimeText, align: JustificationValues.Center),
                CreateCell(row.DurationText, align: JustificationValues.Center),
                CreateAccentValueCell($"{row.ConfidencePercent:F1}%", GetConfidenceAccent(row.ConfidencePercent), GetConfidenceFill(row.ConfidencePercent))));
        }

        body.Append(table);
    }

    private static void AppendBulletList(Body body, IReadOnlyList<string> items, string emptyMessage)
    {
        if (items.Count == 0)
        {
            AppendParagraph(body, emptyMessage);
            return;
        }

        foreach (var item in items)
        {
            body.Append(CreateHighlightedBulletParagraph(item));
        }
    }

    private static FooterPart CreateFooterPart(MainDocumentPart mainPart, DateTimeOffset generatedAt)
    {
        var footerPart = mainPart.AddNewPart<FooterPart>();
        var table = CreateFooterTable();

        var leftCell = CreateCell();
        leftCell.Append(CreateParagraph($"Сформировано: {generatedAt:dd.MM.yyyy HH:mm}", ParagraphKind.Footer));

        var rightCell = CreateCell(align: JustificationValues.Right);
        rightCell.Append(CreatePageNumberParagraph());

        table.Append(new TableRow(leftCell, rightCell));

        footerPart.Footer = new Footer(table);

        footerPart.Footer.Save();
        return footerPart;
    }

    private static Table CreateFooterTable()
    {
        return new Table(
            new TableProperties(
                new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct },
                new TableBorders(
                    new TopBorder { Val = BorderValues.Single, Size = 4, Color = ColorBorder },
                    new BottomBorder { Val = BorderValues.None },
                    new LeftBorder { Val = BorderValues.None },
                    new RightBorder { Val = BorderValues.None },
                    new InsideHorizontalBorder { Val = BorderValues.None },
                    new InsideVerticalBorder { Val = BorderValues.None }),
                new TableCellMarginDefault(
                    new TopMargin { Width = "80", Type = TableWidthUnitValues.Dxa },
                    new BottomMargin { Width = "40", Type = TableWidthUnitValues.Dxa },
                    new TableCellLeftMargin { Width = 80, Type = TableWidthValues.Dxa },
                    new TableCellRightMargin { Width = 80, Type = TableWidthValues.Dxa })));
    }

    private static Paragraph CreatePageNumberParagraph()
    {
        return new Paragraph(
            new ParagraphProperties(new Justification { Val = JustificationValues.Right }),
            new Run(CreateRunProperties("18", color: ColorTextMuted), CreateText("Стр. ")),
            CreateFieldRun("PAGE"),
            new Run(CreateRunProperties("18", color: ColorTextMuted), CreateText(" / ")),
            CreateFieldRun("NUMPAGES"));
    }

    private static Run CreateFieldRun(string fieldName)
    {
        return new Run(
            new RunProperties(new FontSize { Val = "18" }, new Color { Val = ColorTextMuted }),
            new FieldChar { FieldCharType = FieldCharValues.Begin },
            new FieldCode($" {fieldName} "),
            new FieldChar { FieldCharType = FieldCharValues.Separate },
            new Text("1"),
            new FieldChar { FieldCharType = FieldCharValues.End });
    }

    private static Paragraph CreateHighlightedBulletParagraph(string text)
    {
        var paragraph = new Paragraph(
            new ParagraphProperties(
                new SpacingBetweenLines { After = "90" },
                new Justification { Val = JustificationValues.Left }));

        paragraph.Append(new Run(CreateRunProperties("20", color: ColorBlue), CreateText("• ")));

        foreach (var segment in SplitByKeywords(text, ProblemHighlights))
        {
            paragraph.Append(new Run(
                CreateRunProperties("20", bold: segment.Highlighted, color: segment.Color ?? ColorTextPrimary),
                CreateText(segment.Text)));
        }

        return paragraph;
    }

    private static void AppendImageOrFallback(Body body, MainDocumentPart mainPart, byte[]? imageBytes, string imageName, long widthPx, long heightPx) =>
        AppendImageOrFallback(body, mainPart, imageBytes, imageName, widthPx, heightPx, appendFallback: true);

    private static void AppendImageOrFallback(OpenXmlCompositeElement parent, MainDocumentPart mainPart, byte[]? imageBytes, string imageName, long widthPx, long heightPx, bool appendFallback)
    {
        if (imageBytes is null || imageBytes.Length == 0)
        {
            if (appendFallback)
            {
                parent.Append(CreateParagraph("Нет данных для построения графика", ParagraphKind.BodySecondary));
            }

            return;
        }

        var imagePart = mainPart.AddImagePart(ImagePartType.Png);
        using var imageStream = new MemoryStream(imageBytes);
        imagePart.FeedData(imageStream);

        var relationshipId = mainPart.GetIdOfPart(imagePart);
        parent.Append(new Paragraph(
            new ParagraphProperties(new SpacingBetweenLines { After = "160" }),
            new Run(ReportExportShared.CreateImageDrawing(relationshipId, widthPx, heightPx, imageName))));
    }

    private static void AppendParagraph(Body body, string text, ParagraphKind kind = ParagraphKind.Body) =>
        body.Append(CreateParagraph(text, kind));

    private static Paragraph CreateParagraph(string text, ParagraphKind kind) =>
        CreateParagraph(text, kind, JustificationValues.Left);

    private static Paragraph CreateParagraph(string text, ParagraphKind kind, JustificationValues justification, string? colorOverride = null)
    {
        var properties = kind switch
        {
            ParagraphKind.Title => new ParagraphProperties(new SpacingBetweenLines { Before = "160", After = "120" }, new Justification { Val = justification }),
            ParagraphKind.Section => new ParagraphProperties(new SpacingBetweenLines { Before = "220", After = "100" }, new Justification { Val = justification }),
            ParagraphKind.Subsection => new ParagraphProperties(new SpacingBetweenLines { Before = "120", After = "80" }, new Justification { Val = justification }),
            ParagraphKind.HeaderTitle => new ParagraphProperties(new SpacingBetweenLines { After = "40" }, new Justification { Val = justification }),
            ParagraphKind.HeaderMeta => new ParagraphProperties(new SpacingBetweenLines { After = "20" }, new Justification { Val = justification }),
            ParagraphKind.CardLabel => new ParagraphProperties(new SpacingBetweenLines { After = "30" }, new Justification { Val = justification }),
            ParagraphKind.CardValue => new ParagraphProperties(new SpacingBetweenLines { After = "30" }, new Justification { Val = justification }),
            ParagraphKind.CardHint => new ParagraphProperties(new SpacingBetweenLines { After = "0" }, new Justification { Val = justification }),
            ParagraphKind.Status => new ParagraphProperties(new SpacingBetweenLines { After = "0" }, new Justification { Val = justification }),
            ParagraphKind.Footer => new ParagraphProperties(new SpacingBetweenLines { Before = "240", After = "0" }, new Justification { Val = justification }),
            _ => new ParagraphProperties(new SpacingBetweenLines { After = kind == ParagraphKind.BodySecondary ? "80" : "120" }, new Justification { Val = justification })
        };

        var (fontSize, bold, defaultColor) = kind switch
        {
            ParagraphKind.Title => ("30", true, ColorTextPrimary),
            ParagraphKind.Section => ("24", true, ColorTextPrimary),
            ParagraphKind.Subsection => ("21", true, ColorTextPrimary),
            ParagraphKind.HeaderTitle => ("28", true, ColorTextPrimary),
            ParagraphKind.HeaderMeta => ("20", true, ColorBlue),
            ParagraphKind.CardLabel => ("17", true, ColorTextSecondary),
            ParagraphKind.CardValue => ("28", true, ColorTextPrimary),
            ParagraphKind.CardHint => ("16", false, ColorTextMuted),
            ParagraphKind.Status => ("24", true, ColorRed),
            ParagraphKind.TableHeader => ("18", true, ColorTextPrimary),
            ParagraphKind.TableBody => ("18", false, ColorTextPrimary),
            ParagraphKind.Footer => ("18", false, ColorTextMuted),
            ParagraphKind.BodySecondary => ("18", false, ColorTextMuted),
            _ => ("20", false, ColorTextPrimary)
        };

        return new Paragraph(properties, new Run(CreateRunProperties(fontSize, bold, colorOverride ?? defaultColor), CreateText(text)));
    }

    private static Table CreateTable(bool borderless = false, string outerBorderColor = ColorBorder, string? innerBorderColor = null)
    {
        innerBorderColor ??= outerBorderColor;

        return new Table(
            new TableProperties(
                new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct },
                new TableBorders(
                    CreateBorder(BorderSide.Top, borderless, outerBorderColor),
                    CreateBorder(BorderSide.Bottom, borderless, outerBorderColor),
                    CreateBorder(BorderSide.Left, borderless, outerBorderColor),
                    CreateBorder(BorderSide.Right, borderless, outerBorderColor),
                    CreateBorder(BorderSide.InsideHorizontal, borderless, innerBorderColor),
                    CreateBorder(BorderSide.InsideVertical, borderless, innerBorderColor)),
                new TableCellMarginDefault(
                    new TopMargin { Width = "80", Type = TableWidthUnitValues.Dxa },
                    new BottomMargin { Width = "80", Type = TableWidthUnitValues.Dxa },
                    new TableCellLeftMargin { Width = 80, Type = TableWidthValues.Dxa },
                    new TableCellRightMargin { Width = 80, Type = TableWidthValues.Dxa })));
    }

    private static OpenXmlElement CreateBorder(BorderSide side, bool borderless, string color)
    {
        if (borderless)
        {
            return side switch
            {
                BorderSide.Top => new TopBorder { Val = BorderValues.None },
                BorderSide.Bottom => new BottomBorder { Val = BorderValues.None },
                BorderSide.Left => new LeftBorder { Val = BorderValues.None },
                BorderSide.Right => new RightBorder { Val = BorderValues.None },
                BorderSide.InsideHorizontal => new InsideHorizontalBorder { Val = BorderValues.None },
                _ => new InsideVerticalBorder { Val = BorderValues.None }
            };
        }

        return side switch
        {
            BorderSide.Top => new TopBorder { Val = BorderValues.Single, Size = 4, Color = color },
            BorderSide.Bottom => new BottomBorder { Val = BorderValues.Single, Size = 4, Color = color },
            BorderSide.Left => new LeftBorder { Val = BorderValues.Single, Size = 4, Color = color },
            BorderSide.Right => new RightBorder { Val = BorderValues.Single, Size = 4, Color = color },
            BorderSide.InsideHorizontal => new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4, Color = color },
            _ => new InsideVerticalBorder { Val = BorderValues.Single, Size = 4, Color = color }
        };
    }

    private static TableCell CreateCell(
        string? text = null,
        bool bold = false,
        JustificationValues? align = null,
        string? color = null,
        string? shading = null,
        string? borderColor = null,
        CellStyle style = CellStyle.Body)
    {
        var cell = new TableCell();
        var properties = new TableCellProperties();

        if (!string.IsNullOrWhiteSpace(shading))
        {
            properties.Append(new Shading { Val = ShadingPatternValues.Clear, Fill = shading });
        }

        if (!string.IsNullOrWhiteSpace(borderColor))
        {
            properties.Append(new TableCellBorders(
                new TopBorder { Val = BorderValues.Single, Size = 4, Color = borderColor },
                new BottomBorder { Val = BorderValues.Single, Size = 4, Color = borderColor },
                new LeftBorder { Val = BorderValues.Single, Size = 4, Color = borderColor },
                new RightBorder { Val = BorderValues.Single, Size = 4, Color = borderColor }));
        }

        properties.Append(new TableCellVerticalAlignment { Val = TableVerticalAlignmentValues.Center });
        cell.Append(properties);

        if (text is not null)
        {
            var paragraphKind = style == CellStyle.Header ? ParagraphKind.TableHeader : ParagraphKind.TableBody;
            cell.Append(new Paragraph(
                new ParagraphProperties(
                    new SpacingBetweenLines { After = "30" },
                    new Justification { Val = align ?? JustificationValues.Left }),
                new Run(CreateRunProperties("18", bold || style != CellStyle.Body, color ?? ColorTextPrimary), CreateText(text))));
        }

        return cell;
    }

    private static TableCell CreateMarkerCell(string color)
    {
        var cell = CreateCell();
        cell.Append(new Paragraph(
            new ParagraphProperties(new Justification { Val = JustificationValues.Center }),
            new Run(CreateRunProperties("22", color: color), CreateText("■"))));
        return cell;
    }

    private static TableCell CreateAccentValueCell(string text, string accentColor, string? fillColor = null) =>
        CreateCell(text, bold: true, align: JustificationValues.Center, color: accentColor, shading: fillColor);

    private static (string Fill, string Border, string Accent) GetAssessmentPalette(string status)
    {
        return status switch
        {
            "Критично" => (ColorRedLight, "FCA5A5", "991B1B"),
            "Требуется внимание" => ("FEF3C7", "FCD34D", "92400E"),
            _ => ("DCFCE7", "86EFAC", "166534")
        };
    }

    private static string GetUtilizationAccent(double value) => value < 45 ? ColorRed : value < 65 ? ColorOrange : ColorBlue;
    private static string? GetUtilizationFill(double value) => value < 45 ? ColorRedLight : value < 65 ? ColorOrangeLight : null;
    private static string GetIdleAccent(int valueSec) => valueSec >= 8 * 3600 ? ColorRed : valueSec >= 4 * 3600 ? ColorOrange : ColorTextPrimary;
    private static string? GetIdleFill(int valueSec) => valueSec >= 8 * 3600 ? ColorRedLight : valueSec >= 4 * 3600 ? ColorOrangeLight : null;
    private static string GetOfflineAccent(int valueSec) => valueSec >= 2 * 3600 ? ColorRed : valueSec > 0 ? ColorOrange : ColorTextPrimary;
    private static string? GetOfflineFill(int valueSec) => valueSec >= 2 * 3600 ? ColorRedLight : valueSec > 0 ? ColorOrangeLight : null;
    private static string GetUnknownAccent(double value) => value >= 15 ? ColorRed : value >= 7 ? ColorOrange : ColorTextPrimary;
    private static string GetConfidenceAccent(double value) => value < 70 ? ColorRed : value < 85 ? ColorOrange : ColorTextPrimary;
    private static string? GetConfidenceFill(double value) => value < 70 ? ColorRedLight : value < 85 ? ColorOrangeLight : null;

    private static IEnumerable<HighlightedSegment> SplitByKeywords(string text, IReadOnlyList<KeywordHighlight> highlights)
    {
        var remaining = text;
        while (remaining.Length > 0)
        {
            var match = highlights
                .Select(highlight => new
                {
                    Highlight = highlight,
                    Index = remaining.IndexOf(highlight.Phrase, StringComparison.OrdinalIgnoreCase)
                })
                .Where(x => x.Index >= 0)
                .OrderBy(x => x.Index)
                .ThenByDescending(x => x.Highlight.Phrase.Length)
                .FirstOrDefault();

            if (match is null)
            {
                yield return new HighlightedSegment(remaining, false, null);
                yield break;
            }

            if (match.Index > 0)
            {
                yield return new HighlightedSegment(remaining[..match.Index], false, null);
            }

            yield return new HighlightedSegment(remaining.Substring(match.Index, match.Highlight.Phrase.Length), true, match.Highlight.Color);
            remaining = remaining[(match.Index + match.Highlight.Phrase.Length)..];
        }
    }

    private static RunProperties CreateRunProperties(string fontSize, bool bold = false, string? color = null)
    {
        var properties = new RunProperties(new FontSize { Val = fontSize });
        if (bold)
        {
            properties.Append(new Bold());
        }

        if (!string.IsNullOrWhiteSpace(color))
        {
            properties.Append(new Color { Val = color });
        }

        return properties;
    }

    private static Text CreateText(string text) => new(text) { Space = SpaceProcessingModeValues.Preserve };

    private readonly record struct SummaryCard(string Label, string Value, string Hint, string ValueColor, string FillColor);
    private readonly record struct KeywordHighlight(string Phrase, string Color);
    private readonly record struct HighlightedSegment(string Text, bool Highlighted, string? Color);

    private enum ParagraphKind
    {
        Body,
        BodySecondary,
        Title,
        Section,
        Subsection,
        HeaderTitle,
        HeaderMeta,
        CardLabel,
        CardValue,
        CardHint,
        Status,
        TableHeader,
        TableBody,
        Footer
    }

    private enum CellStyle
    {
        Body,
        Header,
        Label
    }

    private enum BorderSide
    {
        Top,
        Bottom,
        Left,
        Right,
        InsideHorizontal,
        InsideVertical
    }
}
