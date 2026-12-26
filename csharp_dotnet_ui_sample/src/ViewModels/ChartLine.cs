namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// One of the lines in a chart. If it has a name, the chart shows it.
/// </summary>
public sealed record ChartLine(string Name, IReadOnlyList<ChartPoint> Points);
