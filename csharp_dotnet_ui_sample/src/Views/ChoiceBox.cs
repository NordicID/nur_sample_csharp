using Avalonia.Controls;
using Avalonia.Data;
using csharp_dotnet_ui_sample.ViewModels;

namespace csharp_dotnet_ui_sample.Views;

/// <summary>
/// A list of <see cref="Choice"/> objects. It shows their labels, and its SelectedValue is the value of the selected one.
/// </summary>
public class ChoiceBox : ComboBox
{
    public ChoiceBox()
    {
        DisplayMemberBinding = CompiledBinding.Create((Choice choice) => choice.Label);
        SelectedValueBinding = CompiledBinding.Create((Choice choice) => choice.Value);
    }

    /// <summary>
    /// The look is that of a ComboBox.
    /// </summary>
    protected override Type StyleKeyOverride => typeof(ComboBox);
}
