using NurApiDotNet;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// A value of a reader setting, and its name in a list.
/// </summary>
public sealed record Choice(int Value, string Label)
{
    public static IReadOnlyList<Choice> MemoryBanks { get; } =
        [new(NurApi.BANK_EPC, "EPC"), new(NurApi.BANK_TID, "TID"), new(NurApi.BANK_USER, "User")];
}
