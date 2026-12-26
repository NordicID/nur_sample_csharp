using csharp_dotnet_ui_sample.Tags;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Inventory;

/// <summary>
/// The EPC and the TID of a tag, separated from each other.
/// </summary>
/// <remarks>
/// With the Gen2X setting FastID, a tag that supports it sends its TID after the EPC, and NurApi returns both as the
/// EPC. Other tags still send only the EPC.
/// </remarks>
/// <param name="Epc">The EPC as hexadecimal.</param>
/// <param name="Tid">The TID as hexadecimal, or empty if the tag did not send it.</param>
/// <param name="Pc">The protocol control word, with the length of only the EPC.</param>
public sealed record TagIdentity(string Epc, string Tid, ushort Pc)
{
    public static TagIdentity Of(NurApi.Tag tag, bool fastId)
    {
        int epcLength = tag.epc.Length - Tags.Tid.FastIdBytes;
        if (!fastId || epcLength <= 0 || !Tags.Tid.HasSerialNumber(tag.epc.AsSpan(epcLength)))
        {
            return new TagIdentity(tag.GetEpcString(), "", tag.pc);
        }
        // Some tags count the TID in the length in the PC and others do not, so the PC does not tell if there is one.
        // The length is in the highest 5 bits, in words.
        int pc = (epcLength / 2) << 11 | tag.pc & 0x07FF;
        return new TagIdentity(
            Convert.ToHexString(tag.epc, 0, epcLength),
            Convert.ToHexString(tag.epc, epcLength, Tags.Tid.FastIdBytes),
            (ushort)pc);
    }
}
