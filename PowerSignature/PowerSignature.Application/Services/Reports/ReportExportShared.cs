using PowerSignature.Application.Models.Reports;
using ScottPlot;
using ScottPlot.TickGenerators;
using ScottColor = ScottPlot.Color;
using ScottColors = ScottPlot.Colors;
using ScottImageFormat = ScottPlot.ImageFormat;
using A = DocumentFormat.OpenXml.Drawing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;

namespace PowerSignature.Application.Services.Reports;

internal static class ReportExportShared
{
    private const int LoadChartWidth = 860;
    private const int LoadChartHeight = 300;
    private const int TimeChartWidth = 520;
    private const int TimeChartHeight = 300;
    private const int DynamicsChartWidth = 860;
    private const int DynamicsChartHeight = 280;
    private const long EmusPerPixel = 9525;

    public static byte[]? RenderLoadChart(EnterpriseAnalyticsReportData analytics)
    {
        if (analytics.LoadChart.Count == 0)
        {
            return null;
        }

        var plot = CreatePlot();
        var bars = analytics.LoadChart.Select((x, index) => new Bar
        {
            Position = index + 1,
            Value = x.UtilizationPercent,
            FillColor = new ScottColor(47, 122, 181),
            Size = 0.42
        }).ToArray();

        plot.Add.Bars(bars);
        plot.Axes.Bottom.TickGenerator = new NumericManual(analytics.LoadChart.Select((x, index) => new Tick(index + 1, x.Name)).ToArray());
        plot.Axes.Bottom.MajorTickStyle.Length = 0;
        plot.Axes.Left.Label.Text = "Загрузка, %";
        plot.Axes.SetLimitsY(0, Math.Max(100, analytics.LoadChart.Max(x => x.UtilizationPercent) * 1.12));
        plot.Axes.SetLimitsX(0.4, analytics.LoadChart.Count + 0.6);
        plot.Axes.Margins(bottom: 0.06, top: 0.12, left: 0.06, right: 0.06);
        plot.Grid.YAxisStyle.IsVisible = true;
        plot.Grid.XAxisStyle.IsVisible = false;
        ApplyChartTypography(plot);

        return plot.GetImageBytes(LoadChartWidth, LoadChartHeight, ScottImageFormat.Png);
    }

    public static byte[]? RenderTimeStructureChart(EnterpriseAnalyticsReportData analytics)
    {
        if (analytics.TimeStructure.Count == 0 || analytics.TimeStructure.All(x => x.Percent <= 0))
        {
            return null;
        }

        var plot = CreatePlot();
        var pie = plot.Add.Pie(analytics.TimeStructure.Select(x => Math.Max(x.Percent, 0.01)).ToArray());
        pie.DonutFraction = .62;
        pie.SliceLabelDistance = .80;
        pie.ExplodeFraction = 0;

        var palette = new[]
        {
            new ScottColor(47, 122, 181),
            new ScottColor(245, 158, 11),
            new ScottColor(34, 197, 94),
            new ScottColor(239, 68, 68)
        };

        for (var index = 0; index < pie.Slices.Count && index < analytics.TimeStructure.Count; index++)
        {
            pie.Slices[index].FillColor = palette[index % palette.Length];
            pie.Slices[index].Label = string.Empty;
        }

        plot.Axes.Frameless();
        plot.HideGrid();
        plot.Legend.IsVisible = false;

        return plot.GetImageBytes(TimeChartWidth, TimeChartHeight, ScottImageFormat.Png);
    }

    public static byte[]? RenderDynamicsChart(EnterpriseAnalyticsReportData analytics)
    {
        if (analytics.LoadDynamics.Count == 0)
        {
            return null;
        }

        var plot = CreatePlot();
        var xs = analytics.LoadDynamics.Select(x => x.Date.ToDateTime(TimeOnly.MinValue).ToOADate()).ToArray();
        var ys = analytics.LoadDynamics.Select(x => x.LoadPercent).ToArray();

        var line = plot.Add.Scatter(xs, ys);
        line.LineWidth = 1.6f;
        line.Color = new ScottColor(47, 122, 181);
        line.MarkerSize = 3;
        line.FillY = true;
        line.FillYValue = 0;
        line.FillYAboveColor = new ScottColor(47, 122, 181).WithAlpha(.10);

        plot.Axes.DateTimeTicksBottom();
        plot.Axes.Left.Label.Text = "Загрузка, %";
        plot.Axes.SetLimitsY(0, Math.Max(100, ys.Max() * 1.12));
        plot.HideLegend();
        plot.Grid.YAxisStyle.IsVisible = true;
        plot.Grid.XAxisStyle.IsVisible = false;
        ApplyChartTypography(plot);

        return plot.GetImageBytes(DynamicsChartWidth, DynamicsChartHeight, ScottImageFormat.Png);
    }

    public static byte[]? TryLoadHeaderLogo()
    {
        var baseDirectory = AppContext.BaseDirectory;
        var currentDirectory = Directory.GetCurrentDirectory();
        var candidatePaths = new[]
        {
            System.IO.Path.Combine(currentDirectory, "PowerSignature.Core", "images", "technology.png"),
            System.IO.Path.Combine(baseDirectory, "images", "technology.png"),
            System.IO.Path.GetFullPath(System.IO.Path.Combine(baseDirectory, "..", "..", "..", "..", "PowerSignature.Core", "images", "technology.png")),
            System.IO.Path.GetFullPath(System.IO.Path.Combine(baseDirectory, "..", "..", "..", "..", "images", "technology.png")),
            System.IO.Path.Combine(baseDirectory, "wwwroot", "images", "power-signature-logo.png"),
            System.IO.Path.Combine(baseDirectory, "wwwroot", "images", "power-signature-logo.jpg"),
            System.IO.Path.Combine(baseDirectory, "wwwroot", "images", "power-signature-icon.png"),
            System.IO.Path.Combine(currentDirectory, "PowerSignature.Core", "wwwroot", "images", "power-signature-logo.png"),
            System.IO.Path.Combine(currentDirectory, "PowerSignature.Core", "wwwroot", "images", "power-signature-logo.jpg"),
            System.IO.Path.Combine(currentDirectory, "PowerSignature.Core", "wwwroot", "images", "power-signature-icon.png")
        };

        var existingPath = candidatePaths.FirstOrDefault(File.Exists);
        return existingPath is null ? null : File.ReadAllBytes(existingPath);
    }

    public static (string Title, string Subtitle) GetLoadChartTexts(string? groupType)
    {
        return string.Equals(groupType, "section", StringComparison.OrdinalIgnoreCase)
            ? ("Загрузка по участкам", "Средняя загрузка по участкам за выбранный период")
            : ("Загрузка по цехам", "Средняя загрузка по цехам за выбранный период");
    }

    public static string BuildFileName(ReportExportRequest request, string extension)
    {
        var generatedAt = DateTimeOffset.Now;
        return $"power-signature-report-{generatedAt:dd.MM.yyyy HH-mm}.{extension}";
    }

    public static string GetTimeStructureColor(string name)
    {
        if (name.Contains("работ", StringComparison.OrdinalIgnoreCase))
        {
            return "2F7AB5";
        }

        if (name.Contains("прост", StringComparison.OrdinalIgnoreCase))
        {
            return "F59E0B";
        }

        if (name.Contains("связ", StringComparison.OrdinalIgnoreCase))
        {
            return "22C55E";
        }

        return "EF4444";
    }

    public static DocumentFormat.OpenXml.Wordprocessing.Drawing CreateImageDrawing(string relationshipId, long widthPx, long heightPx, string name)
    {
        var widthEmus = widthPx * EmusPerPixel;
        var heightEmus = heightPx * EmusPerPixel;

        return new DocumentFormat.OpenXml.Wordprocessing.Drawing(
            new DW.Inline(
                new DW.Extent { Cx = widthEmus, Cy = heightEmus },
                new DW.EffectExtent
                {
                    LeftEdge = 0L,
                    TopEdge = 0L,
                    RightEdge = 0L,
                    BottomEdge = 0L
                },
                new DW.DocProperties { Id = 1U, Name = name },
                new DW.NonVisualGraphicFrameDrawingProperties(new A.GraphicFrameLocks { NoChangeAspect = true }),
                new A.Graphic(
                    new A.GraphicData(
                        new PIC.Picture(
                            new PIC.NonVisualPictureProperties(
                                new PIC.NonVisualDrawingProperties { Id = 0U, Name = name },
                                new PIC.NonVisualPictureDrawingProperties()),
                            new PIC.BlipFill(
                                new A.Blip { Embed = relationshipId, CompressionState = A.BlipCompressionValues.Print },
                                new A.Stretch(new A.FillRectangle())),
                            new PIC.ShapeProperties(
                                new A.Transform2D(
                                    new A.Offset { X = 0L, Y = 0L },
                                    new A.Extents { Cx = widthEmus, Cy = heightEmus }),
                                new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle })))
                    { Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture" }))
            {
                DistanceFromTop = 0U,
                DistanceFromBottom = 0U,
                DistanceFromLeft = 0U,
                DistanceFromRight = 0U
            });
    }

    private static Plot CreatePlot()
    {
        var plot = new Plot
        {
            FigureBackground = { Color = ScottColors.White },
            DataBackground = { Color = ScottColors.White }
        };

        plot.ScaleFactor = 2;
        plot.Layout.Fixed(new PixelPadding(30, 18, 20, 28));
        return plot;
    }

    private static void ApplyChartTypography(Plot plot)
    {
        plot.Axes.Bottom.TickLabelStyle.FontSize = 8;
        plot.Axes.Left.TickLabelStyle.FontSize = 8;
        plot.Axes.Bottom.Label.FontSize = 9;
        plot.Axes.Left.Label.FontSize = 9;
        plot.Legend.FontSize = 8;
        plot.Grid.MajorLineColor = new ScottColor(203, 213, 225);
        plot.Grid.MajorLineWidth = 1;
        plot.Axes.Left.MinimumSize = 56;
        plot.Axes.Bottom.MinimumSize = 34;
    }
}
