using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using csharp_dotnet_ui_sample.Tags;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// The page that reads any memory bank of the tag, and writes the user memory.
/// </summary>
public partial class TagMemoryViewModel : TagPage
{
    private const int WordsPerRow = 8;

    /// <summary>
    /// The content of the bank when it was read.
    /// </summary>
    private byte[] _original = [];

    public TagMemoryViewModel(OpenTag tag) : base(tag)
    {
        tag.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(OpenTag.Epc))
            {
                ClearIf(NurApi.BANK_EPC);
            }
        };
        tag.PasswordsChanged += () => ClearIf(NurApi.BANK_PASSWD);
    }

    public static IReadOnlyList<Choice> Banks { get; } = [new(NurApi.BANK_PASSWD, "Reserved"), .. Choice.MemoryBanks];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BankHelp), nameof(CanEdit))]
    public partial int Bank { get; set; } = NurApi.BANK_USER;

    public string BankHelp => Bank switch
    {
        NurApi.BANK_PASSWD => "The kill password in words 0 and 1, and the access password in words 2 and 3.",
        NurApi.BANK_EPC => "The checksum in word 0, the PC in word 1, and then the EPC. Write the EPC on the Identity"
            + " page.",
        NurApi.BANK_TID => "The type and the serial number of the chip. It cannot be changed.",
        _ => "Free for any use. Many tags do not have it."
    };

    /// <summary>
    /// The other banks have their own commands, or cannot be changed.
    /// </summary>
    public bool CanEdit => Bank == NurApi.BANK_USER;

    /// <summary>
    /// The content of the bank, or nothing until it is read.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(WriteCommand))]
    public partial IReadOnlyList<MemoryRow> Rows { get; private set; } = [];

    private IEnumerable<MemoryWord> Words => Rows.SelectMany(row => row.Words);

    [RelayCommand]
    private Task ReadAsync()
    {
        return TryAsync(async () =>
        {
            int bank = Bank;
            byte[] content = await Tag.RunAsync(access => access.Read(bank));
            Show(content);
            return content.Length == 0
                ? "The tag does not have this memory bank."
                : $"{content.Length / WordRange.WordBytes} words read.";
        });
    }

    [RelayCommand(CanExecute = nameof(CanWrite))]
    private Task WriteAsync()
    {
        int bank = Bank;
        byte[] before = _original;
        byte[] after = Convert.FromHexString(string.Concat(Words.Select(word => word.Digits)));
        return TryAsync(async () =>
        {
            try
            {
                await Tag.RunAsync(access =>
                {
                    access.Write(bank, before, after);
                    return true;
                });
            }
            catch (TagException e) when (e.CanHaveChangedTag && !TagError.IsReaderGone(e))
            {
                await ShowIfPossibleAsync(bank);
                throw; // the message tells which words were written
            }
            Show(after);
            return "The changes are on the tag.";
        });
    }

    private bool CanWrite()
    {
        return CanEdit && Words.All(word => word.IsValid) && Words.Any(word => word.IsChanged);
    }

    /// <summary>
    /// Shows what the tag has after a failure.
    /// </summary>
    private async Task ShowIfPossibleAsync(int bank)
    {
        try
        {
            Show(await Tag.RunAsync(access => access.Read(bank)));
        }
        catch (Exception)
        {
            // The page then still shows what the user has typed, and the caller tells about the first failure.
        }
    }

    private void Show(byte[] content)
    {
        _original = content;
        var words = content.Chunk(WordRange.WordBytes)
            .Select((bytes, address) => new MemoryWord(address, Convert.ToHexString(bytes)))
            .ToList();
        foreach (MemoryWord word in words)
        {
            word.PropertyChanged += (_, _) => WriteCommand.NotifyCanExecuteChanged();
        }
        Rows = words.Chunk(WordsPerRow).Select((row, i) => new MemoryRow(i * WordsPerRow, row)).ToList();
    }

    /// <summary>
    /// Forgets what was read from a bank that has other content now.
    /// </summary>
    private void ClearIf(int bank)
    {
        if (Bank == bank)
        {
            Clear();
        }
    }

    private void Clear()
    {
        Show([]);
        Message = Problem = null;
    }

    partial void OnBankChanged(int value)
    {
        Clear();
    }
}
