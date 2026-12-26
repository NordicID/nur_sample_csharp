using CommunityToolkit.Mvvm.ComponentModel;
using csharp_dotnet_ui_sample.Inventory;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// A row of the tag table. It stays the same when the tag is read again, so that the table keeps its selection.
/// </summary>
public partial class TagRow(TagRecord tag) : ObservableObject
{
    [ObservableProperty]
    public partial TagRecord Tag { get; set; } = tag;
}
