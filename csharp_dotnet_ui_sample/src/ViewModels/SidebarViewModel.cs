using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using csharp_dotnet_ui_sample.Reader;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// The sidebar: finds and connects a reader, and shows what the connected reader is.
/// </summary>
public partial class SidebarViewModel : ObservableObject
{
    private readonly ReaderSession _session;
    private readonly ReaderDiscovery _discovery;

    public SidebarViewModel(ReaderSession session, ReaderDiscovery discovery)
    {
        _session = session;
        _discovery = discovery;
        // Both events come on background threads, but only the UI thread can change what the window shows.
        session.StatusChanged += status => Dispatcher.UIThread.Post(() => Show(status));
        discovery.ReadersChanged += readers => Dispatcher.UIThread.Post(() => FoundReaders = readers);

        Status = session.Status;
        discovery.Start();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDisconnected), nameof(StateText))]
    public partial ReaderStatus Status { get; private set; }

    /// <summary>
    /// What went wrong, as a text for the user, or null.
    /// </summary>
    [ObservableProperty]
    public partial string? Problem { get; private set; }

    /// <summary>
    /// The address that the user types.
    /// </summary>
    [ObservableProperty]
    public partial string AddressInput { get; set; } = "";

    [ObservableProperty]
    public partial bool ReconnectAutomatically { get; set; } = true;

    [ObservableProperty]
    public partial IReadOnlyList<FoundReader> FoundReaders { get; private set; } = [];

    /// <summary>
    /// True from a click on Disconnect until it is done. A reader that does not answer makes it slow.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText))]
    [NotifyCanExecuteChangedFor(nameof(DisconnectCommand))]
    private partial bool IsDisconnecting { get; set; }

    public bool IsDisconnected => Status.State == ReaderState.Disconnected;

    public string StateText => IsDisconnecting ? "Disconnecting…" : Status.StateText;

    [RelayCommand]
    private void ConnectToInput()
    {
        try
        {
            _session.Connect(ReaderAddress.Parse(AddressInput));
        }
        catch (FormatException e)
        {
            Problem = e.Message;
        }
    }

    [RelayCommand]
    private void ConnectTo(FoundReader reader)
    {
        _session.Connect(reader.Address);
    }

    [RelayCommand(CanExecute = nameof(CanDisconnect))]
    private void Disconnect()
    {
        IsDisconnecting = true;
        _session.Disconnect();
    }

    private bool CanDisconnect()
    {
        return !IsDisconnecting;
    }

    partial void OnReconnectAutomaticallyChanged(bool value)
    {
        _session.SetReconnectAutomatically(value);
    }

    private void Show(ReaderStatus status)
    {
        bool wasDisconnected = IsDisconnected;
        Status = status;
        Problem = status.Problem;
        IsDisconnecting = false;

        // The search is needed only for connecting, and it would send messages to the network all the time.
        if (wasDisconnected && !IsDisconnected)
        {
            _discovery.Stop();
        }
        else if (!wasDisconnected && IsDisconnected)
        {
            _discovery.Start();
        }
    }
}
