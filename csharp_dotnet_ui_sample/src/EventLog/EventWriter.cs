using csharp_dotnet_ui_sample.Diagnostics;
using csharp_dotnet_ui_sample.Inventory;
using csharp_dotnet_ui_sample.Reader;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.EventLog;

/// <summary>
/// Writes the events of the reader and of the application as lines of text.
/// </summary>
/// <remarks>
/// The events come on several threads. The lock protects the fields and keeps the lines in order.
/// </remarks>
public sealed class EventWriter
{
    /// <summary>
    /// How long the same error of NurApi is not written again. Some commands are repeated many times a second.
    /// </summary>
    private static readonly TimeSpan RepeatInterval = TimeSpan.FromSeconds(10);

    private readonly Lock _lock = new();
    private readonly InventorySummary _inventorySummary = new();
    private bool _inventoryRunning;
    private EventEntry? _lastNurApiError;

    public EventWriter(ReaderSession session, InventoryService inventory)
    {
        session.StatusChanged += WriteStatus;
        session.IoChanged += (_, e) => WriteIoChange(e.data);
        session.NurApiLogged += (_, e) => WriteNurApiError(e.message);
        session.InventoryResult += (_, e) => WriteInventoryResult(e.data);
        inventory.StatusChanged += WriteInventoryStatus;
    }

    /// <summary>
    /// A new line. It is raised on the thread of the event, so it must be handled quickly.
    /// </summary>
    public event Action<EventEntry>? Written;

    private void WriteStatus(ReaderStatus status)
    {
        string text = $"{status.StateText} {status.Address?.Text}".TrimEnd();
        lock (_lock)
        {
            if (status.Problem == null)
            {
                Write(EventType.Connection, text);
            }
            else
            {
                Write(EventType.Error, $"{text}. {status.Problem}");
            }
        }
    }

    private void WriteInventoryStatus(InventoryStatus status)
    {
        lock (_lock)
        {
            if (status.Problem != null)
            {
                Write(EventType.Error, status.Problem);
            }
            if (status.Running == _inventoryRunning)
            {
                return;
            }
            _inventoryRunning = status.Running;
            if (!_inventoryRunning)
            {
                Write(EventType.Inventory, _inventorySummary.End());
            }
            Write(EventType.Inventory, _inventoryRunning ? "Inventory started" : "Inventory stopped");
        }
    }

    private void WriteInventoryResult(InventoryStreamData data)
    {
        lock (_lock)
        {
            if (_inventoryRunning) // the last result can come after the end
            {
                Write(EventType.Inventory, _inventorySummary.Add(data, DateTime.UtcNow));
            }
        }
    }

    private void WriteIoChange(IOChangeData data)
    {
        if (data.sensor || data.source >= NurApi.MAX_GPIO)
        {
            return; // a sensor or a trigger, which this application does not support
        }
        lock (_lock)
        {
            Write(EventType.Gpio, $"{GpioPin.NameOf(data.source)} {(data.dir == 1 ? "on" : "off")}");
        }
    }

    /// <summary>
    /// By default, NurApi logs only errors.
    /// </summary>
    private void WriteNurApiError(string message)
    {
        string firstLine = message.Split('\n')[0].TrimEnd(); // the others tell a place in the source code
        var error = new EventEntry(DateTime.Now, EventType.Error, $"NurApi: {firstLine}");
        lock (_lock)
        {
            if (error.Text == _lastNurApiError?.Text && error.Time - _lastNurApiError.Time < RepeatInterval)
            {
                return;
            }
            _lastNurApiError = error;
            Written?.Invoke(error);
        }
    }

    /// <param name="type">The kind of the line.</param>
    /// <param name="text">The line, or null if there is nothing to write.</param>
    private void Write(EventType type, string? text)
    {
        if (text != null)
        {
            Written?.Invoke(new EventEntry(DateTime.Now, type, text));
        }
    }
}
