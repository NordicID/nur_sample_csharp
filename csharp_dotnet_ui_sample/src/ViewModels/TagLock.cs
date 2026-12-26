using csharp_dotnet_ui_sample.Tags;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// What was found out about the lock of a part of the memory, as texts for the user.
/// </summary>
public sealed record TagLock(string Area, string State)
{
    public static string Describe(LockState state)
    {
        return state switch
        {
            LockState.Missing => "The tag does not have it.",
            LockState.Open => "Open, or permanently writable. The tag cannot tell which.",
            LockState.Secured => "Secured with the access password.",
            LockState.PermanentlyLocked => "Permanently locked.",
            LockState.Unknown => "Not known, because the check failed. Move the tag closer and check again.",
            _ => "Locked. If the tag has an access password, enter it to see if this is permanent."
        };
    }
}
