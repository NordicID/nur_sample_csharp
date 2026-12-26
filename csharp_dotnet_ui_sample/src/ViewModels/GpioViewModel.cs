using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using csharp_dotnet_ui_sample.Diagnostics;
using csharp_dotnet_ui_sample.Reader;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// The card that shows the input and output lines of the reader, and switches the outputs.
/// </summary>
public partial class GpioViewModel : ObservableObject
{
    private readonly ReaderSession _session;
    private bool _isReading;
    /// <summary>
    /// Something can have changed after the pins were read. An input can change much faster than the reader answers.
    /// </summary>
    private bool _isOutdated;

    public GpioViewModel(ReaderSession session)
    {
        _session = session;
        // These events come only from inputs that have been set to send them.
        session.IoChanged += (_, _) => Dispatcher.UIThread.Post(() => _ = RefreshAsync());
    }

    /// <summary>
    /// True while the user sees the pins. Only then they are read.
    /// </summary>
    public bool IsActive
    {
        get;
        set
        {
            field = value;
            Pins = [];
            _ = RefreshAsync();
        }
    }

    [ObservableProperty]
    public partial IReadOnlyList<GpioPin> Pins { get; private set; } = [];

    /// <summary>
    /// What went wrong, as a text for the user, or null.
    /// </summary>
    [ObservableProperty]
    public partial string? Problem { get; private set; }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        _isOutdated = true;
        if (_isReading)
        {
            return; // the loop below reads again
        }
        _isReading = true;
        while (_isOutdated && IsActive)
        {
            _isOutdated = false;
            await RunAndShowAsync(_ => { });
        }
        _isReading = false;
    }

    [RelayCommand]
    private Task SwitchAsync(GpioPin pin)
    {
        return RunAndShowAsync(api => pin.SwitchTo(api, !pin.IsOn));
    }

    private async Task RunAndShowAsync(Action<NurApi> command)
    {
        try
        {
            Pins = await _session.RunAsync(api =>
            {
                command(api);
                return GpioPin.ReadAll(api);
            });
            Problem = null;
        }
        catch (Exception e)
        {
            Problem = $"The command failed. Select Refresh to try again. {ReaderError.Describe(e)}";
        }
    }
}
