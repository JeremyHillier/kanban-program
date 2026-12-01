using System.Collections.ObjectModel;

namespace KanbanApp.ViewModels;

// The sidebar's filter dropdowns/keyword box/due-date range: option lists, selected values, and
// the MatchesFilters predicate that drives each card's IsVisible.
public partial class MainViewModel
{
    // Project/Priority/Who are multi-select (Ctrl/Shift-click, via FilterOptionViewModel.IsSelected
    // bound to each ListBoxItem) - no selection means no restriction on that field, same meaning
    // "All" had as a single-select value. Goal/Flag/Due stay single-select ComboBoxes.
    public ObservableCollection<FilterOptionViewModel> ProjectFilterOptions { get; } = [];
    public ObservableCollection<FilterOptionViewModel> PriorityFilterOptions { get; } = []; // filled from Priorities
    public ObservableCollection<FilterOptionViewModel> WhoFilterOptions { get; } = [];

    public ObservableCollection<string> GoalFilterOptions { get; } = ["All"];
    public ObservableCollection<string> FlagFilterOptions { get; } = ["All"];
    public ObservableCollection<string> WaitingOnFilterOptions { get; } = ["All"];
    public ObservableCollection<string> DueFilterOptions { get; } = ["All", "Today", "Tomorrow", "Within a Week", "No Due Date"];

    private string _selectedGoalFilter = "All";
    public string SelectedGoalFilter
    {
        get => _selectedGoalFilter;
        set { if (SetField(ref _selectedGoalFilter, value ?? "All")) ApplyFilters(); }
    }

    private string _selectedFlagFilter = "All";
    public string SelectedFlagFilter
    {
        get => _selectedFlagFilter;
        set { if (SetField(ref _selectedFlagFilter, value ?? "All")) ApplyFilters(); }
    }

    // All, Any (waiting on anything), Unassigned (not waiting), or one answer, matched whatever its capitals.
    public const string AnyWaitingOn = "Any";

    private string _selectedWaitingOnFilter = "All";
    public string SelectedWaitingOnFilter
    {
        get => _selectedWaitingOnFilter;
        set { if (SetField(ref _selectedWaitingOnFilter, value ?? "All")) ApplyFilters(); }
    }

    private string _dueFilter = "All";
    public string DueFilter
    {
        get => _dueFilter;
        set
        {
            if (!SetField(ref _dueFilter, value ?? "All")) return;
            ClearDueRange(notify: true);
            ApplyFilters();
        }
    }

    private DateTime? _dueRangeFrom;
    public DateTime? DueRangeFrom
    {
        get => _dueRangeFrom;
        set
        {
            if (!SetField(ref _dueRangeFrom, value)) return;
            if (_dueFilter != "All") { _dueFilter = "All"; OnPropertyChanged(nameof(DueFilter)); }
            ApplyFilters();
        }
    }

    private DateTime? _dueRangeTo;
    public DateTime? DueRangeTo
    {
        get => _dueRangeTo;
        set
        {
            if (!SetField(ref _dueRangeTo, value)) return;
            if (_dueFilter != "All") { _dueFilter = "All"; OnPropertyChanged(nameof(DueFilter)); }
            ApplyFilters();
        }
    }

    private void ClearDueRange(bool notify)
    {
        if (_dueRangeFrom is not null)
        {
            _dueRangeFrom = null;
            if (notify) OnPropertyChanged(nameof(DueRangeFrom));
        }
        if (_dueRangeTo is not null)
        {
            _dueRangeTo = null;
            if (notify) OnPropertyChanged(nameof(DueRangeTo));
        }
    }

    private string _keywordFilter = string.Empty;
    public string KeywordFilter
    {
        get => _keywordFilter;
        set { if (SetField(ref _keywordFilter, value)) ApplyFilters(); }
    }

    private static void ReplaceFilterOptions(ObservableCollection<string> options, List<string> desired)
    {
        if (options.SequenceEqual(desired)) return;

        for (var i = options.Count - 1; i >= 0; i--)
        {
            if (!desired.Contains(options[i])) options.RemoveAt(i);
        }

        for (var i = 0; i < desired.Count; i++)
        {
            if (i < options.Count && options[i] == desired[i]) continue;

            var existingIndex = options.IndexOf(desired[i]);
            if (existingIndex >= 0)
            {
                options.Move(existingIndex, i);
            }
            else
            {
                options.Insert(i, desired[i]);
            }
        }
    }

    // Same reorder-in-place approach as ReplaceFilterOptions, but for the multi-select lists: a
    // surviving option's IsSelected state (and the FilterOptionViewModel instance itself, since
    // that's what ListBox.SelectedItems tracks) carries over across a refresh; a name that's gone
    // (project renamed away, person deactivated) just drops out along with whatever selection it had.
    internal static void SyncFilterOptions(ObservableCollection<FilterOptionViewModel> options, List<string> desired)
    {
        // A task file from before names had to be unique can hold the same name twice. One entry
        // covers both (filters match by name), and two would send Move past the end of the list.
        desired = desired.Distinct().ToList();

        for (var i = options.Count - 1; i >= 0; i--)
        {
            if (!desired.Contains(options[i].Name)) options.RemoveAt(i);
        }

        for (var i = 0; i < desired.Count; i++)
        {
            if (i < options.Count && options[i].Name == desired[i]) continue;

            var existingIndex = -1;
            for (var j = 0; j < options.Count; j++)
            {
                if (options[j].Name == desired[i]) { existingIndex = j; break; }
            }

            if (existingIndex >= 0)
            {
                options.Move(existingIndex, i);
            }
            else
            {
                options.Insert(i, new FilterOptionViewModel(desired[i]));
            }
        }
    }

    private void RefreshProjectFilterOptions()
    {
        RefreshLanes(); // the lists the lanes are made from just changed
        var desired = Projects.Where(p => p.IsActive).OrderBy(p => p.Name).Select(p => p.Name).ToList();
        SyncFilterOptions(ProjectFilterOptions, desired);
    }

    private void RefreshWhoFilterOptions()
    {
        RefreshLanes(); // the lists the lanes are made from just changed
        var desired = new List<string> { "Unassigned" };
        desired.AddRange(People.Where(p => p.IsActive).OrderBy(p => p.Name).Select(p => p.Name));
        SyncFilterOptions(WhoFilterOptions, desired);
    }

    private void RefreshGoalFilterOptions()
    {
        RefreshLanes(); // the lists the lanes are made from just changed
        var desired = new List<string> { "All", "Unassigned" };
        desired.AddRange(Goals.Where(g => g.IsOffered).OrderBy(g => g.Name).Select(g => g.Name));
        ReplaceFilterOptions(GoalFilterOptions, desired);

        if (!GoalFilterOptions.Contains(SelectedGoalFilter))
        {
            SelectedGoalFilter = "All";
        }
    }

    private void RefreshFlagFilterOptions()
    {
        var desired = new List<string> { "All", "Unassigned" };
        desired.AddRange(Flags.Where(f => f.IsActive).OrderBy(f => f.Name).Select(f => f.Name));
        ReplaceFilterOptions(FlagFilterOptions, desired);

        if (!FlagFilterOptions.Contains(SelectedFlagFilter))
        {
            SelectedFlagFilter = "All";
        }
    }

    // The answers on the board's tasks right now, so the list follows the tasks rather than the
    // suggestion history. A chosen answer no task says any more stays listed while it is chosen
    // (a remembered view or a custom filter can bring one back), and drops out once it isn't.
    private void RefreshWaitingOnFilterOptions()
    {
        string[] fixedOptions = ["All", AnyWaitingOn, "Unassigned"];
        var answers = Columns.SelectMany(c => c.Cards).Select(c => c.WaitingOn?.Trim()).OfType<string>()
            .Prepend(SelectedWaitingOnFilter) // first, so its own spelling is the one listed and the box can show it
            .Where(v => v.Length > 0 && !fixedOptions.Contains(v, StringComparer.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(v => v, StringComparer.OrdinalIgnoreCase);
        ReplaceFilterOptions(WaitingOnFilterOptions, [.. fixedOptions, .. answers]);
    }

    // The active filter state, resolved once per pass. Previously each of the three multi-selects
    // was re-scanned into a fresh List for every card tested, so a board of N cards allocated 3N
    // lists on every keystroke in the Keyword box. HashSet also turns the membership test from a
    // linear scan into a lookup; it uses the default ordinal comparer, exactly like List.Contains
    // did, so which cards match is unchanged.
    private readonly record struct FilterCriteria(
        HashSet<string> Projects,
        HashSet<string> Priorities,
        HashSet<string> Whos,
        HashSet<string> ExcludedProjects,
        HashSet<string> ExcludedPriorities,
        HashSet<string> ExcludedWhos,
        HashSet<string> ExcludedGoals,
        string Goal,
        string Flag,
        string WaitingOn,
        string Due,
        DateTime Today,
        DateTime? RangeFrom,
        DateTime? RangeTo,
        string? Keyword,
        bool HideNotStarted);

    private FilterCriteria BuildFilterCriteria() => new(
        ProjectFilterOptions.Where(o => o.IsSelected).Select(o => o.Name).ToHashSet(),
        PriorityFilterOptions.Where(o => o.IsSelected).Select(o => o.Name).ToHashSet(),
        WhoFilterOptions.Where(o => o.IsSelected).Select(o => o.Name).ToHashSet(),
        ProjectFilterOptions.Where(o => o.IsExcluded).Select(o => o.Name).ToHashSet(),
        PriorityFilterOptions.Where(o => o.IsExcluded).Select(o => o.Name).ToHashSet(),
        WhoFilterOptions.Where(o => o.IsExcluded).Select(o => o.Name).ToHashSet(),
        ExcludedGoals.ToHashSet(),
        SelectedGoalFilter,
        SelectedFlagFilter,
        SelectedWaitingOnFilter,
        DueFilter,
        DateTime.Today,
        DueRangeFrom,
        DueRangeTo,
        string.IsNullOrWhiteSpace(KeywordFilter) ? null : KeywordFilter.Trim(),
        HideFutureTasks);

    // Goals hidden by a right-click on the Goal box. A list, so more than one can be hidden at once.
    // Goal names follow the same "Unassigned" rule as the Goal box itself.
    private readonly List<string> _excludedGoals = [];
    public IReadOnlyList<string> ExcludedGoals => _excludedGoals;

    // Right-click on the Goal box. With a goal chosen, that goal is hidden (and the choice cleared, since
    // it could not be shown as well). With none chosen, the hidden goals are shown again.
    public void RightClickGoalFilter()
    {
        using var batch = BatchFilterChanges();
        if (SelectedGoalFilter != "All")
        {
            var goal = SelectedGoalFilter;
            if (!_excludedGoals.Contains(goal)) _excludedGoals.Add(goal);
            SelectedGoalFilter = "All";
            OnPropertyChanged(nameof(ExcludedGoals));
            ApplyFilters();
        }
        else if (_excludedGoals.Count > 0)
        {
            _excludedGoals.Clear();
            OnPropertyChanged(nameof(ExcludedGoals));
            ApplyFilters();
        }
    }

    // Right-click on a Project, Priority or Who name: hides those tasks, or shows them again when already hidden.
    public void ToggleExcluded(FilterOptionViewModel option)
    {
        option.IsExcluded = !option.IsExcluded;
        ApplyFilters();
    }

    // Replaces the hidden goals (a saved filter, or the remembered last view), without re-filtering on its own.
    internal void SetExcludedGoals(IEnumerable<string> goals)
    {
        _excludedGoals.Clear();
        _excludedGoals.AddRange(goals.Where(g => !string.IsNullOrWhiteSpace(g)).Distinct());
        OnPropertyChanged(nameof(ExcludedGoals));
    }

    // Changing several filters at once (Clear Filters, a quick button, a custom filter) filters the board once, when the
    // change is over: every ApplyFilters inside it - including the project, priority and person lists re-filtering as
    // their ticks change - only notes that a pass is wanted.
    private int _filterBatchDepth;
    private bool _filterPassWanted;

    private FilterBatch BatchFilterChanges()
    {
        _filterBatchDepth++;
        return new FilterBatch(this);
    }

    private readonly struct FilterBatch(MainViewModel board) : IDisposable
    {
        public void Dispose() => board.EndFilterBatch();
    }

    private void EndFilterBatch()
    {
        if (--_filterBatchDepth > 0 || !_filterPassWanted) return;
        _filterPassWanted = false;
        ApplyFilters();
    }

    public void ApplyFilters()
    {
        if (_filterBatchDepth > 0)
        {
            _filterPassWanted = true;
            return;
        }

        RefreshWaitingOnFilterOptions(); // a newly chosen answer (a custom filter's, say) has to be listed to show
        var criteria = BuildFilterCriteria();
        foreach (var column in Columns)
        {
            // Worked out before anything is changed, so a column where many cards flip can be
            // switched to one bulk rebuild first (see ColumnViewModel.BeginBulkChange). A few flips
            // are left to the column's live list, and a column the change doesn't touch is left alone.
            var flips = new List<(CardViewModel Card, bool Visible)>();
            foreach (var card in column.Cards)
            {
                var visible = Matches(card, criteria);
                if (card.IsVisible != visible) flips.Add((card, visible));
            }
            if (flips.Count == 0) continue;

            using var bulk = flips.Count > ColumnViewModel.BulkChangeThreshold ? column.BeginBulkChange() : null;
            foreach (var (card, visible) in flips) SetCardVisible(card, visible);
        }

        NotifyHiddenTasksChanged();
        RefreshLaneCounts();
    }

    // A card the filters hide is also deselected, so a later multi-card drag can never carry along
    // something the user can't see.
    private void SetCardVisible(CardViewModel card, bool visible)
    {
        card.IsVisible = visible;
        if (visible || !card.IsSelected) return;

        card.IsSelected = false;
        NotifySelectionChanged();
    }

    private bool MatchesFilters(CardViewModel card) => Matches(card, BuildFilterCriteria());

    // The Today / Tomorrow / Within a Week buttons are about what needs attention on those days,
    // and a task that starts then does, even if it isn't due for a while. Shared with the Report
    // Builder's Due filter so the two agree.
    internal static bool StartsBetween(CardViewModel card, DateTime from, DateTime to) =>
        card.StartDate is { } start && start.Date >= from && start.Date <= to;

    private static bool Matches(CardViewModel card, in FilterCriteria criteria)
    {
        // A view setting rather than a filter (Clear Filters leaves it alone): tasks whose start date
        // is still ahead. A finished task is never hidden for this, however early it was done. The
        // one exception is asking for it by name: Tomorrow and Within a Week show a task that
        // starts on those days, and Hide Future doesn't take that away again.
        if (criteria.HideNotStarted && card.CompletedAt is null && card.StartDate is { } start && start.Date > criteria.Today)
        {
            var askedFor = criteria.Due switch
            {
                "Tomorrow" => StartsBetween(card, criteria.Today.AddDays(1), criteria.Today.AddDays(1)),
                "Within a Week" => StartsBetween(card, criteria.Today, criteria.Today.AddDays(7)),
                _ => false
            };
            if (!askedFor) return false;
        }

        if (criteria.Projects.Count > 0 && !criteria.Projects.Contains(card.ProjectName)) return false;

        if (criteria.Priorities.Count > 0 && !criteria.Priorities.Contains(card.Priority)) return false;

        // A shared task shows when any one of its people is picked.
        if (criteria.Whos.Count > 0)
        {
            var whos = criteria.Whos;
            var matches = card.People.Count == 0 ? whos.Contains("Unassigned") : card.People.Any(p => whos.Contains(p.Name));
            if (!matches) return false;
        }

        // Right-click exclusions win over the picks: a task with any excluded project, priority or person,
        // or in an excluded goal, is hidden. A shared task is hidden if any one of its people is excluded.
        if (criteria.ExcludedProjects.Contains(card.ProjectName)) return false;
        if (criteria.ExcludedPriorities.Contains(card.Priority)) return false;
        if (criteria.ExcludedWhos.Count > 0)
        {
            var whos = criteria.ExcludedWhos;
            var hidden = card.People.Count == 0 ? whos.Contains("Unassigned") : card.People.Any(p => whos.Contains(p.Name));
            if (hidden) return false;
        }
        if (criteria.ExcludedGoals.Count > 0)
        {
            if (criteria.ExcludedGoals.Contains("Unassigned") && card.GoalId is null) return false;
            if (card.GoalId is not null && criteria.ExcludedGoals.Contains(card.GoalName)) return false;
        }

        if (criteria.Goal == "Unassigned")
        {
            if (card.GoalId is not null) return false;
        }
        else if (criteria.Goal != "All" && card.GoalName != criteria.Goal) return false;

        // Copied to a local because an `in` parameter can't be captured by the lambda below.
        var flag = criteria.Flag;
        if (flag == "Unassigned")
        {
            if (card.Flags.Count > 0) return false;
        }
        else if (flag != "All" && card.Flags.All(f => f.Name != flag)) return false;

        var matchesWaitingOn = criteria.WaitingOn switch
        {
            "All" => true,
            AnyWaitingOn => card.IsWaiting,
            "Unassigned" => !card.IsWaiting,
            var answer => string.Equals(card.WaitingOn?.Trim(), answer, StringComparison.OrdinalIgnoreCase)
        };
        if (!matchesWaitingOn) return false;

        if (criteria.Due != "All")
        {
            var today = criteria.Today;
            var matchesDue = criteria.Due switch
            {
                "Today" => (card.DueDate is not null && card.DueDate.Value.Date <= today) || StartsBetween(card, today, today),
                "Tomorrow" => card.DueDate?.Date == today.AddDays(1) || StartsBetween(card, today.AddDays(1), today.AddDays(1)),
                "Within a Week" => (card.DueDate is not null && card.DueDate.Value.Date <= today.AddDays(7)) || StartsBetween(card, today, today.AddDays(7)),
                "No Due Date" => card.DueDate is null,
                WaitingOnFilter => card.IsWaiting,
                _ => true
            };
            if (!matchesDue) return false;
        }

        if (criteria.RangeFrom is not null || criteria.RangeTo is not null)
        {
            if (card.DueDate is null) return false;
            if (criteria.RangeFrom is not null && card.DueDate.Value.Date < criteria.RangeFrom.Value.Date) return false;
            if (criteria.RangeTo is not null && card.DueDate.Value.Date > criteria.RangeTo.Value.Date) return false;
        }

        if (criteria.Keyword is { } keyword)
        {
            var matchesKeyword = card.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || card.ProjectName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || card.WhoName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || (card.Notes?.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false)
                || (card.WaitingOn?.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false)
                || card.CustomValues.Values.Any(v => v.Contains(keyword, StringComparison.OrdinalIgnoreCase));
            if (!matchesKeyword) return false;
        }

        return true;
    }

    // Sets IsSelected on whichever options match the given names (used to restore a saved
    // selection - a custom filter slot, or the remembered last-view state - onto a freshly
    // refreshed options list). A saved name that no longer exists as an option is silently
    // dropped, the same as an invalid single-select value used to fall back to "All".
    private static void ApplySelection(IEnumerable<FilterOptionViewModel> options, IEnumerable<string> selectedNames)
    {
        var names = selectedNames as ICollection<string> ?? selectedNames.ToList();
        foreach (var option in options) option.IsSelected = names.Contains(option.Name);
    }

    // The same for the right-click exclusions of a saved filter or the remembered last view.
    private static void ApplyExclusion(IEnumerable<FilterOptionViewModel> options, IEnumerable<string> excludedNames)
    {
        var names = excludedNames as ICollection<string> ?? excludedNames.ToList();
        foreach (var option in options) option.IsExcluded = names.Contains(option.Name);
    }

    // The Today / Tomorrow / Within a Week / No Due Date shortcuts, and Alt+T. These aren't meant to
    // stack on whatever narrowing is already applied - "Today" should answer "what's due today
    // across the whole board", not "what's due today within the project and priority I happened to
    // have selected". So every other filter is reset first and only the due filter is left set.
    public void ShowDueFilterOnly(string dueFilter)
    {
        using var batch = BatchFilterChanges(); // one pass, not one for the clearing and another for the due filter
        ClearFilters();
        DueFilter = dueFilter;
    }

    public void ShowTodayOnly() => ShowDueFilterOnly("Today");

    // Right-click on one of those buttons: switches its filter off when it is the one that is on. The other
    // filters stay as they are. False when that button's filter was not on, so nothing changed.
    public bool TurnOffDueFilter(string dueFilter)
    {
        if (DueFilter != dueFilter) return false;

        DueFilter = "All";
        return true;
    }

    // "Waiting On" sits in the same button row as Today / Tomorrow / ... and behaves the same way
    // (one click, replaces the other filters, outlined while active), so it rides on DueFilter
    // rather than being a filter of its own - that also gets it remembered between sessions and
    // saved in custom filters for free. It is the one DueFilter value that isn't about a date.
    public const string WaitingOnFilter = "Waiting On";

    public int WaitingOnCount => Columns.SelectMany(c => c.Cards).Count(c => c.IsWaiting);

    public string WaitingOnButtonLabel => WaitingOnCount > 0 ? $"Waiting On ({WaitingOnCount})" : "Waiting On";

    public void ClearFilters()
    {
        using var batch = BatchFilterChanges();
        foreach (var option in ProjectFilterOptions) { option.IsSelected = false; option.IsExcluded = false; }
        foreach (var option in PriorityFilterOptions) { option.IsSelected = false; option.IsExcluded = false; }
        foreach (var option in WhoFilterOptions) { option.IsSelected = false; option.IsExcluded = false; }
        _excludedGoals.Clear();
        OnPropertyChanged(nameof(ExcludedGoals));

        _selectedGoalFilter = "All";
        OnPropertyChanged(nameof(SelectedGoalFilter));
        _selectedFlagFilter = "All";
        OnPropertyChanged(nameof(SelectedFlagFilter));
        _selectedWaitingOnFilter = "All";
        OnPropertyChanged(nameof(SelectedWaitingOnFilter));
        _dueFilter = "All";
        OnPropertyChanged(nameof(DueFilter));
        ClearDueRange(notify: true);
        _keywordFilter = string.Empty;
        OnPropertyChanged(nameof(KeywordFilter));

        ApplyFilters();
    }
}
