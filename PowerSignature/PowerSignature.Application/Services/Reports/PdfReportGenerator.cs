using QuestPDF.Elements;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using PowerSignature.Application.Interfaces;
using PowerSignature.Application.Models.Reports;

namespace PowerSignature.Application.Services.Reports;

public sealed class PdfReportGenerator : IReportGenerator
{
    public ReportExportFormat Format => ReportExportFormat.Pdf;

    public Task<ReportExportFile> GenerateAsync(ReportDocumentData report, CancellationToken ct)
    {
        if (report.ReportType != ReportType.EnterpriseAnalytics || report.EnterpriseAnalytics is null)
        {
            throw new NotImplementedException($"PDF export for report type '{report.ReportType}' is not implemented.");
        }

        var analytics = report.EnterpriseAnalytics;
        var loadChart = ReportExportShared.RenderLoadChart(analytics);
        var timeStructureChart = ReportExportShared.RenderTimeStructureChart(analytics);
        var dynamicsChart = ReportExportShared.RenderDynamicsChart(analytics);
        var logoBytes = ReportExportShared.TryLoadHeaderLogo();
        var (loadChartTitle, loadChartSubtitle) = ReportExportShared.GetLoadChartTexts(analytics.GroupType);

        var content = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontSize(9.5f).FontColor("#1F2937"));

                page.Header().Element(x => ComposeHeader(x, report, logoBytes));
                page.Content().Column(column =>
                {
                    column.Spacing(14);

                    column.Item().Element(x => ComposeTitleCard(x, report));
                    column.Item().ShowEntire().Element(x => ComposeAssessmentBadge(x, analytics));
                    column.Item().Element(x => ComposeSummaryCards(x, analytics));
                    column.Item().ShowEntire().Element(x => ComposeChartSection(
                        x,
                        loadChartTitle,
                        loadChartSubtitle,
                        loadChart,
                        minHeight: 220));

                    column.Item().PageBreak();
                    column.Item().ShowEntire().Element(x => ComposeTimeStructureSection(x, analytics, timeStructureChart));
                    column.Item().ShowEntire().Element(x => ComposeChartSection(
                        x,
                        "Динамика загрузки",
                        "Изменение загрузки оборудования по дням отчётного периода.",
                        dynamicsChart,
                        minHeight: 220));

                    column.Item().PageBreak();
                    column.Item().ShowEntire().Element(x => ComposeSummaryTable(x, analytics));
                    column.Item().ShowEntire().Element(x => ComposeUnknownCyclesTable(x, analytics));
                    column.Item().ShowEntire().Element(x => ComposeProblemZones(x, analytics));
                    column.Item().ShowEntire().Element(x => ComposeConclusions(x, analytics.Conclusions));
                });
                page.Footer().Element(x => ComposeFooter(x, report.GeneratedAt));
            });
        }).GeneratePdf();

        return Task.FromResult(new ReportExportFile
        {
            FileName = ReportExportShared.BuildFileName(report.Request, "pdf"),
            ContentType = "application/pdf",
            Content = content
        });
    }

    private static void ComposeHeader(IContainer container, ReportDocumentData report, byte[]? logoBytes)
    {
        container.PaddingBottom(10).Row(row =>
        {
            row.RelativeItem().Row(innerRow =>
            {
                innerRow.Spacing(8);

                if (logoBytes is not null && logoBytes.Length > 0)
                {
                    innerRow.ConstantItem(34).Height(28).AlignMiddle().Element(x => x.Image(logoBytes).FitArea());
                }

                innerRow.RelativeItem().Column(column =>
                {
                    column.Item().Text("Power Signature").FontSize(17).SemiBold().FontColor("#0F172A");
                    column.Item().Text(report.Title).FontSize(10).FontColor("#475569");
                });
            });

            row.ConstantItem(120).AlignRight().Column(column =>
            {
                column.Item().AlignRight().Text("Система мониторинга").FontSize(9).SemiBold().FontColor("#2563EB");
                column.Item().AlignRight().Text("Формат: PDF").FontSize(8.5f).FontColor("#64748B");
            });
        });
    }

    private static void ComposeFooter(IContainer container, DateTimeOffset generatedAt)
    {
        container.PaddingTop(8).BorderTop(1).BorderColor("#E2E8F0").Row(row =>
        {
            row.RelativeItem().Text($"Сформировано: {generatedAt:dd.MM.yyyy HH:mm}").FontSize(8.5f).FontColor("#64748B");
            row.ConstantItem(90).AlignRight().Text(text =>
            {
                text.DefaultTextStyle(x => x.FontSize(8.5f).FontColor("#64748B"));
                text.Span("Стр. ");
                text.CurrentPageNumber();
                text.Span(" / ");
                text.TotalPages();
            });
        });
    }

    private static void ComposeTitleCard(IContainer container, ReportDocumentData report)
    {
        container.Element(SectionCard).Column(column =>
        {
            column.Spacing(8);
            column.Item().Text(report.Title).FontSize(18).SemiBold().FontColor("#0F172A");
            column.Item().Text($"Период: {report.Request.DateFrom:dd.MM.yyyy HH:mm} - {report.Request.DateTo:dd.MM.yyyy HH:mm}").FontSize(10);
            column.Item().Text($"Дата формирования: {report.GeneratedAt:dd.MM.yyyy HH:mm}").FontSize(10);
            column.Item().Text($"Пользователь: {report.GeneratedBy.DisplayName}").FontSize(10);

            column.Item().PaddingTop(2).Text("Применённые фильтры").FontSize(11).SemiBold().FontColor("#1E3A8A");
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                });

                foreach (var filter in report.Filters)
                {
                    table.Cell().PaddingRight(8).Element(FilterCard).Column(inner =>
                    {
                        inner.Spacing(2);
                        inner.Item().Text(filter.Label).FontSize(8).SemiBold().FontColor("#1D4ED8");
                        inner.Item().Text(filter.Value).FontSize(8.8f).FontColor("#0F172A");
                    });
                }
            });
        });
    }

    private static void ComposeAssessmentBadge(IContainer container, EnterpriseAnalyticsReportData analytics)
    {
        var (background, border, text) = analytics.PeriodAssessment switch
        {
            "Критично" => ("#FEE2E2", "#FCA5A5", "#991B1B"),
            "Требуется внимание" => ("#FEF3C7", "#FCD34D", "#92400E"),
            _ => ("#DCFCE7", "#86EFAC", "#166534")
        };

        container.Border(1)
            .BorderColor(border)
            .Background(background)
            .Padding(12)
            .Row(row =>
            {
                row.RelativeItem().Column(column =>
                {
                    column.Spacing(2);
                    column.Item().Text("Итоговая оценка периода").FontSize(10).SemiBold().FontColor("#0F172A");
                    column.Item().Text("Статус рассчитан на основе средней загрузки, времени без связи и доли неопознанных циклов.")
                        .FontSize(8.5f)
                        .FontColor("#475569");
                });

                row.ConstantItem(170).AlignRight().AlignMiddle().Text(analytics.PeriodAssessment)
                    .FontSize(12)
                    .SemiBold()
                    .FontColor(text);
            });
    }

    private static void ComposeSummaryCards(IContainer container, EnterpriseAnalyticsReportData analytics)
    {
        var cards = new (string Label, string Value, string Hint)[]
        {
            ("Средняя загрузка", $"{analytics.Summary.AvgUtilizationPercent:F1}%", "Средняя доля рабочего времени"),
            ("Общий простой", analytics.Summary.TotalIdleText, "Суммарное время простоя"),
            ("Производственные циклы", analytics.Summary.ProductionCyclesCount.ToString(), "Количество завершённых циклов"),
            ("Неопознанные циклы", $"{analytics.Summary.UnknownCyclesPercent:F1}%", "Доля циклов без уверенного распознавания"),
            ("Средняя достоверность", $"{analytics.Summary.AvgConfidencePercent:F1}%", "Средняя уверенность распознавания"),
            ("Средний цикл", analytics.Summary.AvgCycleText, "Средняя длительность цикла")
        };

        container.Column(column =>
        {
            column.Spacing(8);
            column.Item().Text("Сводные показатели").FontSize(13).SemiBold().FontColor("#0F172A");
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                });

                foreach (var card in cards)
                {
                    table.Cell().PaddingRight(8).PaddingBottom(8).Element(SectionCard).Column(inner =>
                    {
                        inner.Spacing(3);
                        inner.Item().Text(card.Label).FontSize(8.5f).SemiBold().FontColor("#475569");
                        inner.Item().Text(card.Value).FontSize(15).SemiBold().FontColor("#0F172A");
                        inner.Item().Text(card.Hint).FontSize(7.8f).FontColor("#64748B");
                    });
                }
            });
        });
    }

    private static void ComposeChartSection(IContainer container, string title, string subtitle, byte[]? imageBytes, float minHeight)
    {
        container.Element(SectionCard).Column(column =>
        {
            column.Spacing(8);
            column.Item().Text(title).FontSize(12).SemiBold().FontColor("#0F172A");
            column.Item().Text(subtitle).FontSize(8.5f).FontColor("#64748B");
            column.Item().Element(chart => ComposeChartImage(chart, imageBytes, minHeight));
        });
    }

    private static void ComposeTimeStructureSection(IContainer container, EnterpriseAnalyticsReportData analytics, byte[]? imageBytes)
    {
        container.Element(SectionCard).Column(column =>
        {
            column.Spacing(8);
            column.Item().Text("Структура времени").FontSize(12).SemiBold().FontColor("#0F172A");
            column.Item().Text("Распределение времени по работе, простою, отсутствию связи и зонам проверки.")
                .FontSize(8.5f)
                .FontColor("#64748B");
            column.Item().Row(row =>
            {
                row.Spacing(14);
                row.RelativeItem(1.45f).AlignLeft().Element(chart => ComposeChartImage(chart, imageBytes, 235));
                row.RelativeItem(1.15f).Element(x => ComposeTimeStructureLegend(x, analytics));
            });
        });
    }

    private static void ComposeTimeStructureLegend(IContainer container, EnterpriseAnalyticsReportData analytics)
    {
        container.Border(1).BorderColor("#E2E8F0").Background("#F8FAFC").Padding(10).Column(column =>
        {
            column.Spacing(6);
            column.Item().Text("Расшифровка").FontSize(10).SemiBold().FontColor("#0F172A");

            if (analytics.TimeStructure.Count == 0)
            {
                column.Item().Text("Нет данных для расшифровки.").FontSize(8.5f).FontColor("#64748B");
                return;
            }

            foreach (var item in analytics.TimeStructure)
            {
                var details = item.DurationSec > 0
                    ? $"{item.Percent:F1}% / {item.DurationText}"
                    : $"{item.Percent:F1}%";

                column.Item().Row(row =>
                {
                    row.ConstantItem(12).AlignMiddle().Element(x => x
                        .Background(GetTimeStructureColor(item.Name))
                        .Border(1)
                        .BorderColor("#CBD5E1")
                        .MinHeight(12));
                    row.ConstantItem(8);
                    row.ConstantItem(88).Text(item.Name).FontSize(8.5f).FontColor("#334155");
                    row.RelativeItem().AlignRight().Text(details).FontSize(8.5f).SemiBold().FontColor("#0F172A");
                });
            }
        });
    }

    private static void ComposeSummaryTable(IContainer container, EnterpriseAnalyticsReportData analytics)
    {
        container.Column(column =>
        {
            column.Spacing(8);
            column.Item().Text("Сводная таблица по группам").FontSize(13).SemiBold().FontColor("#0F172A");
            column.Item().Element(SectionCard).Element(card =>
            {
                if (analytics.SummaryTable.Count == 0)
                {
                    card.Padding(4).Text("Нет данных для построения сводной таблицы.").FontSize(9).FontColor("#64748B");
                    return;
                }

                card.Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(2.4f);
                        columns.RelativeColumn(0.65f);
                        columns.RelativeColumn(0.7f);
                        columns.RelativeColumn(0.85f);
                        columns.RelativeColumn(0.95f);
                        columns.RelativeColumn(0.95f);
                        columns.RelativeColumn(0.75f);
                    });

                    AddTableHeaderCell(table, "Группа");
                    AddTableHeaderCell(table, "Станки", CellAlignment.Center);
                    AddTableHeaderCell(table, "Циклы", CellAlignment.Center);
                    AddTableHeaderCell(table, "Загрузка", CellAlignment.Right);
                    AddTableHeaderCell(table, "Простой", CellAlignment.Right);
                    AddTableHeaderCell(table, "Нет связи", CellAlignment.Right);
                    AddTableHeaderCell(table, "Confidence", CellAlignment.Right);

                    foreach (var row in analytics.SummaryTable)
                    {
                        AddTableCell(table, row.Name);
                        AddTableCell(table, row.MachinesCount.ToString(), CellAlignment.Center);
                        AddTableCell(table, row.CyclesCount.ToString(), CellAlignment.Center);
                        AddTableCell(table, $"{row.UtilizationPercent:F1}%", CellAlignment.Right);
                        AddTableCell(table, row.IdleTimeText, CellAlignment.Right);
                        AddTableCell(table, row.OfflineTimeText, CellAlignment.Right);
                        AddTableCell(table, $"{row.ConfidencePercent:F1}%", CellAlignment.Right);
                    }
                });
            });
        });
    }

    private static void ComposeUnknownCyclesTable(IContainer container, EnterpriseAnalyticsReportData analytics)
    {
        container.Column(column =>
        {
            column.Spacing(8);
            column.Item().Text("Неопознанные циклы").FontSize(13).SemiBold().FontColor("#0F172A");
            column.Item().Element(SectionCard).Element(card =>
            {
                if (analytics.UnknownCycles.Count == 0)
                {
                    card.Padding(4).Text("Неопознанные циклы за выбранный период не обнаружены.").FontSize(9).FontColor("#64748B");
                    return;
                }

                card.Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(1.2f);
                        columns.RelativeColumn(1.65f);
                        columns.RelativeColumn(1.0f);
                        columns.RelativeColumn(0.75f);
                        columns.RelativeColumn(0.6f);
                    });

                    AddTableHeaderCell(table, "Станок");
                    AddTableHeaderCell(table, "Цех / участок");
                    AddTableHeaderCell(table, "Время", CellAlignment.Center);
                    AddTableHeaderCell(table, "Длительность", CellAlignment.Right);
                    AddTableHeaderCell(table, "Confidence", CellAlignment.Right);

                    foreach (var row in analytics.UnknownCycles.Take(12))
                    {
                        AddTableCell(table, row.Machine);
                        AddTableCell(table, $"{row.Workshop}\n{row.Section}");
                        AddTableCell(table, row.TimeText, CellAlignment.Center);
                        AddTableCell(table, row.DurationText, CellAlignment.Right);
                        AddTableCell(table, $"{row.ConfidencePercent:F1}%", CellAlignment.Right);
                    }
                });
            });
        });
    }

    private static void ComposeProblemZones(IContainer container, EnterpriseAnalyticsReportData analytics)
    {
        container.Column(column =>
        {
            column.Spacing(8);
            column.Item().Text("Проблемные зоны").FontSize(13).SemiBold().FontColor("#0F172A");
            column.Item().Border(1).BorderColor("#FCD34D").Background("#FFFBEB").Padding(12).Column(inner =>
            {
                inner.Spacing(6);
                foreach (var problem in analytics.ProblemZones)
                {
                    inner.Item().Row(row =>
                    {
                        row.ConstantItem(10).AlignTop().Text("•").FontColor("#B45309");
                        row.RelativeItem().Text(problem).FontSize(9).FontColor("#78350F");
                    });
                }
            });
        });
    }

    private static void ComposeConclusions(IContainer container, IReadOnlyList<string> conclusions)
    {
        container.Column(column =>
        {
            column.Spacing(8);
            column.Item().Text("Краткие выводы").FontSize(13).SemiBold().FontColor("#0F172A");
            column.Item().Element(SectionCard).Column(inner =>
            {
                inner.Spacing(6);

                if (conclusions.Count == 0)
                {
                    inner.Item().Text("Выводы для выбранного периода отсутствуют.").FontSize(9).FontColor("#64748B");
                    return;
                }

                foreach (var conclusion in conclusions)
                {
                    inner.Item().Row(row =>
                    {
                        row.ConstantItem(10).AlignTop().Text("•").FontColor("#2563EB");
                        row.RelativeItem().Text(conclusion).FontSize(9);
                    });
                }
            });
        });
    }

    private static void ComposeChartImage(IContainer container, byte[]? imageBytes, float minHeight)
    {
        if (imageBytes is null || imageBytes.Length == 0)
        {
            container.Border(1)
                .BorderColor("#CBD5E1")
                .Background("#F8FAFC")
                .MinHeight(minHeight)
                .AlignMiddle()
                .AlignCenter()
                .Text("Нет данных для построения графика")
                .FontSize(10)
                .FontColor("#64748B");
            return;
        }

        container.PaddingTop(2).Image(imageBytes).FitWidth();
    }

    private static string GetTimeStructureColor(string name)
    {
        if (name.Contains("работ", StringComparison.OrdinalIgnoreCase))
        {
            return "#2F7AB5";
        }

        if (name.Contains("прост", StringComparison.OrdinalIgnoreCase))
        {
            return "#F59E0B";
        }

        if (name.Contains("связ", StringComparison.OrdinalIgnoreCase))
        {
            return "#22C55E";
        }

        return "#EF4444";
    }

    private static IContainer SectionCard(IContainer container) =>
        container.Border(1).BorderColor("#E2E8F0").Background("#FFFFFF").Padding(12);

    private static IContainer FilterCard(IContainer container) =>
        container.Background("#EFF6FF").Border(1).BorderColor("#BFDBFE").Padding(8);

    private static void AddTableHeaderCell(TableDescriptor table, string value, CellAlignment alignment = CellAlignment.Left)
    {
        table.Cell().Element(container => AlignHeaderCell(container, alignment)).Text(value).SemiBold().FontSize(8.2f).FontColor("#0F172A");
    }

    private static void AddTableCell(TableDescriptor table, string value, CellAlignment alignment = CellAlignment.Left)
    {
        table.Cell().Element(container => AlignBodyCell(container, alignment)).Text(value).FontSize(8.2f);
    }

    private static IContainer AlignBodyCell(IContainer container, CellAlignment alignment)
    {
        var body = BodyCell(container);
        return alignment switch
        {
            CellAlignment.Center => body.AlignCenter(),
            CellAlignment.Right => body.AlignRight(),
            _ => body.AlignLeft()
        };
    }

    private static IContainer AlignHeaderCell(IContainer container, CellAlignment alignment)
    {
        var header = HeaderCell(container);
        return alignment switch
        {
            CellAlignment.Center => header.AlignCenter(),
            CellAlignment.Right => header.AlignRight(),
            _ => header.AlignLeft()
        };
    }

    private static IContainer HeaderCell(IContainer container) =>
        container.Background("#EFF6FF").BorderBottom(1).BorderColor("#BFDBFE").PaddingVertical(4).PaddingHorizontal(5);

    private static IContainer BodyCell(IContainer container) =>
        container.BorderBottom(1).BorderColor("#E2E8F0").PaddingVertical(4).PaddingHorizontal(5);

    private enum CellAlignment
    {
        Left,
        Center,
        Right
    }
}
