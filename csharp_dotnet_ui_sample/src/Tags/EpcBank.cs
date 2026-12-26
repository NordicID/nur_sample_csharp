using System.Buffers.Binary;

namespace csharp_dotnet_ui_sample.Tags;

/// <summary>
/// Knowledge about the memory bank of the EPC. It has a checksum in word 0, the PC in word 1, and the EPC after them.
/// The PC, or protocol control word, has the length of the EPC.
/// </summary>
public static class EpcBank
{
    public const int PcWord = 1;
    public const int PcBytes = 2;

    /// <summary>
    /// Where the PC starts in the bank, in bits.
    /// </summary>
    public const int PcStartBit = 16;

    /// <summary>
    /// Where the EPC starts in the bank, in bits.
    /// </summary>
    public const int EpcStartBit = 32;

    /// <summary>
    /// Checks if the content from the PC on has an EPC. The length must be the same too, because a longer EPC can have
    /// the same start.
    /// </summary>
    public static bool HasEpc(byte[] pcAndEpc, byte[] epc)
    {
        int lengthInWords = pcAndEpc[0] >> 3;
        return lengthInWords * WordRange.WordBytes == epc.Length && pcAndEpc.AsSpan(PcBytes).SequenceEqual(epc);
    }

    /// <summary>
    /// Returns the PC for an EPC with another length. The highest 5 bits are the length in words. The others stay.
    /// </summary>
    public static ushort PcFor(ushort oldPc, int epcBytes)
    {
        return (ushort)(epcBytes / WordRange.WordBytes << 11 | oldPc & 0x07FF);
    }

    /// <summary>
    /// Puts the right PC before a new EPC.
    /// </summary>
    public static byte[] WithPc(byte[] oldPc, byte[] newEpc)
    {
        ushort pc = PcFor(BinaryPrimitives.ReadUInt16BigEndian(oldPc), newEpc.Length);
        return [(byte)(pc >> 8), (byte)pc, .. newEpc];
    }
}
