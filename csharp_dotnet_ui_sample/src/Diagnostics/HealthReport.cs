using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Diagnostics;

/// <summary>
/// Reads the diagnostics report of the reader. Its counters start from 0 when the reader starts.
/// </summary>
public static class HealthReport
{
    /// <summary>
    /// The temperature in the report of a reader that cannot measure it.
    /// </summary>
    private const int NoTemperature = 1000;

    public static IReadOnlyList<NamedValue> Read(NurApi api)
    {
        return Describe(api.DiagGetReport(NurApi.DIAG_GETREPORT_NONE));
    }

    public static IReadOnlyList<NamedValue> Describe(NurApi.DiagReport report)
    {
        List<NamedValue> values = [];
        if (report.temperature != NoTemperature)
        {
            values.Add(new("Temperature", $"{report.temperature} °C{TemperatureWarning(report.flags)}"));
        }
        values.AddRange(
        [
            new("Supply voltage", (report.flags & NurApi.DIAG_REPORT_LOWVOLT) == 0 ? "Normal" : "Too low"),
            new("Running for", DescribeTime(report.uptime)),
            new("Radio on for", DescribeTime(report.rfActiveTime)),
            new("Tags found", report.invTags.ToString()),
            new("Collisions", report.invColl.ToString()),
            new("Failed reads", report.readErrors.ToString()),
            new("Failed writes", report.writeErrors.ToString()),
            new("Antenna errors", report.antennaErrors.ToString()),
            new("Hardware errors", report.hwErrors.ToString())
        ]);
        return values;
    }

    private static string TemperatureWarning(uint flags)
    {
        if ((flags & NurApi.DIAG_REPORT_TEMP_OVER) != 0)
        {
            return ", too high";
        }
        return (flags & NurApi.DIAG_REPORT_TEMP_HIGH) != 0 ? ", high" : "";
    }

    /// <summary>
    /// The two largest units of a time. After 49 days, the reader starts from 0 again.
    /// </summary>
    private static string DescribeTime(uint milliseconds)
    {
        TimeSpan time = TimeSpan.FromMilliseconds(milliseconds);
        return time switch
        {
            { Days: > 0 } => $"{time.Days} d {time.Hours} h",
            { Hours: > 0 } => $"{time.Hours} h {time.Minutes} min",
            { Minutes: > 0 } => $"{time.Minutes} min {time.Seconds} s",
            _ => $"{time.Seconds} s"
        };
    }
}
