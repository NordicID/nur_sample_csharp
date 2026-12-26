using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using csharp_dotnet_ui_sample.Inventory;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// The page with the filters that limit the inventory to some of the tags. They belong to this application and not to
/// the settings of the reader, so they are in use at once.
/// </summary>
public partial class FiltersViewModel(InventoryService service) : ObservableObject
{
    public ObservableCollection<FilterRow> Rows { get; } = [];

    /// <summary>
    /// What is wrong in a filter, as a text for the user, or null.
    /// </summary>
    [ObservableProperty]
    public partial string? Problem { get; private set; }

    /// <summary>
    /// How many filters the next inventory uses.
    /// </summary>
    [ObservableProperty]
    public partial string Summary { get; private set; } = "No filters";

    private bool CanAdd => Rows.Count < NurApi.MAX_FILTERS;

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private void Add()
    {
        var row = new FilterRow();
        row.PropertyChanged += (_, _) => UseFilters();
        row.Mask.PropertyChanged += (_, _) => UseFilters();
        Rows.Add(row);
        UseFilters();
    }

    [RelayCommand]
    private void Remove(FilterRow row)
    {
        Rows.Remove(row);
        UseFilters();
    }

    private void UseFilters()
    {
        List<TagFilter> complete = [];
        Problem = null;
        foreach (FilterRow row in Rows)
        {
            try
            {
                complete.Add(row.ToFilter());
            }
            catch (FormatException e)
            {
                Problem = $"{e.Message} Until then it is not used.";
            }
        }
        service.Filters = complete;
        Summary = complete.Count switch
        {
            0 => "No filters",
            1 => "1 filter",
            _ => $"{complete.Count} filters"
        };
        AddCommand.NotifyCanExecuteChanged();
    }
}
