namespace csharp_dotnet_ui_sample.EventLog;

/// <summary>
/// A line of the event log.
/// </summary>
/// <param name="Time">When it happened, in local time.</param>
/// <param name="Type">The kind of the event.</param>
/// <param name="Text">What happened, as a text for the user.</param>
public sealed record EventEntry(DateTime Time, EventType Type, string Text)
{
    public string TypeName => NameOf(Type);

    /// <summary>
    /// The name of a type for the user.
    /// </summary>
    public static string NameOf(EventType type)
    {
        return type == EventType.Gpio ? "GPIO" : type.ToString();
    }
}
