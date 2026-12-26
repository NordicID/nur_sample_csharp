namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// A point of a chart. X is a time in seconds or the number of a measurement. If Y is <see cref="double.NaN"/>, the line
/// has a gap there.
/// </summary>
public readonly record struct ChartPoint(double X, double Y)
{
    /// <summary>
    /// How much of the X axis a chart shows.
    /// </summary>
    public const double Shown = 60;
}
