using csharp_dotnet_ui_sample.Inventory;
using static csharp_dotnet_ui_sample.Tests.TestTags;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks how the EPC and the TID of FastID are separated.
/// </summary>
public class TagIdentityTest
{
    [Theory]
    [InlineData(EpcA + TidA, 0x6000, EpcA, TidA, 0x3000)] // the tag counts the TID in the PC
    [InlineData(EpcA + TidA, 0x3000, EpcA, TidA, 0x3000)] // the tag does not count it
    [InlineData("11223344" + TidA, 0x4234, "11223344", TidA, 0x1234)] // the other bits of the PC stay
    [InlineData(EpcA, 0x3000, EpcA, "", 0x3000)] // a tag that does not support FastID
    [InlineData(EpcA + EpcB, 0x6000, EpcA + EpcB, "", 0x6000)] // a long EPC
    [InlineData(TidA, 0x3000, TidA, "", 0x3000)] // an EPC that looks like a TID
    public void SeparatesTheTidWithFastId(string received, int receivedPc, string epc, string tid, int pc)
    {
        TagIdentity identity = TagIdentity.Of(Create(received, pc: (ushort)receivedPc), fastId: true);

        Assert.Equal(new TagIdentity(epc, tid, (ushort)pc), identity);
    }

    [Fact]
    public void ChangesNothingWithoutFastId()
    {
        TagIdentity identity = TagIdentity.Of(Create(EpcA + TidA, pc: 0x6000), fastId: false);

        Assert.Equal(new TagIdentity(EpcA + TidA, "", 0x6000), identity);
    }
}
