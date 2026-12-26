using System.Globalization;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Diagnostics;

/// <summary>
/// Reads what the reader tells about its hardware, firmware and region.
/// </summary>
public static class DeviceInfo
{
    private const string FirmwareDateKey = "DATE=";

    public static IReadOnlyList<NamedValue> Read(NurApi api)
    {
        NurApi.ReaderInfo info = api.GetReaderInfo();
        return
        [
            new("Module serial", info.serial),
            new("Hardware version", info.hwVersion),
            new("Firmware", info.GetVersionString()),
            new("Firmware date", FirmwareDate(api.GetFWINFO())),
            new("Region", Describe(api.GetRegionInfo())),
            new("FCC ID", info.fccId)
        ];
    }

    /// <summary>
    /// Finds the date in a text such as <c>&lt;FWINFO&gt;MODULE=...;VER=...;DATE=...&lt;/FWINFO&gt;</c>.
    /// </summary>
    public static string FirmwareDate(string firmwareInfo)
    {
        string? date = firmwareInfo.Split(';', '<', '>').FirstOrDefault(part => part.StartsWith(FirmwareDateKey));
        return date?[FirmwareDateKey.Length..] ?? "Not available";
    }

    private static string Describe(NurApi.RegionInfo region)
    {
        double firstMhz = region.baseFrequency / 1000.0;
        return string.Create(CultureInfo.InvariantCulture,
            $"{region.name}, {region.channelCount} channels from {firstMhz:F3} MHz");
    }
}
