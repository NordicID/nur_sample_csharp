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
/// A line chart of the last minute. ScottPlot does not know the themes of the application, so this gives it the colours.
/// </summary>
public class TimeChart : AvaPlot
{
    public static readonly StyledProperty<IReadOnlyList<ChartPoint>> PointsProperty =
        AvaloniaProperty.Register<TimeChart, IReadOnlyList<ChartPoint>>(nameof(Points), []);

    public static readonly StyledProperty<string> YTitleProperty =
        AvaloniaProperty.Register<TimeChart, string>(nameof(YTitle), "");

    public TimeChart()
    {
        UserInputProcessor.Disable(); // the mouse would move the axes, and the next point would move them back
        Plot.Axes.Bottom.Label.Text = "Time (s)";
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
        Plot.Axes.Left.Label.Text = YTitle;

        Plot.Clear();
        Scatter line = Plot.Add.ScatterLine(
            Points.Select(point => point.X).ToArray(), Points.Select(point => point.Y).ToArray(),
            ThemeColor("ChartLine1"));
        line.LineWidth = 2;

        double end = Math.Max(ChartPoint.SecondsShown, Points.Count == 0 ? 0 : Points[^1].X);
        double highest = Points.Count == 0 ? 0 : Points.Max(point => point.Y);
        Plot.Axes.SetLimits(end - ChartPoint.SecondsShown, end, 0, Math.Max(10, highest * 1.1));
        Refresh();
    }

    private ScottPlot.Color ThemeColor(string key)
    {
        var brush = (ISolidColorBrush)this.FindResource(ActualThemeVariant, key)!;
        return ScottPlot.Color.FromARGB(brush.Color.ToUInt32());
    }
}
