using System.Globalization;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using csharp_dotnet_ui_sample.Diagnostics;
using csharp_dotnet_ui_sample.Inventory;
using csharp_dotnet_ui_sample.Reader;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// The cards that measure the antennas, and the signals of other devices. Both need the radio for themselves, so they
/// cannot run during an inventory.
/// </summary>
public partial class RadioTestViewModel : ObservableObject
{
    private readonly ReaderSession _session;
    private readonly InventoryService _inventory;

    public RadioTestViewModel(ReaderSession session, InventoryService inventory)
    {
        _session = session;
        _inventory = inventory;
        inventory.StatusChanged += status => Dispatcher.UIThread.Post(() => IsInventoryRunning = status.Running);
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(TestAntennasCommand), nameof(ScanChannelsCommand))]
    public partial bool IsInventoryRunning { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(TestAntennasCommand), nameof(ScanChannelsCommand))]
    private partial bool IsTesting { get; set; }

    private bool CanTest => !IsInventoryRunning && !IsTesting;

    /// <summary>
    /// The power that comes back in dBm, by the frequency in MHz. Each antenna has a line.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<ChartLine> AntennaLines { get; private set; } = [];

    /// <summary>
    /// How the antenna test goes, as a text for the user, or null.
    /// </summary>
    [ObservableProperty]
    public partial string? AntennaMessage { get; private set; }

    /// <summary>
    /// Why the antenna test failed, as a text for the user, or null.
    /// </summary>
    [ObservableProperty]
    public partial string? AntennaProblem { get; private set; }

    /// <summary>
    /// The signals in dBm, by the frequency in MHz. It has one line, or none before the first scan.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<ChartLine> ChannelLines { get; private set; } = [];

    /// <summary>
    /// How the channel scan goes, as a text for the user, or null.
    /// </summary>
    [ObservableProperty]
    public partial string? ChannelMessage { get; private set; }

    /// <summary>
    /// Why the channel scan failed, as a text for the user, or null.
    /// </summary>
    [ObservableProperty]
    public partial string? ChannelProblem { get; private set; }

    /// <summary>
    /// True if the connected reader has the channel scan.
    /// </summary>
    [ObservableProperty]
    public partial bool CanScanChannels { get; private set; }

    /// <summary>
    /// Prepares for another reader, or for none, without the results of the earlier one.
    /// </summary>
    public void Show(ReaderDetails? reader)
    {
        CanScanChannels = reader is { CanScanChannels: true };
        AntennaLines = ChannelLines = [];
        AntennaMessage = AntennaProblem = ChannelMessage = ChannelProblem = null;
    }

    /// <param name="stop">Is cancelled by TestAntennasCancelCommand, which the toolkit creates.</param>
    [RelayCommand(CanExecute = nameof(CanTest), IncludeCancelCommand = true)]
    private async Task TestAntennasAsync(CancellationToken stop)
    {
        using var end = CancellationTokenSource.CreateLinkedTokenSource(stop, _session.Closing);
        AntennaLines = [];
        AntennaProblem = null;
        AntennaMessage = "Measuring…";
        try
        {
            AntennaMessage = await RunAsync(api =>
            {
                AntennaTest.Run(api, power => Dispatcher.UIThread.Post(() => Add(power)), end.Token);
                return end.IsCancellationRequested ? "Stopped." : "Done.";
            });
        }
        catch (Exception e)
        {
            AntennaMessage = null;
            AntennaProblem = $"The test failed. Try again. {ReaderError.Describe(e)}";
        }
    }

    [RelayCommand(CanExecute = nameof(CanTest))]
    private async Task ScanChannelsAsync()
    {
        ChannelProblem = null;
        ChannelMessage = "Scanning…";
        try
        {
            IReadOnlyList<ChannelSignal> channels = await RunAsync(ChannelScan.Run);
            var points = channels.Select(channel => new ChartPoint(channel.FrequencyMhz, channel.Dbm));
            ChannelLines = [new ChartLine("", points.ToList())];
            ChannelMessage = channels.MaxBy(channel => channel.Dbm) is { } strongest
                ? string.Create(CultureInfo.InvariantCulture,
                    $"The strongest signal is {strongest.Dbm} dBm on {strongest.FrequencyMhz:F3} MHz.")
                : "The reader has no channels.";
        }
        catch (Exception e)
        {
            ChannelMessage = null;
            ChannelProblem = $"The scan failed. Try again. {ReaderError.Describe(e)}";
        }
    }

    private async Task<T> RunAsync<T>(Func<NurApi, T> test)
    {
        IsTesting = true;
        try
        {
            // Checked here too, because an inventory can have started just before the button was clicked.
            return await _session.RunAsync(api => _inventory.IsRunning
                ? throw new InvalidOperationException("An inventory was running, so stop it first.")
                : test(api));
        }
        finally
        {
            IsTesting = false;
        }
    }

    private void Add(ReflectedPower power)
    {
        var point = new ChartPoint(power.FrequencyMhz, power.Dbm);
        AntennaLines = AntennaLines.LastOrDefault() is { } line && line.Name == power.Antenna
            ? [.. AntennaLines.SkipLast(1), line with { Points = [.. line.Points, point] }]
            : [.. AntennaLines, new ChartLine(power.Antenna, [point])];
    }
}
