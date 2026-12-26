namespace csharp_dotnet_ui_sample.Inventory;

/// <summary>
/// Whether the inventory runs.
/// </summary>
/// <param name="Running">True while tags are read without a break.</param>
/// <param name="Problem">Why the last command failed, as a text for the user, or null.</param>
public sealed record InventoryStatus(bool Running, string? Problem = null);
