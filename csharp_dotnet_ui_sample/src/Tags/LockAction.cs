using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Tags;

/// <summary>
/// What a lock command does with a <see cref="LockArea"/>.
/// </summary>
public enum LockAction
{
    Open = NurApi.LOCK_OPEN,
    /// <summary>Open, and it can never be locked.</summary>
    PermanentlyWritable = NurApi.LOCK_PERMAWRITE,
    /// <summary>Only with the access password.</summary>
    Secured = NurApi.LOCK_SECURED,
    /// <summary>Not even with the access password.</summary>
    PermanentlyLocked = NurApi.LOCK_PERMALOCK
}
