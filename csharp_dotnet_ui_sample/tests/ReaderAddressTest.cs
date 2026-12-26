using csharp_dotnet_ui_sample.Reader;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks the addresses that a user can type.
/// </summary>
public class ReaderAddressTest
{
    [Theory]
    [InlineData("tcp://192.168.1.110", "tcp://192.168.1.110")]
    [InlineData("tcp://192.168.1.110:4333", "tcp://192.168.1.110:4333")]
    [InlineData("  TCP://reader.local/ ", "tcp://reader.local")]
    [InlineData("usb://com7", "usb://com7")]
    [InlineData("usb:///dev/ttyACM0", "usb:///dev/ttyACM0")]
    [InlineData("ser://COM7", "ser://com7")]
    [InlineData("COM7", "ser://com7")]
    [InlineData("com12", "ser://com12")]
    [InlineData("/dev/ttyACM0", "ser:///dev/ttyACM0")]
    public void ReadsAnAddress(string input, string expected)
    {
        Assert.Equal(expected, ReaderAddress.Parse(input).Text);
    }

    [Fact]
    public void KeepsTheSettingsForNurApiButDoesNotShowThem()
    {
        ReaderAddress address = ReaderAddress.Parse("ser://com7?baudrate=1000000");

        Assert.Equal("?baudrate=1000000", address.Uri.Query);
        Assert.Equal("ser://com7", address.Text);
    }

    [Theory]
    [InlineData("")]
    [InlineData("192.168.1.110")]
    [InlineData("reader.local:4333")]
    [InlineData("tcp://")]
    [InlineData("tcp://192.168.1.110:0")]
    [InlineData("tcp://192.168.1.110:70000")]
    [InlineData("tcp://two words")]
    [InlineData("usb://")]
    [InlineData("ser://")]
    [InlineData("COM")]
    [InlineData("/dev/")]
    [InlineData("http://192.168.1.110")]
    public void RefusesWhatIsNotAnAddress(string input)
    {
        var exception = Assert.Throws<FormatException>(() => ReaderAddress.Parse(input));

        Assert.StartsWith("Not a reader address.", exception.Message);
    }
}
