using csharp_dotnet_ui_sample.Diagnostics;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks how the diagnostics report of the reader is shown.
/// </summary>
public class HealthReportTest
{
    [Fact]
    public void LeavesOutATemperatureThatIsNotMeasured()
    {
        Assert.Null(ValueOf("Temperature", new NurApi.DiagReport { temperature = 1000 }));
        Assert.Equal("34 °C", ValueOf("Temperature", new NurApi.DiagReport { temperature = 34 }));
    }

    [Fact]
    public void ShowsWarnings()
    {
        var report = new NurApi.DiagReport
        {
            temperature = 90,
            flags = NurApi.DIAG_REPORT_TEMP_HIGH | NurApi.DIAG_REPORT_TEMP_OVER | NurApi.DIAG_REPORT_LOWVOLT
        };

        Assert.Equal("90 °C, too high", ValueOf("Temperature", report));
        Assert.Equal("Too low", ValueOf("Supply voltage", report));
    }

    [Theory]
    [InlineData(59_999u, "59 s")]
    [InlineData(61_000u, "1 min 1 s")]
    [InlineData(3_600_000u, "1 h 0 min")]
    [InlineData(uint.MaxValue, "49 d 17 h")]
    public void ShowsTheLargestUnitsOfATime(uint milliseconds, string text)
    {
        Assert.Equal(text, ValueOf("Running for", new NurApi.DiagReport { uptime = milliseconds }));
    }

    [Theory]
    [InlineData("<FWINFO>MODULE=X;VER=1.0-A;DATE=Jan 01 2026 12:00:00</FWINFO>", "Jan 01 2026 12:00:00")]
    [InlineData("", "Not available")]
    public void FindsTheDateOfTheFirmware(string firmwareInfo, string date)
    {
        Assert.Equal(date, DeviceInfo.FirmwareDate(firmwareInfo));
    }

    private static string? ValueOf(string name, NurApi.DiagReport report)
    {
        return HealthReport.Describe(report).FirstOrDefault(value => value.Name == name)?.Value;
    }
}
