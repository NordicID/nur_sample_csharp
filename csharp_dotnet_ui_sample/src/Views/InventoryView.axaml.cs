using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using csharp_dotnet_ui_sample.ViewModels;

namespace csharp_dotnet_ui_sample.Views;

/// <summary>
/// The inventory tab with the controls, the table of the tags and the statistics.
/// </summary>
public partial class InventoryView : UserControl
{
    public InventoryView()
    {
        InitializeComponent();
        TagTable.Tapped += HandleTap;
        // Before the table gets the key, because it would select the next row.
        TagTable.AddHandler(KeyDownEvent, HandleKey, RoutingStrategies.Tunnel);
    }

    private void HandleTap(object? sender, TappedEventArgs e)
    {
        if ((e.Source as Control)?.FindAncestorOfType<DataGridRow>(includeSelf: true) != null)
        {
            OpenSelectedTag();
        }
    }

    private void HandleKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            OpenSelectedTag();
        }
    }

    /// <summary>
    /// Opens the tag that was selected when the mouse button went down. During an inventory, another tag can have moved
    /// under the mouse before the button goes up.
    /// </summary>
    private void OpenSelectedTag()
    {
        if (TagTable.SelectedItem is TagRow row)
        {
            var window = new TagWindow();
            window.DataContext = ((InventoryViewModel)DataContext!).OpenTag(row.Tag,
                (title, question, action, proof) => ConfirmDialog.AskAsync(window, title, question, action, proof));
            window.ShowDialog((Window)TopLevel.GetTopLevel(this)!);
        }
    }
}
