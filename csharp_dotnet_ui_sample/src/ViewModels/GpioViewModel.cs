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
    private int _commandsGoingOn;
    /// <summary>
    /// A pin has changed while the pins were read, so the result can have its old level.
    /// </summary>
    private bool _isOutdated;

    public GpioViewModel(ReaderSession session)
    {
        _session = session;
        // These events come only from inputs that have been set to send them.
        session.GpioChanged += (index, isOn) => Dispatcher.UIThread.Post(() => ShowChange(index, isOn));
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
            if (value)
            {
                _ = RefreshAsync();
            }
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
    private Task RefreshAsync()
    {
        return ShowPinsAsync(GpioPin.ReadAll, "Reading the pins failed. Select Refresh to try again.");
    }

    [RelayCommand]
    private Task SwitchAsync(GpioPin pin)
    {
        return ShowPinsAsync(api =>
        {
            pin.SwitchTo(api, !pin.IsOn);
            return GpioPin.ReadAll(api);
        }, $"Switching {pin.Name} failed. Select Refresh to see its level, and try again.");
    }

    private async Task ShowPinsAsync(Func<NurApi, IReadOnlyList<GpioPin>> command, string failure)
    {
        _commandsGoingOn++;
        try
        {
            Pins = await _session.RunAsync(command);
            Problem = null;
        }
        catch (Exception e)
        {
            Problem = $"{failure} {ReaderError.Describe(e)}";
            return;
        }
        finally
        {
            _commandsGoingOn--;
        }
        if (_isOutdated && _commandsGoingOn == 0 && IsActive) // once for all changes, as a pin can change very fast
        {
            _isOutdated = false;
            _ = RefreshAsync();
        }
    }

    private void ShowChange(int index, bool isOn)
    {
        _isOutdated |= _commandsGoingOn > 0;
        Pins = Pins.Select(pin => pin.Index == index ? pin with { IsOn = isOn } : pin).ToList();
    }
}
