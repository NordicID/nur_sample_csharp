using csharp_dotnet_ui_sample.Inventory;
using csharp_dotnet_ui_sample.Tags;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks how the filters are converted for the reader.
/// </summary>
public class TagFilterTest
{
    [Fact]
    public void ConvertsTheMask()
    {
        NurApi.InventoryExFilter filter = Assert.Single(TagFilter.ToNurFilters([Include("E28")]));

        Assert.Equal(NurApi.BANK_EPC, filter.bank);
        Assert.Equal(32u, filter.address);
        Assert.Equal(12, filter.maskBitLength);
        Assert.Equal([0xE2, 0x80], filter.maskData);
    }

    [Fact]
    public void ExcludesAfterIncluding()
    {
        NurApi.InventoryExFilter[] filters =
            TagFilter.ToNurFilters([Exclude("1"), Include("2"), Exclude("3"), Include("4")]);

        Assert.Equal([0x20, 0x40, 0x10, 0x30], filters.Select(filter => filter.maskData[0]));
        Assert.Equal(
            [NurApi.FACTION_0, NurApi.FACTION_1, NurApi.FACTION_5, NurApi.FACTION_5],
            filters.Select(filter => (int)filter.action));
        Assert.All(filters, filter => Assert.Equal(NurApi.SESSION_SL, filter.target));
    }

    [Fact]
    public void KeepsAllOthersIfItOnlyExcludes()
    {
        NurApi.InventoryExFilter[] filters = TagFilter.ToNurFilters([Exclude("1"), Exclude("2")]);

        Assert.Equal([NurApi.FACTION_4, NurApi.FACTION_5], filters.Select(filter => (int)filter.action));
    }

    private static TagFilter Include(string mask)
    {
        return new TagFilter(TagFilterMode.Include, NurApi.BANK_EPC, EpcBank.EpcStartBit, mask);
    }

    private static TagFilter Exclude(string mask)
    {
        return new TagFilter(TagFilterMode.Exclude, NurApi.BANK_EPC, EpcBank.EpcStartBit, mask);
    }
}
