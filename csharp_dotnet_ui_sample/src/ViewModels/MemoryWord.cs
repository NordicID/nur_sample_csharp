using CommunityToolkit.Mvvm.ComponentModel;
using csharp_dotnet_ui_sample.Tags;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// One word of tag memory, which the user can edit as hexadecimal digits.
/// </summary>
public partial class MemoryWord : ObservableObject
{
    private readonly string _original;

    /// <param name="address">Its place in the bank.</param>
    /// <param name="digits">What was read from the tag.</param>
    public MemoryWord(int address, string digits)
    {
        Name = $"Word {address}";
        _original = digits;
        Digits = digits;
    }

    /// <summary>
    /// The name for screen readers.
    /// </summary>
    public string Name { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsChanged), nameof(IsValid))]
    public partial string Digits { get; set; }

    public bool IsChanged => !Digits.Equals(_original, StringComparison.OrdinalIgnoreCase);

    public bool IsValid => Digits.Length == WordRange.WordDigits && Digits.All(char.IsAsciiHexDigit);
}
