using csharp_dotnet_ui_sample.Inventory;
using csharp_dotnet_ui_sample.Reader;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// The window of one tag, with its pages.
/// </summary>
public class TagWindowViewModel
{
    /// <param name="session">The connection to the reader.</param>
    /// <param name="record">What the inventory has found out about the tag.</param>
    /// <param name="ask">Asks the user in front of the tag window.</param>
    /// <param name="epcReplaced">Gets the old EPC when the tag has got a new one.</param>
    public TagWindowViewModel(ReaderSession session, TagRecord record, AskUser ask, Action<string> epcReplaced)
    {
        Tag = new OpenTag(session, record);
        Identity = new TagIdentityViewModel(Tag, ask, epcReplaced);
        Memory = new TagMemoryViewModel(Tag);
        Signal = new TagSignalViewModel(Tag);
    }

    public OpenTag Tag { get; }

    public TagIdentityViewModel Identity { get; }

    public TagMemoryViewModel Memory { get; }

    public TagSignalViewModel Signal { get; }
}
