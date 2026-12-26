namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// Some words of tag memory that are shown side by side.
/// </summary>
/// <param name="Address">The address of the first word.</param>
/// <param name="Words">The words.</param>
public sealed record MemoryRow(int Address, IReadOnlyList<MemoryWord> Words);
