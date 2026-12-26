using NurApiDotNet;
using NurApiDotNet.Exceptions;

namespace csharp_dotnet_ui_sample.Reader;

/// <summary>
/// Explains to the user why a command to the reader failed.
/// </summary>
public static class ReaderError
{
    public static string Describe(Exception exception)
    {
        return exception switch
        {
            NurApiTimeoutException => "The reader did not answer.",
            NurApiException { error: not 0 } nurApiException => nurApiException.NurErrorMessage,
            // This message starts with a place in the source code of NurApi, which does not help a user.
            NurApiException => exception.Message[(exception.Message.IndexOf('|') + 1)..].Trim(),
            _ => exception.Message
        };
    }
}
