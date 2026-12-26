using csharp_dotnet_ui_sample.Tags;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks where the serial number in a TID ends.
/// </summary>
public class TidTest
{
    [Theory]
    [InlineData("E28011B020000000000000010A00", "E28011B02000000000000001")] // 48 bits of serial number
    [InlineData("E28011B0400000000000000100020A00", "E28011B040000000000000010002")] // 64 bits
    [InlineData("E28011B0E0000000000000010002", "E28011B0E0000000000000010002")] // the tag did not send all of it
    [InlineData("E2003412", "E2003412")] // no serial number
    public void LeavesOutWhatFollowsTheSerialNumber(string tid, string expected)
    {
        Assert.Equal(expected, Convert.ToHexString(Tid.UniquePart(Convert.FromHexString(tid))));
    }
}
