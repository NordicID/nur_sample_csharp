using Avalonia.Controls;

namespace csharp_dotnet_ui_sample.Views;

/// <summary>
/// Shows what the inventory has found out about one tag.
/// </summary>
public partial class TagWindow : Window
{
    public TagWindow()
    {
        InitializeComponent();
        CloseButton.Click += (_, _) => Close();
    }
}
