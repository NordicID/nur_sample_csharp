using Avalonia.Controls;
using csharp_dotnet_ui_sample.ViewModels;

namespace csharp_dotnet_ui_sample.Views;

/// <summary>
/// The diagnostics tab.
/// </summary>
public partial class DiagnosticsView : UserControl
{
    public DiagnosticsView()
    {
        InitializeComponent();
        RestartButton.Click += async (_, _) => await AskAndRestartAsync();
    }

    private async Task AskAndRestartAsync()
    {
        if (await ConfirmDialog.AskAsync(this, "Restart",
            "The connection ends while the reader restarts. Settings that are not stored in the reader are lost.",
            "Restart"))
        {
            ((DiagnosticsViewModel)DataContext!).RestartCommand.Execute(null);
        }
    }
}
