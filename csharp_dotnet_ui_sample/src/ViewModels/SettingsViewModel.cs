using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using csharp_dotnet_ui_sample.Inventory;
using csharp_dotnet_ui_sample.Reader;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// The settings card above the inventory: shows the settings that the reader uses, and changes them.
/// </summary>
public partial class SettingsViewModel : ObservableObject
{
    /// <summary>
    /// The reader accepts only this value, so that a program does not reset it by mistake.
    /// </summary>
    private const uint FactoryResetCode = 0x994F6B32;

    private readonly ReaderSession _session;

    public SettingsViewModel(ReaderSession session, InventoryService service)
    {
        _session = session;
        Filters = new FiltersViewModel(service);
        session.StatusChanged += status => Dispatcher.UIThread.Post(() => ShowReaderStatus(status));
        service.StatusChanged += status => Dispatcher.UIThread.Post(() => IsInventoryRunning = status.Running);
    }

    public FiltersViewModel Filters { get; }

    /// <summary>
    /// The settings of the connected reader, or null until they have been read.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanChange), nameof(ShowsPages))]
    [NotifyCanExecuteChangedFor(nameof(SwitchPagesCommand))]
    public partial SettingsForm? Form { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanChange))]
    private partial bool IsInventoryRunning { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsPages))]
    public partial bool IsOpen { get; private set; }

    public bool ShowsPages => IsOpen && Form != null;

    public bool CanChange => Form != null && !IsInventoryRunning;

    /// <summary>
    /// What the last command did, as a text for the user, or null.
    /// </summary>
    [ObservableProperty]
    public partial string? Message { get; private set; }

    /// <summary>
    /// What went wrong, as a text for the user, or null.
    /// </summary>
    [ObservableProperty]
    public partial string? Problem { get; private set; }

    private bool HasForm => Form != null;

    [RelayCommand(CanExecute = nameof(HasForm))]
    private void SwitchPages()
    {
        IsOpen = !IsOpen;
    }

    [RelayCommand]
    private async Task ApplyAsync()
    {
        SettingsForm form = Form!;
        try
        {
            form.Check();
        }
        catch (FormatException e)
        {
            Message = null;
            Problem = e.Message;
            return; // the pages keep what the user has typed
        }
        await RunAsync(form.Write, "Settings applied. They last until the reader restarts.",
            "The reader did not accept all settings. Check the values.");
    }

    [RelayCommand]
    private async Task StoreAsync()
    {
        await RunAsync(api => api.StoreCurrentSetup(), "Settings stored.", "Storing the settings failed. Try again.");
    }

    [RelayCommand]
    private async Task ResetToFactoryAsync()
    {
        await RunAsync(api => api.FactoryReset(FactoryResetCode), "The reader has its default settings.",
            "The factory reset failed. Try again.");
        if (Problem == null)
        {
            // NurApi has copies of some of the old settings. It forgets them only when the connection ends.
            _session.Connect(_session.Status.Address!);
        }
    }

    private void ShowReaderStatus(ReaderStatus status)
    {
        if (status.State == ReaderState.Connected)
        {
            _ = LoadAsync();
            return;
        }
        Form = null;
        if (status.State == ReaderState.Disconnected)
        {
            Message = Problem = null;
        }
    }

    private async Task LoadAsync()
    {
        try
        {
            Form = await _session.RunAsync(SettingsForm.Read);
        }
        catch (Exception e)
        {
            Problem = $"Reading the settings failed. Disconnect and connect again. {ReaderError.Describe(e)}";
        }
    }

    /// <summary>
    /// Runs a command that changes the settings, and then shows what the reader uses.
    /// </summary>
    private async Task RunAsync(Action<NurApi> command, string success, string failure)
    {
        Message = Problem = null;
        try
        {
            await _session.RunAsync(command);
            Message = success;
        }
        catch (Exception e)
        {
            Problem = $"{failure} {ReaderError.Describe(e)}";
        }
        await LoadAsync();
    }
}
