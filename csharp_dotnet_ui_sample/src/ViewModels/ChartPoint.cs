namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// A point of a chart that has the time in seconds as its X axis.
/// </summary>
public readonly record struct ChartPoint(double X, double Y)
{
    /// <summary>
    /// How much of the time a chart shows.
    /// </summary>
    public const double SecondsShown = 60;
}
