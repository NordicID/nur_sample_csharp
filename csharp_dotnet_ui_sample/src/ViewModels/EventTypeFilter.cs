using CommunityToolkit.Mvvm.ComponentModel;
using csharp_dotnet_ui_sample.EventLog;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// Selects if the event log shows the lines of one type.
/// </summary>
public partial class EventTypeFilter(EventType type) : ObservableObject
{
    public EventType Type => type;

    public string Name { get; } = EventEntry.NameOf(type);

    [ObservableProperty]
    public partial bool IsShown { get; set; } = true;
}
