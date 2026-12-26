using System.Diagnostics;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using csharp_dotnet_ui_sample.Diagnostics;
using csharp_dotnet_ui_sample.Inventory;
using csharp_dotnet_ui_sample.Reader;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// The diagnostics tab: the condition of the reader, and commands that help to find out what is wrong. It reads values
/// from the reader only while it is open.
/// </summary>
public partial class DiagnosticsViewModel : ObservableObject
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(5);

    private readonly ReaderSession _session;
    private readonly DispatcherTimer _refreshTimer = new() { Interval = RefreshInterval };
    private bool _isReading;

    public DiagnosticsViewModel(ReaderSession session, InventoryService inventory)
    {
        _session = session;
        Gpio = new GpioViewModel(session);
        RadioTest = new RadioTestViewModel(session, inventory);
        _refreshTimer.Tick += (_, _) => _ = ReadAsync();
        session.StatusChanged += status => Dispatcher.UIThread.Post(() => Reader = status.Details);
    }

    public GpioViewModel Gpio { get; }

    public RadioTestViewModel RadioTest { get; }

    /// <summary>
    /// True while the user sees this tab.
    /// </summary>
    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    /// <summary>
    /// The connected reader, or null.
    /// </summary>
    [ObservableProperty]
    public partial ReaderDetails? Reader { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<NamedValue> HealthValues { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<NamedValue> DeviceValues { get; private set; } = [];

    /// <summary>
    /// What the last command did, as a text for the user, or null.
    /// </summary>
    [ObservableProperty]
    public partial string? Message { get; private set; }

    /// <summary>
    /// Why the last command failed, as a text for the user, or null.
    /// </summary>
    [ObservableProperty]
    public partial string? Problem { get; private set; }

    /// <summary>
    /// Why the values could not be read, as a text for the user, or null.
    /// </summary>
    [ObservableProperty]
    public partial string? ReadProblem { get; private set; }

    [RelayCommand]
    private Task PingAsync()
    {
        return RunAsync(api =>
        {
            long start = Stopwatch.GetTimestamp();
            api.Ping();
            return $"The reader answered in {Stopwatch.GetElapsedTime(start).TotalMilliseconds:F0} ms.";
        });
    }

    [RelayCommand]
    private Task RestartAsync()
    {
        return RunAsync(api =>
        {
            api.ModuleRestart();
            return "The reader restarts.";
        });
    }

    /// <summary>
    /// Runs a command that returns a text for the user.
    /// </summary>
    private async Task RunAsync(Func<NurApi, string> command)
    {
        Message = Problem = null;
        try
        {
            Message = await _session.RunAsync(command);
        }
        catch (Exception e)
        {
            Problem = $"The command failed. Try again. {ReaderError.Describe(e)}";
        }
    }

    partial void OnReaderChanged(ReaderDetails? value)
    {
        HealthValues = DeviceValues = []; // they can be of another reader
        Message = Problem = ReadProblem = null;
        RadioTest.Show(value);
        Update();
    }

    partial void OnIsOpenChanged(bool value)
    {
        if (!value)
        {
            RadioTest.TestAntennasCancelCommand.Execute(null); // the commands of the other tabs would wait for it
        }
        Update();
    }

    private void Update()
    {
        bool isActive = IsOpen && Reader != null;
        Gpio.IsActive = isActive && Reader!.GpioCount > 0;
        _refreshTimer.IsEnabled = isActive;
        if (isActive)
        {
            _ = ReadAsync();
        }
    }

    private async Task ReadAsync()
    {
        if (_isReading)
        {
            return; // the last one still waits, because another command takes long
        }
        _isReading = true;
        try
        {
            if (DeviceValues.Count == 0) // they do not change while the reader is connected
            {
                DeviceValues = await _session.RunAsync(DeviceInfo.Read);
            }
            if (Reader is { HasHealthReport: true })
            {
                HealthValues = await _session.RunAsync(HealthReport.Read);
            }
            ReadProblem = null;
        }
        catch (Exception e)
        {
            if (_session.Status.State == ReaderState.Connected) // otherwise the sidebar tells what has happened
            {
                ReadProblem = "Reading the values failed. The application tries again every 5 seconds."
                    + $" {ReaderError.Describe(e)}";
            }
        }
        finally
        {
            _isReading = false;
        }
    }
}
