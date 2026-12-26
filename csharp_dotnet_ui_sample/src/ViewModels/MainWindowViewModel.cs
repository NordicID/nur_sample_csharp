using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// The values and commands of the main window.
/// </summary>
public partial class MainWindowViewModel : ObservableObject
{
    /// <summary>
    /// The theme button shows the theme that it switches to, so its text and icon depend on this.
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
