using Avalonia;
using csharp_dotnet_ui_sample.ViewModels;
using ScottPlot.TickGenerators;

namespace csharp_dotnet_ui_sample.Views;

/// <summary>
/// A chart of the latest values, which moves to the left as new ones come.
/// </summary>
public class LineChart : Chart
{
    public static readonly StyledProperty<IReadOnlyList<ChartPoint>> PointsProperty =
        AvaloniaProperty.Register<LineChart, IReadOnlyList<ChartPoint>>(nameof(Points), []);

    public static readonly StyledProperty<double?> YMaxProperty =
        AvaloniaProperty.Register<LineChart, double?>(nameof(YMax));

    public LineChart()
    {
        Plot.Axes.Bottom.TickGenerator = new NumericFixedInterval(10);
    }

    public IReadOnlyList<ChartPoint> Points
    {
        get => GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    /// <summary>
    /// The end of the Y axis. Without it, the axis becomes longer with the values.
    /// </summary>
    public double? YMax
    {
        get => GetValue(YMaxProperty);
        set => SetValue(YMaxProperty, value);
    }

    protected override void DrawLines()
    {
        AddLine(Points, "ChartLine1");
        double end = Math.Max(ChartPoint.Shown, Points.Count == 0 ? 0 : Points[^1].X);
        double yMax = YMax ?? Math.Max(10, Points.Select(point => point.Y).DefaultIfEmpty().Max() * 1.1);
        Plot.Axes.SetLimits(end - ChartPoint.Shown, end, YMin, yMax);
    }
}
