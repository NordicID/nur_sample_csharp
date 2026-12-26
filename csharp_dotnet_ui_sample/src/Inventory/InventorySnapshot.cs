namespace csharp_dotnet_ui_sample.Inventory;

/// <summary>
/// The tags, in the order in which they were found, and the statistics at one moment.
/// </summary>
public sealed record InventorySnapshot(IReadOnlyList<TagRecord> Tags, InventoryStatistics Statistics);

/// <summary>
/// Statistics of the inventory.
/// </summary>
public sealed record InventoryStatistics
{
    /// <summary>
    /// How many times any tag has been read.
    /// </summary>
    public int Reads { get; init; }

    /// <summary>
    /// The inventory rounds of the reader.
    /// </summary>
    public int Rounds { get; init; }

    /// <summary>
    /// The tags in the last result of the reader.
    /// </summary>
    public int TagsInLastResult { get; init; }

    /// <summary>
    /// How many times tags answered at the same time, in the last result.
    /// </summary>
    public int Collisions { get; init; }

    /// <summary>
    /// The Q value that the reader used last.
    /// </summary>
    public int Q { get; init; }

    /// <summary>
    /// Reads per second during the last two seconds.
    /// </summary>
    public double TagsPerSecond { get; init; }

    /// <summary>
    /// Reads per second during the whole inventory.
    /// </summary>
    public double AverageTagsPerSecond { get; init; }

    /// <summary>
    /// The highest value of <see cref="TagsPerSecond"/>.
    /// </summary>
    public double TopTagsPerSecond { get; init; }

    /// <summary>
    /// How long the inventory has run.
    /// </summary>
    public TimeSpan Elapsed { get; init; }

    /// <summary>
    /// How long the inventory had run when it found the last new tag.
    /// </summary>
    public TimeSpan AllFoundIn { get; init; }
}
