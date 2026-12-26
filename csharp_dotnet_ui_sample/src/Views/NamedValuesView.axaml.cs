using Avalonia.Controls;

namespace csharp_dotnet_ui_sample.Views;

/// <summary>
/// A list of values, each with its name before it.
/// </summary>
public partial class NamedValuesView : ItemsControl
{
    public NamedValuesView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Without this, the control would have no template, because the styles look for the exact type.
    /// </summary>
    protected override Type StyleKeyOverride => typeof(ItemsControl);
}
