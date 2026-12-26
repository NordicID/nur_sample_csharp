namespace csharp_dotnet_ui_sample.Tags;

/// <summary>
/// A command for a tag failed. The message is for the user.
/// </summary>
/// <param name="message">What happened, and what to do.</param>
/// <param name="canHaveChangedTag">Whether the tag can have other data now than before.</param>
/// <param name="reason">The failure of NurApi, if there was one.</param>
public sealed class TagException(string message, bool canHaveChangedTag = false, Exception? reason = null)
    : Exception(message, reason)
{
    public bool CanHaveChangedTag { get; } = canHaveChangedTag;
}
