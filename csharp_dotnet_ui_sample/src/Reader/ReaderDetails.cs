using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Reader;

/// <summary>
/// What the connected reader is and has. It is read once after each connection.
/// </summary>
/// <param name="Name">The name of the reader.</param>
/// <param name="ModuleSerial">The serial number of the RFID module.</param>
/// <param name="Firmware">The version of the firmware.</param>
/// <param name="Module">The type of the RFID module.</param>
/// <param name="AntennaCount">The number of antennas and antenna connectors.</param>
/// <param name="GpioCount">The number of input and output lines.</param>
/// <param name="HasHealthReport">Whether it can tell its temperature and its errors.</param>
/// <param name="CanScanChannels">Whether it can measure the signals of other devices.</param>
public sealed record ReaderDetails(
    string Name, string ModuleSerial, string Firmware, string Module, int AntennaCount, int GpioCount,
    bool HasHealthReport, bool CanScanChannels)
{
    public static ReaderDetails Read(NurApi api)
    {
        NurApi.ReaderInfo info = api.GetReaderInfo();
        NurApi.DeviceCapabilites capabilities = api.GetDeviceCaps();
        return new ReaderDetails(
            info.name, info.serial, info.GetVersionString(), capabilities.moduleType,
            api.GetAntennaList().Count, capabilities.maxGPIO, capabilities.diagCommands,
            capabilities.scanChan);
    }
}
