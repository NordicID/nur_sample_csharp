using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Inventory;

/// <summary>
/// Collects the results of an inventory.
/// </summary>
/// <remarks>
/// The results come on a thread of NurApi many times a second, which is too often to update a window for each one. So
/// this class has no event. The window takes a <see cref="Snapshot"/> a few times a second instead.
/// The methods can be called from any thread. They take the current time, so that tests do not need to wait.
/// </remarks>
public sealed class InventoryModel
{
    private static readonly TimeSpan SpeedWindow = TimeSpan.FromSeconds(2);
    /// <summary>
    /// Shorter than any single inventory. After <see cref="Clear"/>, the next result can come almost at once, and
    /// without this limit its speed would be far too high.
    /// </summary>
    private static readonly TimeSpan ShortestSpeedWindow = TimeSpan.FromSeconds(0.05);

    private readonly Lock _lock = new();
    private readonly List<TagRecord> _tags = [];
    /// <summary>
    /// The place of each EPC in the list. Tags with the same EPC share a place, also if their TIDs differ, because a
    /// tag does not send its TID every time.
    /// </summary>
    private readonly Dictionary<string, int> _indexes = [];
    private readonly Queue<(DateTime Time, int Reads)> _recentResults = [];
    /// <summary>
    /// The statistics, without the values that depend on the current time.
    /// </summary>
    private InventoryStatistics _statistics = new();

    private bool _fastId;
    /// <summary>
    /// When the inventory was started, or null if it does not run.
    /// </summary>
    private DateTime? _startedAt;
    private TimeSpan _earlierRuns;

    /// <summary>
    /// Forgets the tags and the statistics. A running inventory goes on.
    /// </summary>
    public void Clear(DateTime utcNow)
    {
        lock (_lock)
        {
            _tags.Clear();
            _indexes.Clear();
            _recentResults.Clear();
            _statistics = new InventoryStatistics();
            _earlierRuns = TimeSpan.Zero;
            _startedAt = _startedAt == null ? null : utcNow;
        }
    }

    /// <summary>
    /// Forgets one tag. The statistics stay, because the tag was read.
    /// </summary>
    public void Remove(string epc)
    {
        lock (_lock)
        {
            if (!_indexes.Remove(epc, out int removed))
            {
                return;
            }
            _tags.RemoveAt(removed);
            for (int i = removed; i < _tags.Count; i++)
            {
                _indexes[_tags[i].Identity.Epc] = i;
            }
        }
    }

    /// <param name="fastId">Whether the reader uses FastID, see <see cref="TagIdentity"/>.</param>
    /// <param name="utcNow">The current time.</param>
    public void Start(bool fastId, DateTime utcNow)
    {
        lock (_lock)
        {
            _fastId = fastId;
            _startedAt = utcNow;
        }
    }

    public void Stop(DateTime utcNow)
    {
        lock (_lock)
        {
            _earlierRuns = Elapsed(utcNow);
            _startedAt = null;
            _recentResults.Clear();
        }
    }

    /// <summary>
    /// Adds one result of the reader. A result that comes after <see cref="Stop"/> is left out.
    /// </summary>
    public void Add(IReadOnlyCollection<NurApi.Tag> found, int rounds, int collisions, int q, DateTime utcNow)
    {
        lock (_lock)
        {
            if (_startedAt == null)
            {
                return;
            }
            foreach (NurApi.Tag tag in found)
            {
                AddTag(tag, utcNow);
            }
            int reads = found.Sum(tag => tag.UpdateCount);
            _recentResults.Enqueue((utcNow, reads));
            _statistics = _statistics with
            {
                Reads = _statistics.Reads + reads,
                Rounds = _statistics.Rounds + rounds,
                TagsInLastResult = found.Count,
                Collisions = collisions,
                Q = q,
                TopTagsPerSecond = Math.Max(_statistics.TopTagsPerSecond, TagsPerSecond(utcNow))
            };
        }
    }

    public InventorySnapshot Snapshot(DateTime utcNow)
    {
        lock (_lock)
        {
            TimeSpan elapsed = Elapsed(utcNow);
            return new InventorySnapshot([.. _tags], _statistics with
            {
                TagsPerSecond = TagsPerSecond(utcNow),
                AverageTagsPerSecond = elapsed == TimeSpan.Zero ? 0 : _statistics.Reads / elapsed.TotalSeconds,
                Elapsed = elapsed
            });
        }
    }

    private void AddTag(NurApi.Tag tag, DateTime utcNow)
    {
        TagIdentity identity = TagIdentity.Of(tag, _fastId);
        if (_indexes.TryGetValue(identity.Epc, out int index))
        {
            _tags[index] = _tags[index].SeenAgain(identity, tag, utcNow);
        }
        else
        {
            _indexes.Add(identity.Epc, _tags.Count);
            _tags.Add(TagRecord.First(identity, tag, utcNow));
            _statistics = _statistics with { AllFoundIn = Elapsed(utcNow) };
        }
    }

    private TimeSpan Elapsed(DateTime utcNow)
    {
        return _startedAt == null ? _earlierRuns : _earlierRuns + (utcNow - _startedAt.Value);
    }

    private double TagsPerSecond(DateTime utcNow)
    {
        if (_startedAt == null)
        {
            return 0;
        }
        while (_recentResults.TryPeek(out var oldest) && oldest.Time <= utcNow - SpeedWindow)
        {
            _recentResults.Dequeue();
        }
        double seconds = Math.Clamp(
            (utcNow - _startedAt.Value).TotalSeconds, ShortestSpeedWindow.TotalSeconds, SpeedWindow.TotalSeconds);
        return _recentResults.Sum(result => result.Reads) / seconds;
    }
}
