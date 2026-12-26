using Avalonia.Collections;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using csharp_dotnet_ui_sample.EventLog;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// The event log tab: what has happened since the application was started, with the newest line at the bottom.
/// </summary>
public partial class EventLogViewModel : ObservableObject
{
    private const int MaxLines = 1000;

    /// <summary>
    /// All lines, with the oldest one first.
    /// </summary>
    private readonly Queue<EventEntry> _lines = [];

    public EventLogViewModel(EventWriter writer)
    {
        Types = Enum.GetValues<EventType>().Select(type => new EventTypeFilter(type)).ToList();
        foreach (EventTypeFilter type in Types)
        {
            type.PropertyChanged += (_, _) => Filter();
        }
        writer.Written += line => Dispatcher.UIThread.Post(() => Add(line));
    }

    public IReadOnlyList<EventTypeFilter> Types { get; }

    /// <summary>
    /// The lines that the search and the types let through. They are filtered here, because a table does not always
    /// scroll to its end if a DataGridCollectionView filters its lines while old ones are removed.
    /// </summary>
    public AvaloniaList<EventEntry> ShownLines { get; } = [];

    /// <summary>
    /// The text that the user searches for. An empty one finds all lines.
    /// </summary>
    [ObservableProperty]
    public partial string SearchText { get; set; } = "";

    /// <summary>
    /// True if the table scrolls to each new line. The user can switch it off to read the earlier lines.
    /// </summary>
    [ObservableProperty]
    public partial bool ShowsNewest { get; set; } = true;

    [RelayCommand]
    private void Clear()
    {
        _lines.Clear();
        ShownLines.Clear();
    }

    partial void OnSearchTextChanged(string value)
    {
        Filter();
    }

    private void Add(EventEntry line)
    {
        if (_lines.Count == MaxLines && _lines.Dequeue() == ShownLines.FirstOrDefault())
        {
            ShownLines.RemoveAt(0);
        }
        _lines.Enqueue(line);
        if (IsShown(line))
        {
            ShownLines.Add(line);
        }
    }

    private void Filter()
    {
        ShownLines.Clear();
        ShownLines.AddRange(_lines.Where(IsShown));
    }

    private bool IsShown(EventEntry line)
    {
        return line.Text.Contains(SearchText, StringComparison.CurrentCultureIgnoreCase)
            && Types.First(type => type.Type == line.Type).IsShown;
    }
}
