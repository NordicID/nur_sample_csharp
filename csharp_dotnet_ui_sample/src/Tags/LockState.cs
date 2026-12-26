namespace csharp_dotnet_ui_sample.Tags;

/// <summary>
/// What was found out about the lock of a <see cref="LockArea"/>. A tag cannot tell whether an open area is permanently
/// writable.
/// </summary>
public enum LockState
{
    /// <summary>The tag does not have this memory.</summary>
    Missing,
    /// <summary>Usable without a password.</summary>
    Open,
    /// <summary>Usable with the access password.</summary>
    Secured,
    /// <summary>Not usable even with the access password.</summary>
    PermanentlyLocked,
    /// <summary>Not usable without a password. The access password was not given, so it can be locked permanently.</summary>
    Locked,
    /// <summary>The tag answered, but trying to use this memory failed for another reason than a lock.</summary>
    Unknown
}
