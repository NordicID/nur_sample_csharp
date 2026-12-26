using CommunityToolkit.Mvvm.ComponentModel;
using csharp_dotnet_ui_sample.Tags;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// A mask as the user types it: digits, and where they must be in the memory of a tag.
/// </summary>
public partial class MaskInput : ObservableObject
{
    /// <param name="bank">The memory bank at first.</param>
    public MaskInput(int bank)
    {
        Bank = bank;
    }

    /// <summary>
    /// One of the NurApi.BANK values.
    /// </summary>
    [ObservableProperty]
    public partial int Bank { get; set; }

    [ObservableProperty]
    public partial int StartBit { get; set; }

    /// <summary>
    /// The mask as hexadecimal.
    /// </summary>
    [ObservableProperty]
    public partial string Digits { get; set; } = "";

    partial void OnBankChanged(int value)
    {
        StartBit = value == NurApi.BANK_EPC ? EpcBank.EpcStartBit : 0;
    }
}
