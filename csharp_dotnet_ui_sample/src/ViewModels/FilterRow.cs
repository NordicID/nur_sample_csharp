using CommunityToolkit.Mvvm.ComponentModel;
using csharp_dotnet_ui_sample.Inventory;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// The controls of one filter.
/// </summary>
public partial class FilterRow : ObservableObject
{
    public static IReadOnlyList<TagFilterMode> Modes { get; } = Enum.GetValues<TagFilterMode>();

    [ObservableProperty]
    public partial TagFilterMode Mode { get; set; }

    public MaskInput Mask { get; } = new(NurApi.BANK_EPC);

    /// <exception cref="FormatException">The mask is not valid. The message is for the user.</exception>
    public TagFilter ToFilter()
    {
        return new TagFilter(Mode, Mask.Bank, Mask.StartBit, Mask.Digits);
    }
}
