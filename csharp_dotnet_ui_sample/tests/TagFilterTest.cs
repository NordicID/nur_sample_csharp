using csharp_dotnet_ui_sample.Inventory;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks how the filters are converted for the reader.
/// </summary>
public class TagFilterTest
{
    [Theory]
    [InlineData("E280", 16, new byte[] { 0xE2, 0x80 })]
    [InlineData("e28", 12, new byte[] { 0xE2, 0x80 })]
    [InlineData("3", 4, new byte[] { 0x30 })]
    public void ConvertsTheMask(string mask, int bits, byte[] data)
    {
        NurApi.InventoryExFilter filter = Assert.Single(TagFilter.ToNurFilters([Include(mask)]));

        Assert.Equal(NurApi.BANK_EPC, filter.bank);
        Assert.Equal(32u, filter.address);
        Assert.Equal(bits, filter.maskBitLength);
        Assert.Equal(data, filter.maskData);
    }

    [Fact]
    public void AcceptsTheLongestMask()
    {
        NurApi.InventoryExFilter filter = Assert.Single(TagFilter.ToNurFilters([Include(new string('A', 63))]));

        Assert.Equal(252, filter.maskBitLength);
        Assert.Equal(32, filter.maskData.Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("E2 80")]
    [InlineData("0xE2")]
    [InlineData("E28G")]
    [InlineData("E280\n")]
    public void RefusesAMaskThatIsNotHexadecimal(string mask)
    {
        Assert.Throws<FormatException>(() => Include(mask));
    }

    [Fact]
    public void RefusesAMaskThatIsTooLong()
    {
        Assert.Throws<FormatException>(() => Include(new string('A', 64)));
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
        return new TagFilter(TagFilterMode.Include, NurApi.BANK_EPC, TagFilter.EpcStartBit, mask);
    }

    private static TagFilter Exclude(string mask)
    {
        return new TagFilter(TagFilterMode.Exclude, NurApi.BANK_EPC, TagFilter.EpcStartBit, mask);
    }
}
