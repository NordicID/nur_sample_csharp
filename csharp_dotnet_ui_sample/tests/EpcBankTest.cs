using csharp_dotnet_ui_sample.Tags;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks the length of the EPC in the PC word.
/// </summary>
public class EpcBankTest
{
    private static readonly byte[] EpcA = Convert.FromHexString(TestTags.EpcA);

    [Fact]
    public void FindsTheEpcAfterThePc()
    {
        Assert.True(EpcBank.HasEpc([0x30, 0x00, .. EpcA], EpcA));
        Assert.False(EpcBank.HasEpc([0x30, 0x00, .. EpcA], Convert.FromHexString(TestTags.EpcB)));
    }

    [Fact]
    public void ALongerEpcWithTheSameStartIsAnotherOne()
    {
        Assert.False(EpcBank.HasEpc([0x40, 0x00, .. EpcA], EpcA)); // 8 words, but only 6 have been read
    }

    [Theory]
    [InlineData("1122", 0x0F)] // 1 word: 00001 before the 3 bits that stay
    [InlineData("11223344", 0x17)]
    [InlineData(TestTags.EpcA, 0x37)]
    public void PutsTheNewLengthInThePcAndKeepsTheRest(string epc, byte firstPcByte)
    {
        byte[] newEpc = Convert.FromHexString(epc);

        byte[] pcAndEpc = EpcBank.WithPc([0xFF, 0xA5], newEpc);

        Assert.Equal([firstPcByte, 0xA5, .. newEpc], pcAndEpc);
        Assert.True(EpcBank.HasEpc(pcAndEpc, newEpc));
    }
}
