using System.Buffers.Binary;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Diagnostics;

/// <summary>
/// Measures the signals that other devices send on each channel of the region.
/// </summary>
/// <remarks>
/// NurApi has the method ScanChannels() for this, but in version 6.0.6 it reads the answer of the reader wrongly: only
/// the first channel is correct. So this sends the same command itself and reads the answer.
/// </remarks>
public static class ChannelScan
{
    private const int ScanChannelsCommand = 99;
    /// <summary>
    /// The bytes of each channel: frequency in kHz, signal in dBm, and a raw value. Each has 4 bytes, the lowest first.
    /// </summary>
    private const int ChannelSize = 12;

    /// <summary>
    /// Scans all channels, which takes about 2 seconds. The reader must not run an inventory.
    /// </summary>
    public static IReadOnlyList<ChannelSignal> Run(NurApi api)
    {
        return Parse(api.CustomCmd(ScanChannelsCommand, []));
    }

    public static IReadOnlyList<ChannelSignal> Parse(byte[] answer)
    {
        return answer.Chunk(ChannelSize)
            .Where(channel => channel.Length == ChannelSize)
            .Select(channel => new ChannelSignal(
                BinaryPrimitives.ReadUInt32LittleEndian(channel) / 1000.0,
                BinaryPrimitives.ReadInt32LittleEndian(channel.AsSpan(4))))
            .ToList();
    }
}
