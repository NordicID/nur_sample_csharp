using csharp_dotnet_ui_sample.Tags;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks how the texts that a user types are read.
/// </summary>
public class TagInputTest
{
    [Theory]
    [InlineData("", 0u)]
    [InlineData(" ", 0u)]
    [InlineData("1234", 1234u)]
    [InlineData(" 4294967295 ", 0xFFFFFFFFu)]
    [InlineData("0x12AB34CD", 0x12AB34CDu)]
    [InlineData("0Xff", 0xFFu)]
    public void ReadsAPassword(string text, uint password)
    {
        Assert.Equal(password, TagInput.ParsePassword(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("0x0")]
    public void RefusesToKillWithZero(string text)
    {
        Assert.Throws<FormatException>(() => TagInput.ParseKillPassword(text));
    }

    [Fact]
    public void RemovesAPasswordOnlyWithZero()
    {
        Assert.Throws<FormatException>(() => TagInput.ParseNewPassword(" "));
        Assert.Equal(0u, TagInput.ParseNewPassword("0"));
    }

    [Theory]
    [InlineData("12AB34CD")]
    [InlineData("4294967296")]
    [InlineData("0x112345678")]
    [InlineData("0x")]
    [InlineData("-1")]
    [InlineData("+1")]
    [InlineData("1 2")]
    public void RefusesAWrongPasswordWithoutRepeatingIt(string text)
    {
        FormatException e = Assert.Throws<FormatException>(() => TagInput.ParsePassword(text));

        Assert.Equal("A password must be a number such as 1234 or 0x12AB34CD.", e.Message);
    }

    [Theory]
    [InlineData("1122", new byte[] { 0x11, 0x22 })]
    [InlineData(" 1122 aabb ", new byte[] { 0x11, 0x22, 0xAA, 0xBB })]
    public void ReadsAnEpc(string text, byte[] epc)
    {
        Assert.Equal(epc, TagInput.ParseEpc(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("11")]
    [InlineData("11223")]
    [InlineData("112G")]
    public void RefusesAWrongEpc(string text)
    {
        Assert.Throws<FormatException>(() => TagInput.ParseEpc(text));
    }

    [Fact]
    public void AcceptsTheLongestEpcButNoLonger()
    {
        Assert.Equal(62, TagInput.ParseEpc(new string('A', 124)).Length);
        Assert.Throws<FormatException>(() => TagInput.ParseEpc(new string('A', 128)));
    }
}
