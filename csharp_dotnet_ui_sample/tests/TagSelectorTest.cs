using csharp_dotnet_ui_sample.Tags;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks what the reader selects a tag by.
/// </summary>
public class TagSelectorTest
{
    private static readonly byte[] Pc = [0x30, 0x00];
    private static readonly byte[] Epc = Convert.FromHexString(TestTags.EpcA);
    private static readonly byte[] Serial = Convert.FromHexString(TestTags.TidA);
    private static readonly TagId WithSerial = new(Pc, Epc, [.. Serial, 0xAA, 0xBB]); // the chip has more after it
    private static readonly TagId WithoutSerial = new(Pc, Epc, [0xE2, 0x00, 0x34, 0x12]);

    [Fact]
    public void SelectsByTheSerialNumberIfThereIsOne()
    {
        TagSelector selector = TagSelector.SafestFor(WithSerial);
        TagSelection selection = selector.SelectionFor(WithSerial);

        Assert.Equal(NurApi.BANK_TID, selection.Bank);
        Assert.Equal(0, selection.StartBit);
        Assert.Equal(96, selection.Mask.Bits);
        Assert.Equal(Serial, selection.Mask.Data);
        Assert.False(selector.DependsOnEpc);
    }

    [Fact]
    public void SelectsByThePcAndTheEpcWithoutASerialNumber()
    {
        TagSelector selector = TagSelector.SafestFor(WithoutSerial);
        TagSelection selection = selector.SelectionFor(WithoutSerial);

        Assert.Equal(NurApi.BANK_EPC, selection.Bank);
        Assert.Equal(16, selection.StartBit);
        Assert.Equal([.. Pc, .. Epc], selection.Mask.Data);
        Assert.True(selector.DependsOnEpc);
    }

    [Fact]
    public void DoesNotSelectByATidThatOtherTagsHaveToo()
    {
        Assert.Throws<FormatException>(() => new TagSelector(TagSelectorKind.Tid).SelectionFor(WithoutSerial));
    }

    [Fact]
    public void SelectsByACustomMask()
    {
        var selector = new TagSelector(TagSelectorKind.CustomMask, NurApi.BANK_USER, 8, "ABC");
        TagSelection selection = selector.SelectionFor(WithSerial);

        Assert.Equal(NurApi.BANK_USER, selection.Bank);
        Assert.Equal(8, selection.StartBit);
        Assert.Equal(12, selection.Mask.Bits);
        Assert.False(selector.DependsOnEpc);
        Assert.True((selector with { Bank = NurApi.BANK_EPC }).DependsOnEpc);
    }
}
