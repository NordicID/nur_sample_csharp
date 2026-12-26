using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Reader;

/// <summary>
/// A reader that was found, or a serial port that can have one.
/// </summary>
public sealed record FoundReader(string Name, ReaderAddress Address);

/// <summary>
/// Finds the readers that this computer can connect to. It needs no connection, and it searches until it is stopped.
/// </summary>
public sealed class ReaderDiscovery
{
    // NurApi finds the network readers with multicast DNS, and reports them with the scheme tcp.
    private static readonly string[] SearchedKinds = ["mdns", ReaderAddress.Usb, ReaderAddress.Serial];

    /// <summary>
    /// The visible readers by address. It is also the lock of this class, because NurApi can report several readers
    /// at the same time.
    /// </summary>
    private readonly Dictionary<string, ReaderAddress> _visible = [];
    private bool _running;

    /// <summary>
    /// Gives all readers that are visible now, each time when that has changed. It is raised on a background thread,
    /// or by <see cref="Stop"/> on the thread of its caller. A handler must return at once, because the search waits
    /// for it.
    /// </summary>
    public event Action<IReadOnlyList<FoundReader>>? ReadersChanged;

    public void Start()
    {
        lock (_visible)
        {
            _running = true;
        }
        NurDeviceDiscovery.Start(HandleDiscoveryEvent, SearchedKinds);
    }

    /// <summary>
    /// Stops the search and forgets the readers.
    /// </summary>
    public void Stop()
    {
        NurDeviceDiscovery.Stop(HandleDiscoveryEvent);
        lock (_visible)
        {
            _running = false;
            _visible.Clear();
            ReadersChanged?.Invoke([]);
        }
    }

    /// <summary>
    /// Makes the list for the user. A reader on USB is found both as a USB reader and as a serial port, so that
    /// serial port is left out. The other serial ports are last, because they often have something else.
    /// </summary>
    public static IReadOnlyList<FoundReader> ToFoundReaders(IReadOnlyCollection<ReaderAddress> addresses)
    {
        HashSet<string> usbPorts = addresses
            .Where(address => address.Uri.Scheme == ReaderAddress.Usb)
            .Select(PortOf)
            .ToHashSet();
        return addresses
            .Where(address => address.Uri.Scheme != ReaderAddress.Serial || !usbPorts.Contains(PortOf(address)))
            .Select(address => new FoundReader(NameOf(address), address))
            .OrderBy(reader => reader.Address.Uri.Scheme == ReaderAddress.Serial)
            .ThenBy(reader => reader.Name)
            .ThenBy(reader => reader.Address.Text)
            .ToList();
    }

    private void HandleDiscoveryEvent(object sender, NurDeviceDiscoveryEventArgs e)
    {
        if (ReaderAddress.FromUri(e.Uri) is not { } address)
        {
            return;
        }
        lock (_visible)
        {
            if (!_running)
            {
                return; // an event that was on its way when the search was stopped
            }
            // When the settings in a URI change, NurApi reports the new URI as visible and the old one as not visible,
            // in any order. The old one must not remove the new one.
            bool known = _visible.GetValueOrDefault(address.Text) == address;
            if (known == e.Visible)
            {
                return;
            }
            if (e.Visible)
            {
                _visible[address.Text] = address;
            }
            else
            {
                _visible.Remove(address.Text);
            }
            // Inside the lock, so that the lists arrive in the right order.
            ReadersChanged?.Invoke(ToFoundReaders(_visible.Values));
        }
    }

    /// <summary>
    /// The address without the scheme: com7 or /dev/ttyACM0.
    /// </summary>
    private static string PortOf(ReaderAddress address)
    {
        return address.Text[(address.Uri.Scheme + "://").Length..];
    }

    /// <summary>
    /// Discovery gives the name of a network reader or a USB product as a setting in the URI.
    /// </summary>
    private static string NameOf(ReaderAddress address)
    {
        string? name = address.Uri.GetQueryParam("name") ?? address.Uri.GetQueryParam("productName");
        return name ?? (address.Uri.Scheme == ReaderAddress.Serial ? "Serial port" : "Reader");
    }
}
