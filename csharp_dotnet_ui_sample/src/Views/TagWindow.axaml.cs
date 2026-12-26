using Avalonia.Controls;
using csharp_dotnet_ui_sample.ViewModels;

namespace csharp_dotnet_ui_sample.Views;

/// <summary>
/// The window of one tag. It identifies the tag when it opens.
/// </summary>
public partial class TagWindow : Window
{
    public TagWindow()
    {
        InitializeComponent();
        CloseButton.Click += (_, _) => Close();
        Opened += (_, _) => ViewModel.Identity.ReadCommand.Execute(null);
        Closed += (_, _) => ViewModel.Signal.IsActive = false;
    }

    private TagWindowViewModel ViewModel => (TagWindowViewModel)DataContext!;

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        // A command for the tag ends soon, and its result can be important. The end of the application does not wait.
        e.Cancel = ViewModel.Tag.IsBusy && e.CloseReason == WindowCloseReason.WindowClosing;
        base.OnClosing(e);
    }
}
