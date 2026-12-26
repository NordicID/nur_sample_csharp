using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Mvvm.ComponentModel;
using csharp_dotnet_ui_sample.Tags;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// The part that is common to the pages of the tag window: a text about the last command.
/// </summary>
public abstract partial class TagPage(OpenTag tag) : ObservableObject
{
    public OpenTag Tag { get; } = tag;

    /// <summary>
    /// What the last command did, as a text for the user, or null.
    /// </summary>
    [ObservableProperty]
    public partial string? Message { get; protected set; }

    /// <summary>
    /// What went wrong, as a text for the user, or null.
    /// </summary>
    [ObservableProperty]
    public partial string? Problem { get; protected set; }

    /// <summary>
    /// Reads what the user has typed, and tells the user if it is wrong.
    /// </summary>
    protected bool TryParse<T>(Func<T> parse, [MaybeNullWhen(false)] out T value)
    {
        try
        {
            value = parse();
            return true;
        }
        catch (FormatException e)
        {
            Message = null;
            Problem = e.Message;
            value = default;
            return false;
        }
    }

    /// <summary>
    /// Identifies the tag, if that is not done yet. A question about the tag needs this, because its warnings depend on
    /// what the tag is.
    /// </summary>
    protected async Task<bool> IsIdentifiedAsync()
    {
        if (Tag.Id == null)
        {
            await TryAsync(async () =>
            {
                await Tag.IdentifyAsync();
                return null;
            });
        }
        return Tag.Id != null;
    }

    /// <summary>
    /// Does something with the tag, and tells the user if it fails.
    /// </summary>
    /// <param name="action">Returns the text about the result, or null if it is visible without a text.</param>
    protected async Task TryAsync(Func<Task<string?>> action)
    {
        Problem = null;
        Message = "Waiting for the tag…";
        try
        {
            Message = await action();
        }
        catch (Exception e)
        {
            Message = null;
            Problem = TagError.Explain(e);
        }
    }
}
