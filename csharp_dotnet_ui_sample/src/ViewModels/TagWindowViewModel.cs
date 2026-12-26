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
    /// <param name="epcGone">Gets an EPC when the tag does not have it any more, or is killed.</param>
    public TagWindowViewModel(ReaderSession session, TagRecord record, AskUser ask, Action<string> epcGone)
    {
        Tag = new OpenTag(session, record);
        Identity = new TagIdentityViewModel(Tag, ask, epcGone);
        Memory = new TagMemoryViewModel(Tag);
        Signal = new TagSignalViewModel(Tag);
        Security = new TagSecurityViewModel(Tag, ask, epcGone);
    }

    public OpenTag Tag { get; }

    public TagIdentityViewModel Identity { get; }

    public TagMemoryViewModel Memory { get; }

    public TagSignalViewModel Signal { get; }

    public TagSecurityViewModel Security { get; }
}
