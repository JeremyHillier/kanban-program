using System.Collections.ObjectModel;
using System.Text.Json;
using KanbanApp.Models;
using KanbanApp.Services;

namespace KanbanApp.ViewModels;

// The ten Alt+0..Alt+9 filter slots: capturing the board's current filters into one, applying one
// back, and persisting them as JSON in the settings table (one key per slot).
public partial class MainViewModel
{
    public const int CustomFilterSlotCount = 10;

    // Always exactly CustomFilterSlotCount entries, indexed by slot number, so slot N is always
    // CustomFilters[N] whether or not it's been assigned yet.
    public ObservableCollection<CustomFilter> CustomFilters { get; } = [];

    private void LoadCustomFilters()
    {
        CustomFilters.Clear();
        for (var slot = 0; slot < CustomFilterSlotCount; slot++)
        {
            CustomFilters.Add(ReadCustomFilter(slot));
        }
    }

    private CustomFilter ReadCustomFilter(int slot)
    {
        var json = _db.GetSetting(CustomFilterKey(slot));
        if (string.IsNullOrWhiteSpace(json)) return new CustomFilter();

        try
        {
            return JsonSerializer.Deserialize<CustomFilter>(json) ?? new CustomFilter();
        }
        catch
        {
            // A corrupted slot shouldn't take the app down or block the other nine - treat it as unset.
            return new CustomFilter();
        }
    }

    private static string CustomFilterKey(int slot) => $"CustomFilter{slot}";

    private void SaveCustomFilter(int slot)
    {
        _db.SetSetting(CustomFilterKey(slot), JsonSerializer.Serialize(CustomFilters[slot]));
    }

    private static bool IsValidSlot(int slot) => slot >= 0 && slot < CustomFilterSlotCount;

    // The board's filters as they stand, in the same shape a saved slot has.
    private CustomFilter CurrentFilterState(string name = "") => new()
    {
        Name = name,
        Project = ProjectFilterOptions.Where(o => o.IsSelected).Select(o => o.Name).ToList(),
        Priority = PriorityFilterOptions.Where(o => o.IsSelected).Select(o => o.Name).ToList(),
        Who = WhoFilterOptions.Where(o => o.IsSelected).Select(o => o.Name).ToList(),
        ExcludeProject = ProjectFilterOptions.Where(o => o.IsExcluded).Select(o => o.Name).ToList(),
        ExcludePriority = PriorityFilterOptions.Where(o => o.IsExcluded).Select(o => o.Name).ToList(),
        ExcludeWho = WhoFilterOptions.Where(o => o.IsExcluded).Select(o => o.Name).ToList(),
        ExcludeGoal = GoalFilterList.Where(o => o.IsExcluded).Select(o => o.Name).ToList(),
        Goal = GoalFilterList.Where(o => o.IsSelected).Select(o => o.Name).ToList(),
        Flag = SelectedFlagFilter,
        WaitingOn = SelectedWaitingOnFilter,
        Due = DueFilter,
        DueFrom = DueRangeFrom?.ToString("yyyy-MM-dd"),
        DueTo = DueRangeTo?.ToString("yyyy-MM-dd"),
        Keyword = KeywordFilter
    };

    // ----- The line under the banner's title: what is filtering the board right now -----

    // Empty when nothing is. Names the saved filter (and its Alt key) when the board matches one.
    public string FilterSummaryText
    {
        get
        {
            var state = CurrentFilterState();
            var total = Columns.Sum(c => c.Cards.Count);
            return FilterSummary.Line(state, HideFutureTasks, MatchingSavedFilterLabel(state), total - HiddenTaskCount, total);
        }
    }

    public bool HasFilterSummary => FilterSummaryText.Length > 0;

    // The same, one filter to a line, with how to clear them.
    public string FilterSummaryToolTip
    {
        get
        {
            var state = CurrentFilterState();
            var parts = FilterSummary.Parts(state, HideFutureTasks);
            if (parts.Count == 0) return string.Empty;

            var lines = new List<string> { "The board is showing only tasks that match:" };
            if (MatchingSavedFilterLabel(state) is { } saved) lines.Add($"Saved filter {saved}");
            lines.AddRange(parts.Select(p => $"• {p}"));
            lines.Add("");
            lines.Add(HideFutureTasks && parts.Count == 1
                ? "Click Show Future to bring future tasks back."
                : "Esc or Clear Filters shows everything again" + (HideFutureTasks ? " (future tasks stay hidden until Show Future)." : "."));
            return string.Join("\n", lines);
        }
    }

    private string? MatchingSavedFilterLabel(CustomFilter state)
    {
        for (var slot = 0; slot < CustomFilters.Count; slot++)
        {
            if (CustomFilters[slot].IsDefined && FilterSummary.Same(CustomFilters[slot], state)) return $"\"{CustomFilters[slot].Name}\" (Alt+{slot})";
        }
        return null;
    }

    private void NotifyFilterSummaryChanged()
    {
        OnPropertyChanged(nameof(FilterSummaryText));
        OnPropertyChanged(nameof(HasFilterSummary));
        OnPropertyChanged(nameof(FilterSummaryToolTip));
    }

    // Snapshots whatever the board is filtered by right now into the slot.
    public void CaptureCustomFilter(int slot, string name)
    {
        if (!IsValidSlot(slot)) return;

        CustomFilters[slot] = CurrentFilterState(name.Trim());

        SaveCustomFilter(slot);
        NotifyFilterSummaryChanged(); // the banner names a saved filter the board matches
    }

    public void RenameCustomFilter(int slot, string name)
    {
        if (!IsValidSlot(slot) || string.IsNullOrWhiteSpace(name)) return;

        CustomFilters[slot].Name = name.Trim();
        SaveCustomFilter(slot);
        NotifyFilterSummaryChanged(); // the banner names a saved filter the board matches

        // The item instance is unchanged, so the list needs a nudge to re-read it.
        CustomFilters[slot] = CustomFilters[slot];
    }

    public void ClearCustomFilter(int slot)
    {
        if (!IsValidSlot(slot)) return;

        CustomFilters[slot] = new CustomFilter();
        _db.SetSetting(CustomFilterKey(slot), string.Empty);
        NotifyFilterSummaryChanged();
    }

    // Applies slot N to the board. Returns false (leaving the board untouched) when the slot has
    // never been assigned, so an unused Alt+N does nothing rather than silently clearing filters.
    public bool ApplyCustomFilter(int slot)
    {
        if (!IsValidSlot(slot)) return false;

        var filter = CustomFilters[slot];
        if (!filter.IsDefined) return false;

        using var batch = BatchFilterChanges(); // the lists re-filter as their ticks change: all of it is one pass

        // Project/Priority/Who selection is set directly on the (already-live) FilterOptionViewModel
        // instances, which notify their own bound ListBoxItems. The rest of the backing fields are
        // set directly and the change notifications raised by hand, so the whole slot lands as one
        // atomic change with a single ApplyFilters pass at the end - going through the public setters
        // would re-filter the board repeatedly and, worse, let the DueFilter and DueRange setters
        // clear each other on the way through.
        ApplySelection(ProjectFilterOptions, filter.Project);
        ApplySelection(PriorityFilterOptions, filter.Priority);
        ApplySelection(WhoFilterOptions, filter.Who);
        ApplyExclusion(ProjectFilterOptions, filter.ExcludeProject);
        ApplyExclusion(PriorityFilterOptions, filter.ExcludePriority);
        ApplyExclusion(WhoFilterOptions, filter.ExcludeWho);
        ApplySelection(GoalFilterList, filter.Goal);
        ApplyExclusion(GoalFilterList, filter.ExcludeGoal);

        _selectedFlagFilter = filter.Flag;
        _selectedWaitingOnFilter = filter.WaitingOn;
        _dueFilter = BoardDueFilter(filter.Due);
        _dueRangeFrom = ParseDate(filter.DueFrom);
        _dueRangeTo = ParseDate(filter.DueTo);
        _keywordFilter = filter.Keyword;

        OnPropertyChanged(nameof(SelectedFlagFilter));
        OnPropertyChanged(nameof(SelectedWaitingOnFilter));
        OnPropertyChanged(nameof(DueFilter));
        OnPropertyChanged(nameof(DueRangeFrom));
        OnPropertyChanged(nameof(DueRangeTo));
        OnPropertyChanged(nameof(KeywordFilter));

        ApplyFilters();
        return true;
    }

    private static DateTime? ParseDate(string? value) =>
        DateTime.TryParse(value, out var parsed) ? parsed : null;
}
