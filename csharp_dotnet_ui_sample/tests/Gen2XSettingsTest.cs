using csharp_dotnet_ui_sample.Inventory;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks that the Gen2X settings do not lose or mix up values of the reader.
/// </summary>
public class Gen2XSettingsTest
{
    [Fact]
    public void KeepsEachValue()
    {
        var config = new NurApi.Gen2XConfig
        {
            flags = (ushort)(Gen2XFlags.EnableFastID | Gen2XFlags.EnableProtectedMode),
            inventoryMode = 2,
            scanCodeType = 3,
            scanCRType = 1,
            scanProtectionType = 2,
            scanIdType = 3,
            scanCrypto = 1,
            scanIdAppSize = 2,
            scanIdAppId = 0xABCD,
            protectedModePin = 0xFEDCBA98
        };

        Assert.Equivalent(config, Gen2XSettings.From(config).ToConfig(), strict: true);
    }

    [Theory]
    [InlineData(Gen2XFlags.EnableScanId)]
    [InlineData(Gen2XFlags.EanbleTagFocus)]
    [InlineData(Gen2XFlags.EnableFastID)]
    [InlineData(Gen2XFlags.AcceptCrc5AndCrc5Plus)]
    [InlineData(Gen2XFlags.EnablePowerBoost)]
    [InlineData(Gen2XFlags.EnableProtectedMode)]
    public void KeepsEachFlag(Gen2XFlags flag)
    {
        Gen2XSettings settings = Gen2XSettings.From(new NurApi.Gen2XConfig { flags = (ushort)flag });

        Assert.Equal((ushort)flag, settings.ToConfig().flags);
    }

    [Theory]
    [InlineData("")]
    [InlineData("12 34")]
    [InlineData("0x1234")]
    [InlineData("123456789")]
    public void RefusesAPinThatIsNotHexadecimal(string pin)
    {
        var settings = new Gen2XSettings { Pin = pin, ScanAppId = "0" };

        FormatException e = Assert.Throws<FormatException>(settings.ToConfig);
        Assert.Equal("The PIN must have 1 to 8 hexadecimal digits.", e.Message); // without the PIN itself
    }
}
