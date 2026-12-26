namespace csharp_dotnet_ui_sample.Inventory;

/// <summary>
/// What a <see cref="TagFilter"/> does with the tags that match. If there are several filters to include, a tag needs to
/// match one of them.
/// </summary>
public enum TagFilterMode
{
    Include,
    Exclude
}
