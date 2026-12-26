using csharp_dotnet_ui_sample.Reader;
using NurApiDotNet;
using NurApiDotNet.Exceptions;

namespace csharp_dotnet_ui_sample.Tags;

/// <summary>
/// Knowledge about the errors of the commands for tags.
/// </summary>
public static class TagError
{
    /// <summary>
    /// Explains to the user why a command failed, and what to do.
    /// </summary>
    public static string Explain(Exception exception)
    {
        return (exception as NurApiException)?.error switch
        {
            NurApiErrors.NUR_ERROR_NO_TAG or NurApiErrors.NUR_ERROR_G2_SELECT =>
                "The tag did not answer. Move it closer, or check what it is selected by.",
            NurApiErrors.NUR_ERROR_G2_ACCESS => "The tag did not give access. Check the access password.",
            NurApiErrors.NUR_ERROR_G2_TAG_MEM_OVERRUN => "The tag does not have this much memory.",
            NurApiErrors.NUR_ERROR_G2_TAG_NOT_SUPPORTED =>
                "The tag does not have this memory, or cannot do this with it.",
            NurApiErrors.NUR_ERROR_G2_TAG_MEM_LOCKED =>
                "The memory is locked. Enter the access password of the tag. If it is locked permanently, that does"
                + " not help.",
            NurApiErrors.NUR_ERROR_G2_WRITE or NurApiErrors.NUR_ERROR_G2_WR_PART
                or NurApiErrors.NUR_ERROR_G2_TAG_INSUF_POWER =>
                "The tag got too little power to write. Move it closer to the antenna.",
            NurApiErrors.NUR_ERROR_TR_NOT_CONNECTED => "The connection to the reader was lost.",
            _ => ReaderError.Describe(exception)
        };
    }

    /// <summary>
    /// Whether a command failed because the reader does not answer. Then the next one would only wait again.
    /// </summary>
    public static bool IsReaderGone(Exception exception)
    {
        return exception switch
        {
            TagException { InnerException: { } reason } => IsReaderGone(reason),
            TagException => false,
            NurApiTimeoutException or NurApiConnectionException => true,
            NurApiException nurApiException => nurApiException.error == NurApiErrors.NUR_ERROR_TR_NOT_CONNECTED,
            _ => true // an exception of the port or the socket, or of a session without a reader
        };
    }

    /// <summary>
    /// Whether the same command can succeed if it is sent again.
    /// </summary>
    public static bool CanSucceedLater(NurApiException exception)
    {
        return !IsReaderGone(exception) && exception.error is not (NurApiErrors.NUR_ERROR_G2_TAG_MEM_OVERRUN
            or NurApiErrors.NUR_ERROR_G2_TAG_MEM_LOCKED or NurApiErrors.NUR_ERROR_G2_TAG_NOT_SUPPORTED
            or NurApiErrors.NUR_ERROR_INVALID_PARAMETER);
    }

    /// <summary>
    /// Whether it is certain that the tag did not do the command: it never got it, or it refused. After any other error
    /// the tag can have done it, because only the answer can have been lost.
    /// </summary>
    public static bool IsRefusal(Exception exception)
    {
        return exception is NurApiException
        {
            error: NurApiErrors.NUR_ERROR_NO_TAG or NurApiErrors.NUR_ERROR_G2_SELECT or NurApiErrors.NUR_ERROR_G2_ACCESS
                or NurApiErrors.NUR_ERROR_G2_TAG_MEM_OVERRUN or NurApiErrors.NUR_ERROR_G2_TAG_MEM_LOCKED
                or NurApiErrors.NUR_ERROR_G2_TAG_NOT_SUPPORTED or NurApiErrors.NUR_ERROR_INVALID_PARAMETER
        };
    }
}
