using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Tags;

/// <summary>
/// The part of the memory by which the reader selects a tag, which is also called singulation. One of the tags with
/// this content answers the command.
/// </summary>
/// <param name="Bank">One of the NurApi.BANK values.</param>
/// <param name="StartBit">Where the mask starts in the bank.</param>
/// <param name="Mask">The content that the tag must have there.</param>
public sealed record TagSelection(int Bank, int StartBit, HexMask Mask)
{
    public static TagSelection ByEpc(byte[] epc)
    {
        return new TagSelection(NurApi.BANK_EPC, EpcBank.EpcStartBit, HexMask.Of(epc));
    }

    /// <summary>
    /// With the length in the PC, a longer EPC with the same start does not match.
    /// </summary>
    public static TagSelection ByPcAndEpc(byte[] pcAndEpc)
    {
        return new TagSelection(NurApi.BANK_EPC, EpcBank.PcStartBit, HexMask.Of(pcAndEpc));
    }

    /// <param name="tid">A TID with a serial number.</param>
    public static TagSelection ByTid(byte[] tid)
    {
        return new TagSelection(NurApi.BANK_TID, 0, HexMask.Of(Tid.UniquePart(tid)));
    }
}
