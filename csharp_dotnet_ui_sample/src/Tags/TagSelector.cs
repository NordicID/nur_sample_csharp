using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Tags;

/// <summary>
/// How the user wants to select the tag for a command.
/// </summary>
/// <param name="Kind">The part of the memory that is compared. The other values are only for a custom mask.</param>
/// <param name="Bank">One of the NurApi.BANK values.</param>
/// <param name="StartBit">Where the mask starts in the bank.</param>
/// <param name="Mask">The hexadecimal digits to compare with.</param>
public sealed record TagSelector(TagSelectorKind Kind, int Bank = 0, int StartBit = 0, string Mask = "")
{
    /// <summary>
    /// Whether writing a new EPC can change what the tag is selected by.
    /// </summary>
    public bool DependsOnEpc =>
        Kind == TagSelectorKind.Epc || Kind == TagSelectorKind.CustomMask && Bank == NurApi.BANK_EPC;

    /// <summary>
    /// Selects by the TID if it has a serial number, because only this is unique and never changes.
    /// </summary>
    public static TagSelector SafestFor(TagId tag)
    {
        return new TagSelector(tag.HasSerialNumber ? TagSelectorKind.Tid : TagSelectorKind.Epc);
    }

    /// <exception cref="FormatException">The tag cannot be selected like this. The message is for the user.</exception>
    public TagSelection SelectionFor(TagId tag)
    {
        return Kind switch
        {
            TagSelectorKind.Tid when tag.HasSerialNumber => TagSelection.ByTid(tag.Tid),
            TagSelectorKind.Tid => throw new FormatException(
                "This tag has no serial number in its TID. Select it by the EPC or a custom mask."),
            TagSelectorKind.Epc => TagSelection.ByPcAndEpc([.. tag.Pc, .. tag.Epc]),
            _ => new TagSelection(Bank, StartBit, HexMask.Parse(Mask))
        };
    }
}
