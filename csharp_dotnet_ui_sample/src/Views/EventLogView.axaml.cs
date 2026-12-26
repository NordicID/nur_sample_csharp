using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using csharp_dotnet_ui_sample.ViewModels;

namespace csharp_dotnet_ui_sample.Views;

/// <summary>
/// The event log tab. Only a view can scroll, so this moves the table to the newest line.
/// </summary>
public partial class EventLogView : UserControl
{
    private EventLogViewModel? _log;

    public EventLogView()
    {
        InitializeComponent();
        NewestBox.IsCheckedChanged += (_, _) => ScrollToNewest();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_log != null)
        {
            _log.ShownLines.CollectionChanged -= HandleLines;
        }
        _log = DataContext as EventLogViewModel; // null before the view is in the window
        if (_log != null)
        {
            _log.ShownLines.CollectionChanged += HandleLines;
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ScrollToNewest(); // lines can have come while another tab was open
    }

    private void HandleLines(object? sender, NotifyCollectionChangedEventArgs e)
    {
        ScrollToNewest();
    }

    private void ScrollToNewest()
    {
        // Later, because the table does not have the new line yet.
        Dispatcher.UIThread.Post(() =>
        {
            if (_log is { ShowsNewest: true, ShownLines.Count: > 0 })
            {
                LineTable.ScrollIntoView(_log.ShownLines[^1], null);
            }
        }, DispatcherPriority.Background);
    }
}
