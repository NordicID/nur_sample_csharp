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

    /// <summary>
    /// True while a command runs. The pages must not change then, because the command reads them.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanChange))]
    private partial bool IsBusy { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsPages))]
    public partial bool IsOpen { get; private set; }

    public bool ShowsPages => IsOpen && Form != null;

    public bool CanChange => Form != null && !IsInventoryRunning && !IsBusy;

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
            return;
        }
        SettingsForm? applied = null;
        // If this fails, the pages keep what the user has typed, so that it can be corrected.
        if (await RunAsync(
            api =>
            {
                form.Write(api);
                applied = SettingsForm.Read(api); // the reader can have changed a value to one that it supports
            },
            "Settings applied. They last until the reader restarts.",
            "The reader did not accept all settings. Check the values."))
        {
            Form = applied;
        }
    }

    [RelayCommand]
    private async Task StoreAsync()
    {
        await RunAsync(api => api.StoreCurrentSetup(), "Settings stored.", "Storing the settings failed. Try again.");
    }

    [RelayCommand]
    private async Task ResetToFactoryAsync()
    {
        if (await RunAsync(api => api.FactoryReset(FactoryResetCode), "The reader has its default settings.",
            "The factory reset failed. Try again."))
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
        if (status.State != ReaderState.Connecting) // the factory reset connects again, and its message must stay
        {
            Message = null;
        }
    }

    private async Task LoadAsync()
    {
        Problem = null;
        try
        {
            Form = await _session.RunAsync(SettingsForm.Read);
        }
        catch (Exception e)
        {
            if (_session.Status.State == ReaderState.Connected) // otherwise the sidebar tells what has happened
            {
                Problem = $"Reading the settings failed. Disconnect and connect again. {ReaderError.Describe(e)}";
            }
        }
    }

    /// <summary>
    /// Runs a command that changes the reader, and tells the user the result.
    /// </summary>
    /// <returns>True if it succeeded.</returns>
    private async Task<bool> RunAsync(Action<NurApi> command, string success, string failure)
    {
        Message = Problem = null;
        IsBusy = true;
        try
        {
            await _session.RunAsync(command);
            Message = success;
            return true;
        }
        catch (Exception e)
        {
            Problem = $"{failure} {ReaderError.Describe(e)}";
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
