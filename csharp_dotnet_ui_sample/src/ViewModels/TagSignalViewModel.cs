using CommunityToolkit.Mvvm.ComponentModel;
using csharp_dotnet_ui_sample.Tags;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// The page that measures the signal strength of the tag again and again, and shows the latest measurements.
/// </summary>
public partial class TagSignalViewModel : ObservableObject
{
    /// <summary>
    /// Leaves time for other commands between the measurements.
    /// </summary>
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(100);

    private readonly OpenTag _tag;

    /// <summary>
    /// Ends the measurements that are going on.
    /// </summary>
    private CancellationTokenSource _stop = new();

    public TagSignalViewModel(OpenTag tag)
    {
        _tag = tag;
        tag.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(OpenTag.SelectorKind))
            {
                RestartIfActive();
            }
        };
        tag.CustomMask.PropertyChanged += (_, _) => RestartIfActive();
    }

    /// <summary>
    /// True while the page is open. Only then the tag is measured.
    /// </summary>
    [ObservableProperty]
    public partial bool IsActive { get; set; }

    /// <summary>
    /// The latest measurements in dBm, by their number. Where the tag did not answer, there is a gap.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentText), nameof(AverageText), nameof(MinText), nameof(MaxText))]
    public partial IReadOnlyList<ChartPoint> Points { get; private set; } = [];

    /// <summary>
    /// Why the measurements have ended, as a text for the user, or null.
    /// </summary>
    [ObservableProperty]
    public partial string? Problem { get; private set; }

    public string CurrentText => Points.Count == 0 ? "" : ToText(Points[^1].Y);
    public string AverageText => ToText(Answers.DefaultIfEmpty(double.NaN).Average());
    public string MinText => ToText(Answers.DefaultIfEmpty(double.NaN).Min());
    public string MaxText => ToText(Answers.DefaultIfEmpty(double.NaN).Max());

    private IEnumerable<double> Answers => Points.Select(point => point.Y).Where(y => !double.IsNaN(y));

    partial void OnIsActiveChanged(bool value)
    {
        if (value)
        {
            Restart();
        }
        else
        {
            _stop.Cancel();
        }
    }

    private void RestartIfActive()
    {
        if (IsActive)
        {
            Restart(); // the earlier measurements can be of another tag
        }
    }

    private void Restart()
    {
        _stop.Cancel();
        _stop = new CancellationTokenSource();
        Points = [];
        Problem = null;
        _ = MeasureAsync(_stop.Token);
    }

    private async Task MeasureAsync(CancellationToken stop)
    {
        try
        {
            if (_tag.Id == null)
            {
                await _tag.IdentifyAsync();
            }
            for (int number = 1; ; number++)
            {
                await Task.Delay(Pause, CancellationToken.None);
                if (stop.IsCancellationRequested)
                {
                    return; // before the command, because each key in a mask starts the measurements again
                }
                double rssi = await MeasureOnceAsync();
                if (stop.IsCancellationRequested)
                {
                    return; // the page can show the measurements of a later start already
                }
                Points = ChartPoint.Append(Points, number, rssi);
            }
        }
        catch (Exception e)
        {
            if (!stop.IsCancellationRequested)
            {
                // Correcting a wrong mask starts the measurements again, but nothing else does.
                Problem = e is FormatException ? e.Message : $"{TagError.Explain(e)} Open this page again to go on.";
            }
        }
    }

    private async Task<double> MeasureOnceAsync()
    {
        try
        {
            return await _tag.MeasureRssiAsync();
        }
        catch (NurApiException e) when (!TagError.IsReaderGone(e))
        {
            return double.NaN; // the reader works, but the tag did not answer
        }
    }

    private static string ToText(double rssi)
    {
        return double.IsNaN(rssi) ? "Not in range" : $"{rssi:F0} dBm";
    }
}
