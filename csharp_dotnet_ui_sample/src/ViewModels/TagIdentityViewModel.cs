using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using csharp_dotnet_ui_sample.Inventory;
using csharp_dotnet_ui_sample.Tags;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// The page that shows which tag this is, and writes a new EPC.
/// </summary>
public partial class TagIdentityViewModel : TagPage
{
    private readonly AskUser _ask;
    private readonly Action<string> _epcReplaced;

    /// <param name="tag">The tag of the window.</param>
    /// <param name="ask">Asks before the EPC is written.</param>
    /// <param name="epcReplaced">Gets the old EPC when the tag has got a new one.</param>
    public TagIdentityViewModel(OpenTag tag, AskUser ask, Action<string> epcReplaced) : base(tag)
    {
        _ask = ask;
        _epcReplaced = epcReplaced;
        NewEpc = tag.Epc;
        TidText = tag.Record.Identity.Tid;
        PcText = tag.Record.Identity.Pc.ToString("X4");
    }

    [ObservableProperty]
    public partial string TidText { get; private set; }

    [ObservableProperty]
    public partial string PcText { get; private set; }

    [ObservableProperty]
    public partial string NewEpc { get; set; }

    /// <summary>
    /// True if the tag did not answer.
    /// </summary>
    [ObservableProperty]
    public partial bool CanTryAgain { get; private set; }

    /// <summary>
    /// Identifies the tag.
    /// </summary>
    [RelayCommand]
    private async Task ReadAsync()
    {
        await TryAsync(async () =>
        {
            await Tag.IdentifyAsync();
            ShowIdentity();
            return null;
        });
        CanTryAgain = Tag.Id == null;
    }

    [RelayCommand]
    private async Task WriteEpcAsync()
    {
        byte[] newEpc;
        try
        {
            newEpc = TagInput.ParseEpc(NewEpc);
        }
        catch (FormatException e)
        {
            Message = null;
            Problem = e.Message;
            return;
        }
        string oldText = Tag.Epc;
        string newText = Convert.ToHexString(newEpc);
        if (newText == oldText)
        {
            Problem = null;
            Message = "The tag already has this EPC.";
            return;
        }
        string warning = Tag.CanLoseTagWithNewEpc
            ? "\n\nThe tag is selected by the EPC, which changes during the write. The reader can then lose the tag, and"
                + " leave a part of the new EPC on it."
            : "";
        if (!await _ask("Write EPC", $"Old EPC: {oldText}\nNew EPC: {newText}{warning}", "Write"))
        {
            return;
        }
        await TryAsync(async () =>
        {
            Tag.SetNewId(await Tag.RunAsync(access => access.WriteEpc(newEpc)));
            NewEpc = Tag.Epc;
            ShowIdentity();
            _epcReplaced(oldText);
            return "The tag has the new EPC.";
        });
    }

    private void ShowIdentity()
    {
        TidText = Convert.ToHexString(Tag.Id!.Tid);
        PcText = Convert.ToHexString(Tag.Id.Pc);
    }
}
