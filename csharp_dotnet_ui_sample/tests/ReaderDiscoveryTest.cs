using csharp_dotnet_ui_sample.Reader;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks the list of the readers that were found.
/// </summary>
public class ReaderDiscoveryTest
{
    [Fact]
    public void ShowsAUsbReaderOnceAndOtherSerialPortsLast()
    {
        IReadOnlyList<FoundReader> readers = Find(
            "ser://com3/", "ser://com7/", "usb://com7/?productName=USB%20reader",
            "tcp://192.168.1.110/?hostname=host&name=Dock%20door%20(wlan)");

        Assert.Equal(["Dock door (wlan)", "USB reader", "Serial port"], readers.Select(reader => reader.Name));
        Assert.Equal(["tcp://192.168.1.110", "usb://com7", "ser://com3"], readers.Select(reader => reader.Address.Text));
    }

    [Fact]
    public void ShowsAUsbReaderOnceOnLinux()
    {
        IReadOnlyList<FoundReader> readers = Find("ser:///dev/ttyACM0", "usb:///dev/ttyACM0?sid=1");

        Assert.Equal("usb:///dev/ttyACM0", Assert.Single(readers).Address.Text);
    }

    private static IReadOnlyList<FoundReader> Find(params string[] uris)
    {
        return ReaderDiscovery.ToFoundReaders(uris.Select(uri => ReaderAddress.FromUri(new Uri(uri))!).ToList());
    }
}
