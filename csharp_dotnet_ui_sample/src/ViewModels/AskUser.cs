namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// Asks the user before something that cannot be undone easily. The window of a view model gives it, so that the view
/// model does not need to know how the question is shown.
/// </summary>
/// <param name="title">The subject of the question.</param>
/// <param name="question">What will happen, and what is lost.</param>
/// <param name="action">The text of the button that goes on.</param>
/// <returns>True if the user wants to go on.</returns>
public delegate Task<bool> AskUser(string title, string question, string action);
