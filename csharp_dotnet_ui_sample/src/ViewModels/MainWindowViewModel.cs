using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using csharp_dotnet_ui_sample.Reader;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// The values and commands of the main window.
/// </summary>
public partial class MainWindowViewModel : ObservableObject
{
    public MainWindowViewModel(ReaderSession session, ReaderDiscovery discovery)
    {
        Sidebar = new SidebarViewModel(session, discovery);
    }

    public SidebarViewModel Sidebar { get; }

    /// <summary>
    /// True when the dark theme is on. It is false at first, because App.axaml starts with the light theme.
    /// </summary>
    [ObservableProperty]
    public partial bool IsDarkTheme { get; private set; }

    [RelayCommand]
    private void SwitchTheme()
    {
        IsDarkTheme = !IsDarkTheme;
        // For the whole application and not only for this window, so that the dialogs have the same theme.
        Application.Current!.RequestedThemeVariant = IsDarkTheme ? ThemeVariant.Dark : ThemeVariant.Light;
    }
}
