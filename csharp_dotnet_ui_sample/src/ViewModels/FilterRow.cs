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

    [ObservableProperty]
    public partial int Bank { get; set; } = NurApi.BANK_EPC;

    [ObservableProperty]
    public partial int Address { get; set; } = TagFilter.EpcStartBit;

    [ObservableProperty]
    public partial string Mask { get; set; } = "";

    /// <exception cref="FormatException">The mask is not valid. The message is for the user.</exception>
    public TagFilter ToFilter()
    {
        return new TagFilter(Mode, Bank, Address, Mask.Trim());
    }

    partial void OnBankChanged(int value)
    {
        Address = value == NurApi.BANK_EPC ? TagFilter.EpcStartBit : 0;
    }
}
