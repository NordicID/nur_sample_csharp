using System.Text.RegularExpressions;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Inventory;

/// <summary>
/// Limits the inventory to some of the tags, by the content of their memory.
/// </summary>
public sealed partial record TagFilter
{
    /// <summary>
    /// Where the EPC starts in its bank, in bits. A checksum and the PC are before it.
    /// </summary>
    public const int EpcStartBit = 32;

    private const int BitsPerDigit = 4;

    /// <param name="mode">What happens to the tags that match.</param>
    /// <param name="bank">One of the NurApi.BANK values, but not the bank of the passwords.</param>
    /// <param name="address">Where the mask starts in the bank, in bits. See also <see cref="EpcStartBit"/>.</param>
    /// <param name="mask">The content to compare with, as hexadecimal digits.</param>
    /// <exception cref="FormatException">The mask is not valid. The message is for the user.</exception>
    public TagFilter(TagFilterMode mode, int bank, int address, string mask)
    {
        if (!ValidMask().IsMatch(mask))
        {
            throw new FormatException("The mask of a filter must have 1 to 63 hexadecimal digits.");
        }
        Mode = mode;
        Bank = bank;
        Address = address;
        Mask = mask;
    }

    public TagFilterMode Mode { get; }
    public int Bank { get; }
    public int Address { get; }
    public string Mask { get; }

    /// <summary>
    /// Converts the filters for the reader.
    /// </summary>
    /// <remarks>
    /// The reader sends the filters to the tags one after another. Each of them can set or remove the SL flag of a tag.
    /// After that, only the tags with the flag take part in the inventory.
    /// </remarks>
    public static NurApi.InventoryExFilter[] ToNurFilters(IEnumerable<TagFilter> filters)
    {
        // First the tags to include, because a later filter overrides an earlier one.
        return filters.OrderBy(filter => filter.Mode)
            .Select((filter, index) => filter.ToNurFilter(isFirst: index == 0))
            .ToArray();
    }

    private NurApi.InventoryExFilter ToNurFilter(bool isFirst)
    {
        // The first filter must also change the tags that do not match, because they can have the flag of an earlier
        // inventory. The other filters must leave them as they are.
        int action = Mode == TagFilterMode.Include
            ? isFirst ? NurApi.FACTION_0 : NurApi.FACTION_1
            : isFirst ? NurApi.FACTION_4 : NurApi.FACTION_5;
        return new NurApi.InventoryExFilter
        {
            target = NurApi.SESSION_SL,
            action = (byte)action,
            bank = (byte)Bank,
            address = (uint)Address,
            maskBitLength = Mask.Length * BitsPerDigit,
            // Bytes need an even number of digits. The reader compares only the bits of the mask itself.
            maskData = Convert.FromHexString(Mask.Length % 2 == 0 ? Mask : Mask + "0")
        };
    }

    /// <summary>
    /// The reader takes at most 255 bits, which is 63 whole digits.
    /// </summary>
    [GeneratedRegex(@"\A[0-9A-Fa-f]{1,63}\z")]
    private static partial Regex ValidMask();
}
