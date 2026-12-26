using csharp_dotnet_ui_sample.Inventory;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// An antenna of the reader, and whether it is in use.
/// </summary>
public sealed class AntennaChoice(ReaderSettings settings, int number, string name)
{
    private readonly uint _bit = 1u << number;

    public string Name { get; } = name;

    public bool IsUsed
    {
        get => (settings.AntennaMask & _bit) != 0;
        set => settings.AntennaMask = value ? settings.AntennaMask | _bit : settings.AntennaMask & ~_bit;
    }
}
