using csharp_dotnet_ui_sample.Inventory;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks that settings which the reader would refuse are found before they are sent.
/// </summary>
public class ReaderSettingsTest
{
    private readonly ReaderSettings _settings = new() { AntennaMask = 1 };

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-70, 0)]
    [InlineData(0, -40)]
    [InlineData(-70, -40)]
    [InlineData(-40, -40)]
    public void AcceptsAnRssiRange(int min, int max)
    {
        _settings.ReadRssi.Min = min;
        _settings.ReadRssi.Max = max;

        _settings.Check();
    }

    [Fact]
    public void RefusesAMinimumAboveTheMaximum()
    {
        _settings.ReadRssi.Min = -40;
        _settings.ReadRssi.Max = -70;

        Assert.Throws<FormatException>(_settings.Check);
    }

    [Fact]
    public void RefusesNoAntenna()
    {
        _settings.AntennaMask = 0;

        Assert.Throws<FormatException>(_settings.Check);
    }
}
