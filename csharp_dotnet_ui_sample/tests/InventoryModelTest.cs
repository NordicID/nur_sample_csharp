using csharp_dotnet_ui_sample.Inventory;
using static csharp_dotnet_ui_sample.Tests.TestTags;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Checks the tags and the statistics that the inventory collects.
/// </summary>
public class InventoryModelTest
{
    private readonly InventoryModel _model = new();

    [Fact]
    public void CombinesTheReadsOfATag()
    {
        _model.Start(false, At(1));
        _model.Add([Create(EpcA, -50)], 1, 0, 4, At(1.1));
        _model.Add([Create(EpcA, -56, reads: 2), Create(EpcB, -70)], 1, 0, 4, At(1.2));
        _model.Add([Create(EpcA, -44)], 1, 0, 4, At(1.3));

        IReadOnlyList<TagRecord> tags = _model.Snapshot(At(1.3)).Tags;
        Assert.Equal([EpcA, EpcB], tags.Select(tag => tag.Identity.Epc));
        Assert.Equal(4, tags[0].Reads);
        Assert.Equal(-44, tags[0].Rssi);
        Assert.Equal((-50 - 56 - 56 - 44) / 4.0, tags[0].AverageRssi, 3);
        Assert.Equal(-56, tags[0].MinRssi);
        Assert.Equal(-44, tags[0].MaxRssi);
        Assert.Equal(At(1.3), tags[0].LastSeenUtc);
    }

    [Fact]
    public void AddsAndKeepsTheTid()
    {
        _model.Start(false, At(0));
        _model.Add([Create(EpcA)], 1, 0, 4, At(0.1));
        _model.Start(true, At(1));
        _model.Add([Create(EpcA + TidA)], 1, 0, 4, At(1.1));
        _model.Add([Create(EpcA)], 1, 0, 4, At(1.2));

        TagRecord tag = Assert.Single(_model.Snapshot(At(1.2)).Tags);
        Assert.Equal(TidA, tag.Identity.Tid);
    }

    [Fact]
    public void ForgetsOneTag()
    {
        _model.Start(false, At(0));
        _model.Add([Create(EpcA), Create(EpcB), Create(TidA)], 1, 0, 4, At(0.1));

        _model.Remove(EpcA);
        _model.Remove(EpcA); // it is not there any more
        _model.Add([Create(EpcB), Create(TidA), Create(EpcA)], 1, 0, 4, At(0.2));

        IReadOnlyList<TagRecord> tags = _model.Snapshot(At(0.2)).Tags;
        Assert.Equal([EpcB, TidA, EpcA], tags.Select(tag => tag.Identity.Epc));
        Assert.Equal([2, 2, 1], tags.Select(tag => tag.Reads));
    }

    [Fact]
    public void CalculatesTheSpeed()
    {
        _model.Start(false, At(0));
        for (int i = 1; i <= 40; i++)
        {
            _model.Add([Create(EpcA), Create(EpcB)], 1, 0, 4, At(i / 10.0));
        }

        InventoryStatistics atEnd = _model.Snapshot(At(4)).Statistics;
        Assert.Equal(20, atEnd.TagsPerSecond, 3);
        Assert.Equal(20, atEnd.AverageTagsPerSecond, 3);
        Assert.Equal(20, atEnd.TopTagsPerSecond, 3);

        InventoryStatistics laterWithoutTags = _model.Snapshot(At(8)).Statistics;
        Assert.Equal(0, laterWithoutTags.TagsPerSecond, 3);
        Assert.Equal(10, laterWithoutTags.AverageTagsPerSecond, 3);
        Assert.Equal(20, laterWithoutTags.TopTagsPerSecond, 3);
    }

    [Fact]
    public void CalculatesTheSpeedOfAShortInventory()
    {
        _model.Start(false, At(0));
        _model.Add([Create(EpcA, reads: 100)], 1, 0, 4, At(0.5));

        InventoryStatistics statistics = _model.Snapshot(At(0.5)).Statistics;
        Assert.Equal(200, statistics.TagsPerSecond, 3);
        Assert.Equal(200, statistics.AverageTagsPerSecond, 3);
        Assert.Equal(200, statistics.TopTagsPerSecond, 3);
    }

    [Fact]
    public void ClearDoesNotRaiseTheSpeed()
    {
        _model.Start(false, At(0));
        _model.Clear(At(5));
        _model.Add([Create(EpcA, reads: 10)], 1, 0, 4, At(5.001));

        Assert.Equal(200, _model.Snapshot(At(5.001)).Statistics.TopTagsPerSecond, 3);
    }

    [Fact]
    public void CountsOnlyTheTimeWhenRunning()
    {
        _model.Start(false, At(1));
        _model.Add([Create(EpcA)], 1, 0, 4, At(1.2));
        _model.Stop(At(2));
        _model.Start(false, At(10));
        _model.Add([Create(EpcA), Create(EpcB)], 2, 3, 5, At(10.5));
        _model.Stop(At(11));

        InventoryStatistics statistics = _model.Snapshot(At(20)).Statistics;
        Assert.Equal(TimeSpan.FromSeconds(2), statistics.Elapsed);
        Assert.Equal(TimeSpan.FromSeconds(1.5), statistics.AllFoundIn);
        Assert.Equal(3, statistics.Reads);
        Assert.Equal(3, statistics.Rounds);
        Assert.Equal(2, statistics.TagsInLastResult);
        Assert.Equal(3, statistics.Collisions);
        Assert.Equal(5, statistics.Q);
    }

    [Fact]
    public void ClearStartsAgainFromZero()
    {
        _model.Start(false, At(0));
        _model.Add([Create(EpcA)], 1, 1, 4, At(0.5));
        _model.Clear(At(1));

        InventorySnapshot snapshot = _model.Snapshot(At(1.2));
        Assert.Empty(snapshot.Tags);
        Assert.Equal(new InventoryStatistics { Elapsed = TimeSpan.FromSeconds(0.2) }, snapshot.Statistics);
    }

    [Fact]
    public void LeavesOutAResultThatComesAfterStop()
    {
        _model.Start(false, At(0));
        _model.Stop(At(1));
        _model.Add([Create(EpcA)], 1, 0, 4, At(1.1));

        Assert.Empty(_model.Snapshot(At(2)).Tags);
    }

    private static DateTime At(double seconds)
    {
        return DateTime.UnixEpoch.AddMilliseconds(seconds * 1000);
    }
}
