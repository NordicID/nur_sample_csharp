using csharp_dotnet_ui_sample.Tags;
using NurApiDotNet;
using NurApiDotNet.Exceptions;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks when the application may say that a tag did not do a command.
/// </summary>
public class TagErrorTest
{
    [Theory]
    [InlineData(NurApiErrors.NUR_ERROR_G2_TAG_NOT_SUPPORTED)]
    [InlineData(NurApiErrors.NUR_ERROR_G2_TAG_MEM_LOCKED)]
    public void IsSureAfterARefusal(int error)
    {
        Assert.True(TagError.IsRefusal(new NurApiException(error)));
    }

    [Theory]
    [InlineData(NurApiErrors.NUR_ERROR_G2_SELECT)] // a killed tag
    [InlineData(NurApiErrors.NUR_ERROR_G2_ACCESS)] // a tag with a new password
    [InlineData(NurApiErrors.NUR_ERROR_G2_WRITE)]
    [InlineData(NurApiErrors.NUR_ERROR_G2_TAG_INSUF_POWER)]
    [InlineData(NurApiErrors.NUR_ERROR_TR_NOT_CONNECTED)]
    public void IsNotSureWhenTheAnswerCanBeLost(int error)
    {
        Assert.False(TagError.IsRefusal(new NurApiException(error)));
    }
}
