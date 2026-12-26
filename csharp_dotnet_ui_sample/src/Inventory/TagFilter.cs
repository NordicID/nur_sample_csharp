using csharp_dotnet_ui_sample.Tags;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Inventory;

/// <summary>
/// Limits the inventory to some of the tags, by the content of their memory.
/// </summary>
public sealed record TagFilter
{
    /// <param name="mode">What happens to the tags that match.</param>
    /// <param name="bank">One of the NurApi.BANK values, but not the bank of the passwords.</param>
    /// <param name="address">Where the mask starts in the bank, in bits. See also <see cref="EpcBank"/>.</param>
    /// <param name="mask">The content to compare with, as hexadecimal digits.</param>
    /// <exception cref="FormatException">The mask is not valid. The message is for the user.</exception>
    public TagFilter(TagFilterMode mode, int bank, int address, string mask)
    {
        Mode = mode;
        Bank = bank;
        Address = address;
        Mask = HexMask.Parse(mask);
    }

    public TagFilterMode Mode { get; }
    public int Bank { get; }
    public int Address { get; }
    public HexMask Mask { get; }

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
            maskBitLength = Mask.Bits,
            maskData = Mask.Data
        };
    }
}
