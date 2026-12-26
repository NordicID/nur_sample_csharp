using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using csharp_dotnet_ui_sample.ViewModels;
using ScottPlot;
using ScottPlot.Avalonia;
using ScottPlot.Plottables;
using ScottPlot.TickGenerators;

namespace csharp_dotnet_ui_sample.Views;

/// <summary>
/// A line chart of the latest values. ScottPlot does not know the themes of the application, so this gives it the colours.
/// </summary>
public class LineChart : AvaPlot
{
    public static readonly StyledProperty<IReadOnlyList<ChartPoint>> PointsProperty =
        AvaloniaProperty.Register<LineChart, IReadOnlyList<ChartPoint>>(nameof(Points), []);

    public static readonly StyledProperty<string> YTitleProperty =
        AvaloniaProperty.Register<LineChart, string>(nameof(YTitle), "");

    public static readonly StyledProperty<string> XTitleProperty =
        AvaloniaProperty.Register<LineChart, string>(nameof(XTitle), "");

    public static readonly StyledProperty<double> YMinProperty =
        AvaloniaProperty.Register<LineChart, double>(nameof(YMin));

    public static readonly StyledProperty<double?> YMaxProperty =
        AvaloniaProperty.Register<LineChart, double?>(nameof(YMax));

    public LineChart()
    {
        UserInputProcessor.Disable(); // the mouse would move the axes, and the next point would move them back
        Plot.Axes.Bottom.TickGenerator = new NumericFixedInterval(10);
        foreach (IAxis axis in (IAxis[])[Plot.Axes.Bottom, Plot.Axes.Left])
        {
            axis.Label.Bold = false;
            axis.Label.FontSize = 12;
        }
        ActualThemeVariantChanged += (_, _) => Draw();
    }

    public IReadOnlyList<ChartPoint> Points
    {
        get => GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    public string YTitle
    {
        get => GetValue(YTitleProperty);
        set => SetValue(YTitleProperty, value);
    }

    public string XTitle
    {
        get => GetValue(XTitleProperty);
        set => SetValue(XTitleProperty, value);
    }

    public double YMin
    {
        get => GetValue(YMinProperty);
        set => SetValue(YMinProperty, value);
    }

    /// <summary>
    /// The end of the Y axis. Without it, the axis becomes longer with the values.
    /// </summary>
    public double? YMax
    {
        get => GetValue(YMaxProperty);
        set => SetValue(YMaxProperty, value);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Draw(); // the colours can be found only now
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PointsProperty || change.Property == IsVisibleProperty)
        {
            Draw();
        }
    }

    private void Draw()
    {
        if (!IsVisible || !this.IsAttachedToVisualTree())
        {
            return;
        }
        Plot.FigureBackground.Color = ThemeColor("PageBg");
        Plot.DataBackground.Color = ThemeColor("Surface");
        Plot.Grid.MajorLineColor = ThemeColor("BorderSubtle");
        Plot.Axes.Color(ThemeColor("FgSecondary"));
        Plot.Axes.Bottom.Label.Text = XTitle;
        Plot.Axes.Left.Label.Text = YTitle;

        Plot.Clear();
        Scatter line = Plot.Add.ScatterLine(
            Points.Select(point => point.X).ToArray(), Points.Select(point => point.Y).ToArray(),
            ThemeColor("ChartLine1"));
        line.LineWidth = 2;

        double end = Math.Max(ChartPoint.Shown, Points.Count == 0 ? 0 : Points[^1].X);
        double yMax = YMax ?? Math.Max(10, Points.Select(point => point.Y).DefaultIfEmpty().Max() * 1.1);
        Plot.Axes.SetLimits(end - ChartPoint.Shown, end, YMin, yMax);
        Refresh();
    }

    private ScottPlot.Color ThemeColor(string key)
    {
        var brush = (ISolidColorBrush)this.FindResource(ActualThemeVariant, key)!;
        return ScottPlot.Color.FromARGB(brush.Color.ToUInt32());
    }
}
