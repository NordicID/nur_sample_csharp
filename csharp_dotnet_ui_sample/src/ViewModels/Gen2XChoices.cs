namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// The names of the Gen2X settings. NurApi has no constants for their values, only the documentation of Gen2XConfig.
/// </summary>
public static class Gen2XChoices
{
    public static IReadOnlyList<Choice> InventoryModes { get; } =
        [new(0, "All Gen2 tags"), new(1, "Only Gen2X tags"), new(2, "Both, with Gen2X")];

    public static IReadOnlyList<Choice> ScanCodes { get; } =
        [new(1, "Antipodal"), new(2, "CC 1/2"), new(3, "CC 3/4")];

    public static IReadOnlyList<Choice> CollisionResolutions { get; } =
        [new(0, "ID32"), new(1, "ID16"), new(2, "StoredCRC"), new(3, "RN16")];

    public static IReadOnlyList<Choice> Protections { get; } =
        [new(0, "None"), new(1, "Parity"), new(2, "CRC5"), new(3, "CRC5+")];

    public static IReadOnlyList<Choice> IdTypes { get; } =
        [new(0, "No answer to ACK"), new(1, "TMN and TSN"), new(2, "Part"), new(3, "Full")];

    public static IReadOnlyList<Choice> Cryptos { get; } = [new(0, "All"), new(1, "Only S=1")];

    public static IReadOnlyList<Choice> AppIdSizes { get; } = [new(1, "24 bits"), new(2, "16 bits"), new(3, "8 bits")];
}
