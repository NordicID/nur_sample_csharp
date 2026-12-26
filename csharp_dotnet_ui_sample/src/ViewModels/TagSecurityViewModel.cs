using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using csharp_dotnet_ui_sample.Tags;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// The page that sets the passwords of the tag, locks its memory, and kills it.
/// </summary>
/// <remarks>
/// Each action asks first, and the question shows the EPC, because it is easy to have the window of a wrong tag open.
/// For what can never be undone, the user must also type the end of the EPC.
/// </remarks>
/// <param name="tag">The tag of the window.</param>
/// <param name="ask">Asks before each action.</param>
/// <param name="epcGone">Gets the EPC when the tag is killed.</param>
public partial class TagSecurityViewModel(OpenTag tag, AskUser ask, Action<string> epcGone) : TagPage(tag)
{
    private const int ProofLength = 4;

    public static IReadOnlyList<Choice> Areas { get; } =
    [
        new((int)LockArea.UserMemory, "User memory"),
        new((int)LockArea.Tid, "TID"),
        new((int)LockArea.Epc, "EPC"),
        new((int)LockArea.AccessPassword, "Access password"),
        new((int)LockArea.KillPassword, "Kill password")
    ];

    public static IReadOnlyList<Choice> Actions { get; } =
    [
        new((int)LockAction.Open, "Open"),
        new((int)LockAction.PermanentlyWritable, "Permanently writable"),
        new((int)LockAction.Secured, "Secured"),
        new((int)LockAction.PermanentlyLocked, "Permanently locked")
    ];

    [ObservableProperty]
    public partial string NewAccessPassword { get; set; } = "";

    [ObservableProperty]
    public partial string NewKillPassword { get; set; } = "";

    /// <summary>
    /// The password to kill the tag with.
    /// </summary>
    [ObservableProperty]
    public partial string KillPassword { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LockHelp))]
    public partial int Area { get; set; } = (int)LockArea.Epc;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LockHelp))]
    public partial int Action { get; set; } = (int)LockAction.Secured;

    /// <summary>
    /// What the chosen lock does.
    /// </summary>
    public string LockHelp
    {
        get
        {
            // Only the locks of the passwords also stop reading.
            string use = (LockArea)Area is LockArea.AccessPassword or LockArea.KillPassword ? "read and write" : "write";
            return (LockAction)Action switch
            {
                LockAction.Open => $"Everybody can {use} it.",
                LockAction.PermanentlyWritable => $"Everybody can {use} it, and it can never be locked again.",
                LockAction.Secured => $"Only somebody with the access password can {use} it.",
                _ => $"Nobody can ever {use} it again, not even with the access password."
            };
        }
    }

    /// <summary>
    /// What the last check of the locks found.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<TagLock> Locks { get; private set; } = [];

    [RelayCommand]
    private Task SetAccessPasswordAsync()
    {
        return SetPasswordAsync(TagPassword.Access, "access password", NewAccessPassword);
    }

    [RelayCommand]
    private Task SetKillPasswordAsync()
    {
        return SetPasswordAsync(TagPassword.Kill, "kill password", NewKillPassword);
    }

    private async Task SetPasswordAsync(TagPassword which, string name, string text)
    {
        if (!TryParse(() => TagInput.ParseNewPassword(text), out uint value))
        {
            return;
        }
        string question = (value == 0 ? $"The tag will have no {name} any more." : $"The tag will have a new {name}."
            + " Write it down, because it cannot be found out when it is locked.")
            + " Some tags have only one password for both uses. Then this also changes the other one.";
        if (!await AskAsync($"Set {name}", question, "Set"))
        {
            return;
        }
        await TryAsync(async () =>
        {
            PasswordChange change = await Tag.RunSecurityAsync(security => security.SetPassword(which, value));
            Tag.AccessPassword = change.AccessPassword == 0 ? "" : $"0x{change.AccessPassword:X8}";
            NewAccessPassword = NewKillPassword = "";
            string done = value == 0 ? $"The {name} is removed." : $"The tag has the new {name}.";
            return change.ChangedBoth
                ? done + " This tag has only one password for both uses, so the other one has changed too."
                : done;
        });
    }

    [RelayCommand]
    private async Task LockAsync()
    {
        var area = (LockArea)Area;
        var action = (LockAction)Action;
        bool isPermanent = TagSecurity.IsPermanent(action);
        string question = $"{LabelOf(Areas, Area)}: {LabelOf(Actions, Action)}\n{LockHelp}";
        if (isPermanent)
        {
            question += "\n\nThis can never be undone.";
        }
        if (area is LockArea.AccessPassword or LockArea.KillPassword)
        {
            question += "\n\nSome tags have only one password for both uses. Then this also locks the other one.";
        }
        if (!await AskAsync("Lock memory", question, "Lock", isPermanent))
        {
            return;
        }
        await TryAsync(async () =>
        {
            Locks = []; // they are not true any more
            await Tag.RunSecurityAsync(security =>
            {
                security.Lock(area, action);
                return true;
            });
            try
            {
                Locks = await ReadLocksAsync(); // some tags also lock another part than they were told
            }
            catch (Exception)
            {
                return "The tag accepted the lock, but it could not be checked. Select Check locks to see what it did.";
            }
            return "The tag accepted the lock. The list shows how its memory is locked now.";
        });
    }

    [RelayCommand]
    private Task CheckLocksAsync()
    {
        Locks = [];
        return TryAsync(async () =>
        {
            Locks = await ReadLocksAsync();
            return null;
        });
    }

    private Task<List<TagLock>> ReadLocksAsync()
    {
        return Tag.RunSecurityAsync(security => Areas
            .Select(area => new TagLock(area.Label, TagLock.Describe(security.CheckLock((LockArea)area.Value))))
            .ToList());
    }

    [RelayCommand]
    private async Task KillAsync()
    {
        if (!TryParse(() => TagInput.ParseKillPassword(KillPassword), out uint password))
        {
            return;
        }
        if (!await AskAsync("Kill tag", "The tag will never answer again. This can never be undone.", "Kill",
            isPermanent: true))
        {
            return;
        }
        await TryAsync(async () =>
        {
            bool isConfirmed = await Tag.RunSecurityAsync(security => security.Kill(password));
            epcGone(Tag.Epc);
            return isConfirmed
                ? "The tag is killed. It does not answer any more."
                : "The tag does not answer any more, so it is most likely killed. The reader reported an error, so check"
                    + " the tag again close to the antenna.";
        });
    }

    [RelayCommand]
    private Task CheckTagAsync()
    {
        return TryAsync(async () => await Tag.RunSecurityAsync(security => security.Answers())
            ? "The tag answers, so it is not killed."
            : "The tag does not answer. It is killed, or out of range.");
    }

    private Task<bool> AskAsync(string title, string question, string button, bool isPermanent = false)
    {
        string warning = Tag.Id is { HasSerialNumber: false }
            ? "\n\nThis tag has no serial number. Keep all other tags with the same EPC away."
            : "";
        return ask(title, $"EPC: {Tag.Epc}\n\n{question}{warning}", button, isPermanent ? Tag.Epc[^ProofLength..] : null);
    }

    private static string LabelOf(IReadOnlyList<Choice> choices, int value)
    {
        return choices.First(choice => choice.Value == value).Label;
    }
}
