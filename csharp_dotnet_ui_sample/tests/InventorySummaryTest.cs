using csharp_dotnet_ui_sample.EventLog;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks how the events of an inventory are combined to lines.
/// </summary>
public class InventorySummaryTest
{
    private static readonly DateTime Start = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly InventorySummary _summary = new();

    [Fact]
    public void WritesALineWhenTheSecondIsOver()
    {
        Assert.Null(AddAfter(0));
        Assert.Null(AddAfter(999));
        Assert.Equal("Reads 15, rounds 6, collisions 3", AddAfter(1000));
    }

    [Fact]
    public void StartsAgainAfterALine()
    {
        AddAfter(0);
        AddAfter(1000);

        Assert.Null(AddAfter(1100));
        Assert.Equal("Reads 10, rounds 4, collisions 2", AddAfter(2100));
    }

    [Fact]
    public void WritesTheRestAtTheEnd()
    {
        AddAfter(0);

        Assert.Equal("Reads 5, rounds 2, collisions 1", _summary.End());
        Assert.Null(_summary.End());
    }

    private string? AddAfter(int milliseconds)
    {
        var data = new InventoryStreamData { tagsAdded = 5, roundsDone = 2, collisions = 1 };
        return _summary.Add(data, Start.AddMilliseconds(milliseconds));
    }
}
