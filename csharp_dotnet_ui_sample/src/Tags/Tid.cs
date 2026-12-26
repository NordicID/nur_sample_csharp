namespace csharp_dotnet_ui_sample.Tags;

/// <summary>
/// Knowledge about the TID, the memory bank that identifies the chip of a tag.
/// </summary>
/// <remarks>
/// A TID starts with the type of the chip in 4 bytes. If it goes on, the next 2 bytes tell what follows. This can be a
/// serial number, and then no two tags have the same TID.
/// </remarks>
public static class Tid
{
    /// <summary>
    /// The length of a TID with the shortest serial number. FastID sends this much.
    /// </summary>
    public const int FastIdBytes = 12;

    /// <summary>
    /// Checks if the bytes are a TID with a serial number.
    /// </summary>
    public static bool HasSerialNumber(ReadOnlySpan<byte> bytes)
    {
        return bytes.Length >= FastIdBytes
            && bytes[0] == 0xE2 // every TID of a Gen2 tag starts with this
            && (bytes[1] & 0x80) != 0 // the TID goes on after the type
            && SerialNumberCode(bytes) != 0;
    }

    /// <summary>
    /// Returns the TID up to the end of its serial number. What follows does not make it more unique. Without a serial
    /// number, returns all of it.
    /// </summary>
    public static byte[] UniquePart(byte[] tid)
    {
        if (!HasSerialNumber(tid))
        {
            return tid;
        }
        int length = FastIdBytes + WordRange.WordBytes * (SerialNumberCode(tid) - 1); // each step is one word more
        return tid[..Math.Min(length, tid.Length)];
    }

    /// <summary>
    /// The length of the serial number, in the highest 3 bits of a byte. 0 means that there is none.
    /// </summary>
    private static int SerialNumberCode(ReadOnlySpan<byte> bytes)
    {
        return bytes[4] >> 5;
    }
}
