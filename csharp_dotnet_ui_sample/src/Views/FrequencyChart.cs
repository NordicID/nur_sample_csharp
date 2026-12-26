using Avalonia;
using csharp_dotnet_ui_sample.ViewModels;
using ScottPlot;
using ScottPlot.Plottables;

namespace csharp_dotnet_ui_sample.Views;

/// <summary>
/// A chart of values on the frequencies of the region. The Y axis becomes longer if a value does not fit.
/// </summary>
public class FrequencyChart : Chart
{
    public static readonly StyledProperty<IReadOnlyList<ChartLine>> LinesProperty =
        AvaloniaProperty.Register<FrequencyChart, IReadOnlyList<ChartLine>>(nameof(Lines), []);

    public static readonly StyledProperty<double> YMaxProperty =
        AvaloniaProperty.Register<FrequencyChart, double>(nameof(YMax));

    private static readonly string[] ColorKeys = ["ChartLine1", "ChartLine2", "ChartLine3", "ChartLine4"];
    /// <summary>
    /// The next pattern is used when all colours have been used once.
    /// </summary>
    private static readonly LinePattern[] Patterns = [LinePattern.Solid, LinePattern.Dashed, LinePattern.Dotted];

    public IReadOnlyList<ChartLine> Lines
    {
        get => GetValue(LinesProperty);
        set => SetValue(LinesProperty, value);
    }

    public double YMax
    {
        get => GetValue(YMaxProperty);
        set => SetValue(YMaxProperty, value);
    }

    protected override void DrawLines()
    {
        foreach ((int index, ChartLine line) in Lines.Index())
        {
            Scatter scatter = AddLine(line.Points, ColorKeys[index % ColorKeys.Length]);
            scatter.LinePattern = Patterns[index / ColorKeys.Length % Patterns.Length];
            scatter.LegendText = line.Name;
        }
        Plot.Legend.IsVisible = Lines.Any(line => line.Name != "");
        Plot.Axes.AutoScaleX();
        List<double> values = Lines.SelectMany(line => line.Points).Select(point => point.Y).ToList();
        Plot.Axes.SetLimitsY(values.Append(YMin).Min(), values.Append(YMax).Max());
    }
}
