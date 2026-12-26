using csharp_dotnet_ui_sample.Diagnostics;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks how the answer to a channel scan is read.
/// </summary>
public class ChannelScanTest
{
    [Fact]
    public void ReadsEachChannel()
    {
        byte[] answer =
        [
            0x5E, 0xC6, 0x0D, 0x00, 0xB5, 0xFF, 0xFF, 0xFF, 0x01, 0x02, 0x00, 0x00, // 902750 kHz, -75 dBm
            0x52, 0xC8, 0x0D, 0x00, 0xC4, 0xFF, 0xFF, 0xFF, 0x03, 0x04, 0x00, 0x00  // 903250 kHz, -60 dBm
        ];

        Assert.Equal([new(902.75, -75), new(903.25, -60)], ChannelScan.Parse(answer));
    }

    [Fact]
    public void LeavesOutAnIncompleteChannel()
    {
        Assert.Empty(ChannelScan.Parse([0x5E, 0xC6, 0x0D, 0x00]));
    }
}
