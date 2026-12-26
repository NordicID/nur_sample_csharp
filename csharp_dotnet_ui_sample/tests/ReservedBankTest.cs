using csharp_dotnet_ui_sample.Tags;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks where the passwords are in the reserved memory bank.
/// </summary>
public class ReservedBankTest
{
    private readonly ReservedBank _bank = new([0x01, 0x02, 0x03, 0x04, 0x11, 0x22, 0x33, 0x44]);

    [Fact]
    public void HasTheKillPasswordFirst()
    {
        Assert.Equal(0x01020304u, _bank[TagPassword.Kill]);
        Assert.Equal(0x11223344u, _bank[TagPassword.Access]);
    }

    [Fact]
    public void ReplacesOneWord()
    {
        byte[] word = ReservedBank.WordOf(0xAABBCCDD, 1);

        ReservedBank changed = _bank.With(ReservedBank.AddressOf(TagPassword.Access) + 1, word);

        Assert.True(changed.Has(3, word));
        Assert.False(_bank.Has(3, word));
        Assert.Equal(0x1122CCDDu, changed[TagPassword.Access]);
        Assert.Equal(0x01020304u, changed[TagPassword.Kill]);
    }

    [Fact]
    public void DoesNotShowThePasswordsAsText()
    {
        Assert.DoesNotContain("1", _bank.ToString());
        Assert.DoesNotContain("1", new PasswordChange(0x11111111, false).ToString());
    }
}
