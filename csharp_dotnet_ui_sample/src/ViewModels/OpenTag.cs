using CommunityToolkit.Mvvm.ComponentModel;
using csharp_dotnet_ui_sample.Inventory;
using csharp_dotnet_ui_sample.Reader;
using csharp_dotnet_ui_sample.Tags;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// The tag of a tag window: how it is selected, and its access password. The pages of the window send their commands
/// for the tag through this class.
/// </summary>
public partial class OpenTag : ObservableObject
{
    private static readonly IReadOnlyList<Choice> AllSelectors =
    [
        new((int)TagSelectorKind.Tid, "TID"),
        new((int)TagSelectorKind.Epc, "EPC"),
        new((int)TagSelectorKind.CustomMask, "Custom mask")
    ];
    private static readonly IReadOnlyList<Choice> SelectorsWithoutTid = AllSelectors.Skip(1).ToList();

    private readonly ReaderSession _session;

    public OpenTag(ReaderSession session, TagRecord record)
    {
        _session = session;
        Record = record;
        Epc = record.Identity.Epc;
    }

    /// <summary>
    /// The passwords in the memory of the tag are not the same any more.
    /// </summary>
    public event Action? PasswordsChanged;

    /// <summary>
    /// What the inventory has found out about the tag.
    /// </summary>
    public TagRecord Record { get; }

    /// <summary>
    /// The EPC as hexadecimal. It changes when a new one is written.
    /// </summary>
    [ObservableProperty]
    public partial string Epc { get; private set; }

    /// <summary>
    /// The identified tag, or null until it has answered for the first time. All commands use the same one, see
    /// <see cref="TagAccess"/>.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectorChoices))]
    public partial TagId? Id { get; private set; }

    /// <summary>
    /// True while a command runs. Its result can be important, so the window stays open until then.
    /// </summary>
    [ObservableProperty]
    public partial bool IsBusy { get; private set; }

    /// <summary>
    /// The access password as the user has typed it. It is a secret, so it must not be written to a log.
    /// </summary>
    [ObservableProperty]
    public partial string AccessPassword { get; set; } = "";

    /// <summary>
    /// The ways to select this tag.
    /// </summary>
    public IReadOnlyList<Choice> SelectorChoices => Id switch
    {
        null => [],
        { HasSerialNumber: true } => AllSelectors,
        _ => SelectorsWithoutTid // other tags can have the same TID
    };

    /// <summary>
    /// One of the <see cref="TagSelectorKind"/> values, or null until the tag is identified.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCustomMask), nameof(SelectorHelp))]
    public partial int? SelectorKind { get; set; }

    /// <summary>
    /// What the tag is selected by, if the user chooses that.
    /// </summary>
    public MaskInput CustomMask { get; } = new(NurApi.BANK_TID);

    public bool HasCustomMask => (TagSelectorKind?)SelectorKind == TagSelectorKind.CustomMask;

    public string SelectorHelp => (TagSelectorKind?)SelectorKind switch
    {
        null => "",
        TagSelectorKind.Tid => "The serial number in the TID is different on each tag, and never changes.",
        TagSelectorKind.Epc => "Another tag can have the same EPC. Keep other tags away when you write.",
        _ => "The reader uses any tag that matches the mask. Keep other tags that match away when you write."
    };

    /// <summary>
    /// Whether writing a new EPC can make the reader lose the tag on the way.
    /// </summary>
    public bool CanLoseTagWithNewEpc => Id is { HasSerialNumber: false } && Selector!.DependsOnEpc;

    /// <summary>
    /// A warning before a write, if the reader cannot be sure which tag it is. Otherwise empty.
    /// </summary>
    public string OtherTagsWarning => Id is { HasSerialNumber: false }
        ? "\n\nThis tag has no serial number, so another tag of the same type can be taken for it. Keep all others away."
        : "";

    private TagSelector? Selector =>
        SelectorKind is { } kind
            ? new TagSelector((TagSelectorKind)kind, CustomMask.Bank, CustomMask.StartBit, CustomMask.Digits)
            : null;

    /// <summary>
    /// Finds the tag and reads what the commands need to select it.
    /// </summary>
    public async Task<TagId> IdentifyAsync()
    {
        IsBusy = true;
        try
        {
            byte[] epc = Convert.FromHexString(Record.Identity.Epc);
            byte[] tid = Convert.FromHexString(Record.Identity.Tid);
            Id = await _session.RunAsync(api => TagAccess.Identify(api, epc, tid));
            SelectorKind = (int)TagSelector.SafestFor(Id).Kind;
            return Id;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Runs a command for the tag, selected as the user wants. Identifies the tag first, if that is not done yet.
    /// </summary>
    /// <exception cref="Exception">The command failed. <see cref="TagError.Explain"/> has a text for the user.
    /// </exception>
    public Task<T> RunAsync<T>(Func<TagAccess, T> command)
    {
        return RunAsync((api, tag, selector, password) => command(new TagAccess(api, tag, selector, password)));
    }

    /// <summary>
    /// Runs a command that can do permanent harm. It does not use the selection of the user, see
    /// <see cref="TagSecurity"/>.
    /// </summary>
    /// <exception cref="Exception">The command failed. <see cref="TagError.Explain"/> has a text for the user.
    /// </exception>
    public Task<T> RunSecurityAsync<T>(Func<TagSecurity, T> command)
    {
        return RunAsync((api, tag, _, password) => command(new TagSecurity(api, tag, password)));
    }

    /// <inheritdoc cref="RunSecurityAsync{T}"/>
    public Task RunSecurityAsync(Action<TagSecurity> command)
    {
        return RunSecurityAsync(security =>
        {
            command(security);
            return true;
        });
    }

    private async Task<T> RunAsync<T>(Func<NurApi, TagId, TagSelector, uint, T> command)
    {
        uint password = TagInput.ParsePassword(AccessPassword);
        TagId tag = Id ?? await IdentifyAsync();
        TagSelector selector = Selector!; // not null any more when the tag is identified
        IsBusy = true;
        try
        {
            return await _session.RunAsync(api => command(api, tag, selector, password));
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Measures the signal strength of the identified tag once, in dBm. This does not make the tag busy, so the user can
    /// go on using the window.
    /// </summary>
    public Task<int> MeasureRssiAsync()
    {
        TagId tag = Id!;
        TagSelector selector = Selector!;
        return _session.RunAsync(api => new TagAccess(api, tag, selector, password: 0).MeasureRssi());
    }

    /// <summary>
    /// Shows that the tag has got new passwords.
    /// </summary>
    public void SetNewPasswords(uint accessPassword)
    {
        AccessPassword = accessPassword == 0 ? "" : $"0x{accessPassword:X8}";
        PasswordsChanged?.Invoke();
    }

    /// <summary>
    /// Shows that the tag has got a new EPC.
    /// </summary>
    public void SetNewId(TagId tag)
    {
        Id = tag;
        Epc = Convert.ToHexString(tag.Epc);
    }
}
