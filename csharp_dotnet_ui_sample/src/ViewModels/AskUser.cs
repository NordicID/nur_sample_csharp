namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// Asks the user before something that cannot be undone easily. The window of a view model gives it, so that the view
/// model does not need to know how the question is shown.
/// </summary>
/// <param name="title">The subject of the question.</param>
/// <param name="question">What will happen, and what is lost.</param>
/// <param name="action">The text of the button that goes on.</param>
/// <param name="proof">What the user must type before going on, or null. This is for what can never be undone: nobody
/// does it by clicking too fast, and the user has to look which tag it is.</param>
/// <returns>True if the user wants to go on.</returns>
public delegate Task<bool> AskUser(string title, string question, string action, string? proof = null);
