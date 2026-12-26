using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using csharp_dotnet_ui_sample.ViewModels;
using ScottPlot;
using ScottPlot.Avalonia;
using ScottPlot.Plottables;

namespace csharp_dotnet_ui_sample.Views;

/// <summary>
/// The common parts of the charts. ScottPlot does not know the themes of the application, so this gives it the colours.
/// </summary>
public abstract class Chart : AvaPlot
{
    public static readonly StyledProperty<string> XTitleProperty =
        AvaloniaProperty.Register<Chart, string>(nameof(XTitle), "");

    public static readonly StyledProperty<string> YTitleProperty =
        AvaloniaProperty.Register<Chart, string>(nameof(YTitle), "");

    public static readonly StyledProperty<double> YMinProperty =
        AvaloniaProperty.Register<Chart, double>(nameof(YMin));

    protected Chart()
    {
        UserInputProcessor.Disable(); // the mouse would move the axes, and the next drawing would move them back
        foreach (IAxis axis in (IAxis[])[Plot.Axes.Bottom, Plot.Axes.Left])
        {
            axis.Label.Bold = false;
            axis.Label.FontSize = 12;
        }
        ActualThemeVariantChanged += (_, _) => Draw();
    }

    public string XTitle
    {
        get => GetValue(XTitleProperty);
        set => SetValue(XTitleProperty, value);
    }

    public string YTitle
    {
        get => GetValue(YTitleProperty);
        set => SetValue(YTitleProperty, value);
    }

    public double YMin
    {
        get => GetValue(YMinProperty);
        set => SetValue(YMinProperty, value);
    }

    /// <summary>
    /// Adds the lines to an empty plot, and sets the limits of the axes.
    /// </summary>
    protected abstract void DrawLines();

    protected Scatter AddLine(IReadOnlyList<ChartPoint> points, string colorKey)
    {
        Scatter line = Plot.Add.ScatterLine(
            points.Select(point => point.X).ToArray(), points.Select(point => point.Y).ToArray(), ThemeColor(colorKey));
        line.LineWidth = 2;
        return line;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Draw(); // the colours can be found only now
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty || change.Property.OwnerType.IsAssignableTo(typeof(Chart)))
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
        Plot.Legend.BackgroundColor = ThemeColor("Surface");
        Plot.Legend.OutlineColor = ThemeColor("BorderSubtle");
        Plot.Legend.FontColor = ThemeColor("FgPrimary");
        Plot.Axes.Bottom.Label.Text = XTitle;
        Plot.Axes.Left.Label.Text = YTitle;
        Plot.Clear();
        DrawLines();
        Refresh();
    }

    private ScottPlot.Color ThemeColor(string key)
    {
        var brush = (ISolidColorBrush)this.FindResource(ActualThemeVariant, key)!;
        return ScottPlot.Color.FromARGB(brush.Color.ToUInt32());
    }
}
