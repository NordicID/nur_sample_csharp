using Avalonia.Controls;
using csharp_dotnet_ui_sample.ViewModels;

namespace csharp_dotnet_ui_sample.Views;

/// <summary>
/// The settings card, with a page for each group of settings.
/// </summary>
public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
        StoreButton.Click += async (_, _) => await AskAndStoreAsync();
        ResetButton.Click += async (_, _) => await AskAndResetAsync();
    }

    private SettingsViewModel ViewModel => (SettingsViewModel)DataContext!;

    private async Task AskAndStoreAsync()
    {
        if (await ConfirmDialog.AskAsync(this, "Store to flash",
            "The settings that the reader uses now are stored in it, and replace the stored ones. The reader uses them"
            + " also after a restart. Only inventory read is not stored, and is off after a restart.", "Store"))
        {
            ViewModel.StoreCommand.Execute(null);
        }
    }

    private async Task AskAndResetAsync()
    {
        if (await ConfirmDialog.AskAsync(this, "Factory reset",
            "All settings of the reader get their default values, also the stored ones and those that this application"
            + " does not show. This cannot be undone.", "Reset"))
        {
            ViewModel.ResetToFactoryCommand.Execute(null);
        }
    }
}
