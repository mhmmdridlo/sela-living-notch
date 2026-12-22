using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Sela.App.Features.Performance;

public sealed class PerformanceChart : Control
{
    private const double WindowSeconds = 60;
    private const double MaximumContinuousInterval = 2.5;
    private static readonly Pen GridPen = CreateGridPen();
    private static readonly Brush PlotBackground = new SolidColorBrush(Color.FromRgb(21, 28, 41));
    private IReadOnlyList<Point?> points = [];

    internal void Update(PerformanceFrame frame, Func<PerformanceSnapshot, MetricReading> select)
    {
        points = BuildPoints(frame, select);
        InvalidateVisual();
    }

    internal static IReadOnlyList<Point?> BuildPoints(PerformanceFrame frame, Func<PerformanceSnapshot, MetricReading> select)
    {
        var points = new List<Point?>();
        DateTimeOffset? lastValid = null;
        foreach (var sample in frame.History)
        {
            var age = (frame.Latest.SampledAt - sample.SampledAt).TotalSeconds;
            if (age is < 0 or > WindowSeconds)
            {
                lastValid = null;
                points.Add(null);
                continue;
            }

            if (select(sample).Percent is not double percent)
            {
                lastValid = null;
                points.Add(null);
                continue;
            }

            if (lastValid is { } previous &&
                (sample.SampledAt - previous).TotalSeconds is <= 0 or > MaximumContinuousInterval)
            {
                points.Add(null);
            }

            points.Add(new Point(1 - age / WindowSeconds, 1 - percent / 100));
            lastValid = sample.SampledAt;
        }

        return points;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (ActualWidth <= 4 || ActualHeight <= 4)
        {
            return;
        }

        var area = new Rect(2, 2, ActualWidth - 4, ActualHeight - 4);
        drawingContext.DrawRectangle(PlotBackground, GridPen, area);
        drawingContext.DrawLine(GridPen, new Point(area.Left, area.Top + area.Height / 2),
            new Point(area.Right, area.Top + area.Height / 2));

        var pen = new Pen(Foreground, 1.5);
        Point? previous = null;
        foreach (var point in points)
        {
            if (point is not { } value)
            {
                previous = null;
                continue;
            }

            var pixel = new Point(area.Left + value.X * area.Width, area.Top + value.Y * area.Height);
            if (previous is { } start)
            {
                drawingContext.DrawLine(pen, start, pixel);
            }
            else
            {
                drawingContext.DrawEllipse(Foreground, null, pixel, 1, 1);
            }

            previous = pixel;
        }
    }

    private static Pen CreateGridPen()
    {
        var pen = new Pen(new SolidColorBrush(Color.FromRgb(59, 80, 103)), 1);
        pen.Freeze();
        return pen;
    }
}
