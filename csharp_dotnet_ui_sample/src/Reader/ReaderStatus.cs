namespace csharp_dotnet_ui_sample.Reader;

/// <summary>
/// The steps of a connection.
/// </summary>
public enum ReaderState
{
    Disconnected,
    Connecting,
    Connected,
    Reconnecting
}

/// <summary>
/// What is known about the connection at one moment.
/// </summary>
/// <param name="State">The step of the connection.</param>
/// <param name="Address">The reader of the latest attempt to connect, or null if there has not been any.</param>
/// <param name="Details">The connected reader. It is null in all other states.</param>
/// <param name="Problem">What went wrong, as a text for the user, or null.</param>
public sealed record ReaderStatus(
    ReaderState State, ReaderAddress? Address = null, ReaderDetails? Details = null, string? Problem = null)
{
    /// <summary>
    /// The state for the user.
    /// </summary>
    public string StateText => State switch
    {
        ReaderState.Connecting => "Connecting…",
        ReaderState.Reconnecting => "Reconnecting…",
        _ => State.ToString()
    };
}
