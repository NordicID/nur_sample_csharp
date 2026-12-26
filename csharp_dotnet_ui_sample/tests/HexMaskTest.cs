using csharp_dotnet_ui_sample.Tags;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks how masks for the reader are made.
/// </summary>
public class HexMaskTest
{
    [Theory]
    [InlineData("E280", 16, new byte[] { 0xE2, 0x80 })]
    [InlineData("e28", 12, new byte[] { 0xE2, 0x80 })]
    [InlineData(" 3 ", 4, new byte[] { 0x30 })]
    public void ReadsDigits(string text, int bits, byte[] data)
    {
        HexMask mask = HexMask.Parse(text);

        Assert.Equal(bits, mask.Bits);
        Assert.Equal(data, mask.Data);
    }

    [Fact]
    public void AcceptsTheLongestMask()
    {
        HexMask mask = HexMask.Parse(new string('A', 63));

        Assert.Equal(252, mask.Bits);
        Assert.Equal(32, mask.Data.Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("E2 80")]
    [InlineData("0xE2")]
    [InlineData("E28G")]
    public void RefusesATextThatIsNotHexadecimal(string text)
    {
        Assert.Throws<FormatException>(() => HexMask.Parse(text));
    }

    [Fact]
    public void RefusesAMaskThatIsTooLong()
    {
        Assert.Throws<FormatException>(() => HexMask.Parse(new string('A', 64)));
    }

    [Fact]
    public void LeavesOutContentThatDoesNotFit()
    {
        HexMask mask = HexMask.Of(new byte[64]);

        Assert.Equal(248, mask.Bits);
        Assert.Equal(31, mask.Data.Length);
    }
}
