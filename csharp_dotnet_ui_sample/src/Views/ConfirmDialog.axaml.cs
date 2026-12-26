using Avalonia;
using Avalonia.Controls;

namespace csharp_dotnet_ui_sample.Views;

/// <summary>
/// Asks before something that cannot be undone easily.
/// </summary>
public partial class ConfirmDialog : Window
{
    public ConfirmDialog()
    {
        InitializeComponent();
        ActionButton.Click += (_, _) => Close(true);
        CancelButton.Click += (_, _) => Close(false);
        Opened += (_, _) => CancelButton.Focus();
    }

    /// <summary>
    /// Shows the question and waits for the answer. Closing the dialog in another way is a no.
    /// </summary>
    /// <param name="owner">A control of the window that the question belongs to.</param>
    /// <param name="title">The subject of the question.</param>
    /// <param name="question">What will happen, and what is lost.</param>
    /// <param name="action">The text of the button that goes on.</param>
    /// <param name="proof">What the user must type before the button works, or null.</param>
    public static Task<bool> AskAsync(Visual owner, string title, string question, string action, string? proof = null)
    {
        var dialog = new ConfirmDialog { Title = title };
        dialog.QuestionText.Text = question;
        dialog.ActionButton.Content = action;
        if (proof != null)
        {
            dialog.RequireProof(proof);
        }
        return dialog.ShowDialog<bool>((Window)TopLevel.GetTopLevel(owner)!);
    }

    private void RequireProof(string proof)
    {
        ProofField.IsVisible = true;
        ProofField.Header = $"To go on, type {proof}";
        ActionButton.IsEnabled = false;
        ProofBox.TextChanged += (_, _) =>
            ActionButton.IsEnabled = string.Equals(ProofBox.Text?.Trim(), proof, StringComparison.OrdinalIgnoreCase);
        Opened += (_, _) => ProofBox.Focus();
    }
}
