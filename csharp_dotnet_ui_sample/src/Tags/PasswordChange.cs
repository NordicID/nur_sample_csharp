namespace csharp_dotnet_ui_sample.Tags;

/// <summary>
/// What the tag has after a password was set.
/// </summary>
/// <remarks>
/// This is not a record, because the text of a record has all its values, and passwords must not get into a log.
/// </remarks>
public sealed class PasswordChange(uint accessPassword, bool changedBoth)
{
    /// <summary>
    /// The access password that the tag has now.
    /// </summary>
    public uint AccessPassword { get; } = accessPassword;

    /// <summary>
    /// True if the other password has changed too, because the chip has only one memory for both.
    /// </summary>
    public bool ChangedBoth { get; } = changedBoth;
}
