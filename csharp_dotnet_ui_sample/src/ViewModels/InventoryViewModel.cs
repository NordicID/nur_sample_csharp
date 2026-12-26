using System.Collections.ObjectModel;
using Avalonia.Collections;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using csharp_dotnet_ui_sample.Inventory;
using csharp_dotnet_ui_sample.Reader;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// The inventory tab: runs the inventory, and shows the tags and the statistics.
/// </summary>
public partial class InventoryViewModel : ObservableObject
{
    /// <summary>
    /// Fast enough to look immediate, and slow enough for thousands of tags.
    /// </summary>
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMilliseconds(200);

    private readonly ReaderSession _session;
    private readonly InventoryModel _model;
    private readonly InventoryService _service;
    private readonly DispatcherTimer _refreshTimer;
    /// <summary>
    /// The rows in the order in which the tags were found.
    /// </summary>
    private readonly ObservableCollection<TagRow> _rows = [];
    /// <summary>
    /// True while the values of the reader are put in the lists. Only a change by the user is sent to the reader.
    /// </summary>
    private bool _showingSetup;

    public InventoryViewModel(
        ReaderSession session, InventoryModel model, InventoryService service, SettingsViewModel settings)
    {
        Settings = settings;
        _session = session;
        _model = model;
        _service = service;
        Rows = new DataGridCollectionView(_rows);
        _refreshTimer = new DispatcherTimer { Interval = RefreshInterval };
        _refreshTimer.Tick += (_, _) => Refresh();
        session.StatusChanged += status => Dispatcher.UIThread.Post(() => ShowReaderStatus(status));
        service.StatusChanged += status => Dispatcher.UIThread.Post(() => ShowInventoryStatus(status));
    }

    public SettingsViewModel Settings { get; }

    // The reader selects the value itself if it is 0.
    public static IReadOnlyList<Choice> QChoices { get; } = Numbers(15);
    public static IReadOnlyList<Choice> SessionChoices { get; } = [new(0, "0"), new(1, "1"), new(2, "2"), new(3, "3")];
    public static IReadOnlyList<Choice> RoundsChoices { get; } = Numbers(10);
    public static IReadOnlyList<Choice> TargetChoices { get; } =
        [new(NurApi.INVTARGET_A, "A"), new(NurApi.INVTARGET_B, "B"), new(NurApi.INVTARGET_AB, "A and B")];

    /// <summary>
    /// The rows of the table, in the order that the user has selected.
    /// </summary>
    public DataGridCollectionView Rows { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanChangeSetup), nameof(EmptyText))]
    [NotifyCanExecuteChangedFor(nameof(RunOnceCommand), nameof(StartCommand))]
    private partial bool IsConnected { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanChangeSetup))]
    [NotifyCanExecuteChangedFor(nameof(RunOnceCommand), nameof(StartCommand))]
    public partial bool IsRunning { get; private set; }

    public bool CanChangeSetup => IsConnected && !IsRunning;

    /// <summary>
    /// What went wrong, as a text for the user, or null.
    /// </summary>
    [ObservableProperty]
    public partial string? Problem { get; private set; }

    // The settings are null until they have been read from the reader.

    [ObservableProperty]
    public partial int? Q { get; set; }

    [ObservableProperty]
    public partial int? Session { get; set; }

    [ObservableProperty]
    public partial int? Rounds { get; set; }

    [ObservableProperty]
    public partial int? Target { get; set; }

    [ObservableProperty]
    public partial InventoryStatistics Statistics { get; private set; } = new();

    [ObservableProperty]
    public partial int TagCount { get; private set; }

    /// <summary>
    /// True if a tag has sent its TID or some memory.
    /// </summary>
    [ObservableProperty]
    public partial bool HasTidOrData { get; private set; }

    [ObservableProperty]
    public partial bool IsChartVisible { get; private set; }

    /// <summary>
    /// The tags per second for the chart, by the time in seconds.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<ChartPoint> SpeedPoints { get; private set; } = [];

    /// <summary>
    /// What the table shows instead of tags.
    /// </summary>
    public string EmptyText => IsConnected
        // While an inventory runs, the reader does not tell that the antenna is missing. A single one fails with it.
        ? "No tags have been read. If there are tags near the reader, select Single to see if the antenna has a problem."
        : "Connect a reader to read tags.";

    /// <summary>
    /// Stops the inventory and creates the view model for the window of one tag.
    /// </summary>
    public TagWindowViewModel OpenTag(TagRecord tag, AskUser ask)
    {
        _service.Stop(); // the commands for the tag would have to share the radio with the inventory
        return new TagWindowViewModel(_session, tag, ask, epcGone: RemoveTag);
    }

    [RelayCommand(CanExecute = nameof(CanChangeSetup))]
    private void RunOnce()
    {
        _service.RunOnce();
    }

    [RelayCommand(CanExecute = nameof(CanChangeSetup))]
    private void Start()
    {
        SpeedPoints = [];
        _service.Start();
    }

    [RelayCommand]
    private void Stop()
    {
        _service.Stop();
    }

    [RelayCommand]
    private void Clear()
    {
        _model.Clear(DateTime.UtcNow);
        SpeedPoints = [];
        Refresh();
    }

    [RelayCommand]
    private void SwitchChart()
    {
        IsChartVisible = !IsChartVisible;
    }

    partial void OnQChanged(int? value) => _ = ChangeSetupAsync(value, (api, q) => api.InventoryQ = q);

    partial void OnSessionChanged(int? value) => _ = ChangeSetupAsync(value, (api, s) => api.InventorySession = s);

    partial void OnRoundsChanged(int? value) => _ = ChangeSetupAsync(value, (api, r) => api.InventoryRounds = r);

    partial void OnTargetChanged(int? value) => _ = ChangeSetupAsync(value, (api, t) => api.InventoryTarget = t);

    private static List<Choice> Numbers(int highest)
    {
        return Enumerable.Range(0, highest + 1)
            .Select(value => new Choice(value, value == 0 ? "Auto" : value.ToString()))
            .ToList();
    }

    private void ShowReaderStatus(ReaderStatus status)
    {
        IsConnected = status.State == ReaderState.Connected;
        Problem = null;
        if (IsConnected)
        {
            _ = ReadSetupAsync();
        }
        else
        {
            Q = Session = Rounds = Target = null; // the next reader can have other settings
        }
    }

    private void ShowInventoryStatus(InventoryStatus status)
    {
        IsRunning = status.Running;
        Problem = status.Problem;
        _refreshTimer.IsEnabled = status.Running;
        Refresh();
    }

    private async Task ReadSetupAsync()
    {
        try
        {
            NurApi.ModuleSetup setup = await _session.RunAsync(api => api.GetModuleSetup());
            _showingSetup = true;
            Q = setup.inventoryQ;
            Session = setup.inventorySession;
            Rounds = setup.inventoryRounds;
            Target = setup.inventoryTarget;
            _showingSetup = false;
        }
        catch (Exception e)
        {
            ShowSetupProblem("Reading the settings failed.", e);
        }
    }

    private async Task ChangeSetupAsync(int? value, Action<NurApi, int> change)
    {
        if (_showingSetup || value == null)
        {
            return;
        }
        try
        {
            await _session.RunAsync(api => change(api, value.Value));
            Problem = null;
        }
        catch (Exception e)
        {
            await ReadSetupAsync(); // shows the value that the reader still has
            ShowSetupProblem("Changing the setting failed.", e);
        }
    }

    private void ShowSetupProblem(string failure, Exception reason)
    {
        if (_session.Status.State == ReaderState.Connected) // otherwise the sidebar tells what has happened
        {
            Problem = $"{failure} {ReaderError.Describe(reason)}";
        }
    }

    private void RemoveTag(string epc)
    {
        _model.Remove(epc);
        Refresh();
    }

    private void Refresh()
    {
        InventorySnapshot snapshot = _model.Snapshot(DateTime.UtcNow);
        ShowTags(snapshot.Tags);
        Statistics = snapshot.Statistics;
        TagCount = snapshot.Tags.Count;
        HasTidOrData = snapshot.Tags.Any(tag => tag.TidAndData != "");
        if (IsRunning)
        {
            SpeedPoints = ChartPoint.Append(SpeedPoints, Statistics.Elapsed.TotalSeconds, Statistics.TagsPerSecond);
        }
    }

    /// <summary>
    /// Changes the tags in the rows and adds the new ones. New rows for all tags would be slower, and the table would
    /// lose its selection and scroll position.
    /// </summary>
    private void ShowTags(IReadOnlyList<TagRecord> tags)
    {
        bool cleared = tags.Count < _rows.Count
            || _rows.Where((row, i) => row.Tag.Identity.Epc != tags[i].Identity.Epc).Any();
        if (cleared)
        {
            _rows.Clear();
        }
        for (int i = 0; i < _rows.Count; i++)
        {
            _rows[i].Tag = tags[i];
        }
        foreach (TagRecord tag in tags.Skip(_rows.Count))
        {
            _rows.Add(new TagRow(tag));
        }
        if (Rows.SortDescriptions.Count > 0)
        {
            Rows.Refresh(); // the table does not sort again by itself when a value changes
        }
    }
}
