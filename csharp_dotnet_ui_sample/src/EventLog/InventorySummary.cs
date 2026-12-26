using NurApiDotNet;

namespace csharp_dotnet_ui_sample.EventLog;

/// <summary>
/// Combines the events of an inventory, which can come more than 10 times a second, to one line each second.
/// </summary>
public sealed class InventorySummary
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    private DateTime _start;
    private int _events;
    private int _reads;
    private int _rounds;
    private int _collisions;

    /// <summary>
    /// Adds an event. Returns the line that it completes, or null if the second is not over.
    /// </summary>
    public string? Add(InventoryStreamData data, DateTime now)
    {
        if (_events == 0)
        {
            _start = now;
        }
        _events++;
        _reads += data.tagsAdded;
        _rounds += data.roundsDone;
        _collisions += data.collisions;
        return now - _start >= Interval ? End() : null;
    }

    /// <summary>
    /// Returns the line of the events that have not been in one yet, or null if there are none.
    /// </summary>
    public string? End()
    {
        string? line = _events == 0 ? null : $"Reads {_reads}, rounds {_rounds}, collisions {_collisions}";
        _events = _reads = _rounds = _collisions = 0;
        return line;
    }
}
