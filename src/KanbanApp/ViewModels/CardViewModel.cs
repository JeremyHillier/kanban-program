using KanbanApp.Models;

namespace KanbanApp.ViewModels;

public class CardViewModel(CardItem model) : ObservableObject
{
    public CardItem Model { get; } = model;

    public int Id => Model.Id;

    public string Title
    {
        get => Model.Title;
        set
        {
            if (Model.Title == value) return;
            Model.Title = value;
            OnPropertyChanged();
        }
    }

    public int ColumnId
    {
        get => Model.ColumnId;
        set
        {
            if (Model.ColumnId == value) return;
            Model.ColumnId = value;
            OnPropertyChanged();
        }
    }

    public int? ProjectId
    {
        get => Model.ProjectId;
        set
        {
            if (Model.ProjectId == value) return;
            Model.ProjectId = value;
            OnPropertyChanged();
        }
    }

    private string _projectName = string.Empty;
    public string ProjectName
    {
        get => _projectName;
        set => SetField(ref _projectName, value);
    }

    public int? GoalId
    {
        get => Model.GoalId;
        set
        {
            if (Model.GoalId == value) return;
            Model.GoalId = value;
            OnPropertyChanged();
        }
    }

    private string _goalName = string.Empty;
    public string GoalName
    {
        get => _goalName;
        set
        {
            if (SetField(ref _goalName, value))
            {
                OnPropertyChanged(nameof(GoalDisplay));
                OnPropertyChanged(nameof(GoalClickText));
            }
        }
    }

    // What the card's goal line shows: the goal, or a quiet prompt so a task without one can be given one by clicking.
    public string GoalClickText => string.IsNullOrEmpty(GoalDisplay) ? "Goal: none" : GoalDisplay;

    public string GoalDisplay => string.IsNullOrWhiteSpace(GoalName) || GoalName == "No Goal" ? string.Empty : $"Goal: {GoalName}";

    public string Priority
    {
        get => Model.Priority;
        set
        {
            if (Model.Priority == value) return;
            Model.Priority = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(PriorityBrush));
        }
    }

    // A Quick Add task not yet reviewed: the card shows a Review tag until Mark Reviewed.
    public bool NeedsReview
    {
        get => Model.NeedsReview;
        set
        {
            if (Model.NeedsReview == value) return;
            Model.NeedsReview = value;
            OnPropertyChanged();
        }
    }

    // The card's background colour on the board: a CardColors key, or null for the ordinary card colour.
    public string? Color
    {
        get => Model.Color;
        set
        {
            if (Model.Color == value) return;
            Model.Color = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasColor));
            OnPropertyChanged(nameof(BackgroundBrush));
        }
    }

    public bool HasColor => CardColors.Get(Color) is not null;

    // The brush for the colour in the current theme (ThemeManager keeps one per colour per theme); null when none.
    public System.Windows.Media.Brush? BackgroundBrush =>
        CardColors.Get(Color) is { } colour ? System.Windows.Application.Current?.Resources[CardColors.ResourceKey(colour.Key)] as System.Windows.Media.Brush : null;

    // After the theme changed, so the card picks up the new shade.
    public void RefreshColor() => OnPropertyChanged(nameof(BackgroundBrush));

    // The board's priority list, for the badge colour and the sort position. MainViewModel hands
    // every card its own list; a card built without a board gets the standard four.
    public PriorityList PriorityList { get; init; } = PriorityList.Fallback;

    public System.Windows.Media.Brush PriorityBrush => PriorityList.Brush(Priority);
    public int PriorityRank => PriorityList.Rank(Priority);

    // After the list itself changed (a new colour, a rename).
    public void RefreshPriority()
    {
        OnPropertyChanged(nameof(Priority));
        OnPropertyChanged(nameof(PriorityBrush));
    }

    public DateTime? DueDate
    {
        get => Model.DueDate;
        set
        {
            if (Model.DueDate == value) return;
            Model.DueDate = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DueDateDisplay));
            OnPropertyChanged(nameof(DueDateTime));
        }
    }

    public string? DueTime
    {
        get => Model.DueTime;
        set
        {
            if (Model.DueTime == value) return;
            Model.DueTime = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DueDateDisplay));
            OnPropertyChanged(nameof(DueDateTime));
        }
    }

    // Optional "not before" date. A task whose start date is still ahead counts as not started:
    // the board can hide those (MainViewModel.HideFutureTasks) and the card says when it starts.
    public DateTime? StartDate
    {
        get => Model.StartDate;
        set
        {
            if (Model.StartDate == value) return;
            Model.StartDate = value;
            OnPropertyChanged();
            RefreshStartDisplay();
        }
    }

    public bool IsNotStarted => StartDate is not null && StartDate.Value.Date > DateTime.Today;

    // Only while the start is still ahead - once it has passed the line is just clutter.
    public string StartDateDisplay => IsNotStarted ? $"Starts {StartDate:MMM d, yyyy}" : string.Empty;

    // Also called when the day changes, since both depend on today's date.
    public void RefreshStartDisplay()
    {
        OnPropertyChanged(nameof(IsNotStarted));
        OnPropertyChanged(nameof(StartDateDisplay));
    }

    // Who or what the task is blocked by, free text. Anything non-blank means the task is waiting:
    // the card says so, and the Waiting On button shows just those tasks.
    public string? WaitingOn
    {
        get => Model.WaitingOn;
        set
        {
            var cleaned = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            if (Model.WaitingOn == cleaned) return;
            Model.WaitingOn = cleaned;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsWaiting));
            OnPropertyChanged(nameof(WaitingOnDisplay));
        }
    }

    // What to do next, plain text with a line each if there are several.
    public string? NextActions
    {
        get => Model.NextActions;
        set
        {
            var cleaned = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            if (Model.NextActions == cleaned) return;
            Model.NextActions = cleaned;
            OnPropertyChanged();
            OnPropertyChanged(nameof(NextActionsDisplay));
        }
    }

    private const int NextActionsLinesOnCard = 3;

    // On a large card: the first few lines, "..." when there are more. The tooltip has all of them.
    public string NextActionsDisplay
    {
        get
        {
            var lines = (NextActions ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (lines.Length == 0) return string.Empty;
            var shown = "Next: " + string.Join("\n", lines.Take(NextActionsLinesOnCard));
            return lines.Length > NextActionsLinesOnCard ? shown + " ..." : shown;
        }
    }

    public bool IsWaiting => !string.IsNullOrWhiteSpace(WaitingOn);

    public string WaitingOnDisplay => IsWaiting ? $"Waiting on: {WaitingOn}" : string.Empty;

    // The exact moment a timed task comes due - null unless both a date and a time are set.
    public DateTime? DueDateTime =>
        DueDate is not null && TimeSpan.TryParse(DueTime, out var time) ? DueDate.Value.Date + time : null;

    public string DueDateDisplay => DueDate is null ? string.Empty
        : DueDateTime is { } at ? $"Due {at:MMM d, yyyy h:mm tt}" : $"Due {DueDate:MMM d, yyyy}";

    public DateTime? ArchivedAt
    {
        get => Model.ArchivedAt;
        set
        {
            if (Model.ArchivedAt == value) return;
            Model.ArchivedAt = value;
            OnPropertyChanged();
        }
    }

    // Everyone the task is assigned to, in the order they were picked. The first is the lead:
    // WhoId, LeadName and WhoEmail are the lead's, and Sort by Who goes by the lead. WhoName is
    // everyone, for display ("Alice, Bob"). Setting this is the only way any of them change.
    private List<PersonViewModel> _people = [];
    public IReadOnlyList<PersonViewModel> People
    {
        get => _people;
        set
        {
            _people = value.DistinctBy(p => p.Id).ToList();
            Model.WhoId = _people.Count == 0 ? null : _people[0].Id;
            Model.PeopleIds = _people.Select(p => p.Id).ToList();
            RefreshPeople();
        }
    }

    // Also called when a person is renamed or their email changes - the card holds the same
    // PersonViewModel objects as the People list, so only the notifications are needed.
    public void RefreshPeople()
    {
        OnPropertyChanged(nameof(People));
        OnPropertyChanged(nameof(WhoId));
        OnPropertyChanged(nameof(LeadName));
        OnPropertyChanged(nameof(WhoName));
        OnPropertyChanged(nameof(WhoEmail));
        OnPropertyChanged(nameof(WhoDisplay));
        OnPropertyChanged(nameof(PeopleEmails));
        OnPropertyChanged(nameof(CanEmailCard));
    }

    public int? WhoId => Model.WhoId;

    public string LeadName => _people.Count == 0 ? "Unassigned" : _people[0].Name;

    public string WhoName => _people.Count == 0 ? "Unassigned" : string.Join(", ", _people.Select(p => p.Name));

    public string? WhoEmail => _people.Count == 0 ? null : _people[0].Email;

    public bool IsAssignedTo(int personId) => _people.Any(p => p.Id == personId);

    // Everyone assigned who has an email address, lead first - who Email This Task goes to.
    public IReadOnlyList<string> PeopleEmails => _people
        .Select(p => p.Email?.Trim()).Where(e => !string.IsNullOrEmpty(e)).Select(e => e!)
        .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    public string WhoDisplay => _people.Count == 0 ? string.Empty : $"Assigned: {WhoName}";

    public bool CanEmailCard => PeopleEmails.Count > 0;

    public string? Notes
    {
        get => Model.Notes;
        set
        {
            if (Model.Notes == value) return;
            Model.Notes = value;
            OnPropertyChanged();
        }
    }

    // The task's values in the custom fields, by slot. Setting it replaces them all.
    public IReadOnlyDictionary<int, string> CustomValues
    {
        get => Model.CustomValues;
        set
        {
            if (Model.CustomValues.Count == value.Count && Model.CustomValues.All(p => value.TryGetValue(p.Key, out var other) && other == p.Value)) return;
            Model.CustomValues = new Dictionary<int, string>(value);
            OnPropertyChanged();
        }
    }

    public string? WebsiteUrl
    {
        get => Model.WebsiteUrl;
        set
        {
            if (Model.WebsiteUrl == value) return;
            Model.WebsiteUrl = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasWebsiteUrl));
        }
    }

    public bool HasWebsiteUrl => !string.IsNullOrWhiteSpace(WebsiteUrl);

    public bool IsImported
    {
        get => Model.IsImported;
        set
        {
            if (Model.IsImported == value) return;
            Model.IsImported = value;
            OnPropertyChanged();
        }
    }

    public bool ForceEditOnComplete
    {
        get => Model.ForceEditOnComplete;
        set
        {
            if (Model.ForceEditOnComplete == value) return;
            Model.ForceEditOnComplete = value;
            OnPropertyChanged();
        }
    }

    public bool IsRecurring
    {
        get => Model.IsRecurring;
        set
        {
            if (Model.IsRecurring == value) return;
            Model.IsRecurring = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(RecurrenceDisplay));
        }
    }

    public string? RecurrencePattern
    {
        get => Model.RecurrencePattern;
        set
        {
            if (Model.RecurrencePattern == value) return;
            Model.RecurrencePattern = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(RecurrenceDisplay));
        }
    }

    // How many times the task still happens, counting this one. Null keeps it repeating until it is
    // deleted or Recurring is unticked; 1 means this is the last one and completing it creates no
    // more. Each new occurrence carries one fewer.
    // See CardItem.ShareId. Never shown; only matched on import.
    public string? ShareId
    {
        get => Model.ShareId;
        set => Model.ShareId = value;
    }

    public int? RecurrencesLeft
    {
        get => Model.RecurrencesLeft;
        set
        {
            if (Model.RecurrencesLeft == value) return;
            Model.RecurrencesLeft = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(RecurrenceDisplay));
        }
    }

    // Whether finishing (or skipping) this task should put the next one on the board.
    // For Days of each month the count is months, so the last month still has its remaining days.
    public bool HasNextOccurrence =>
        IsRecurring && !string.IsNullOrWhiteSpace(RecurrencePattern) && !NextOccurrenceSpawned
        && (RecurrencesLeft is null or > 1 || MonthDayRange.Parse(RecurrencePattern) is { } range
            && !MonthDayRange.IsLaterMonth(DueDate, range.NextAfter(DueDate, DateTime.Today), DateTime.Today));

    public string RecurrenceDisplay => !IsRecurring || string.IsNullOrWhiteSpace(RecurrencePattern) ? string.Empty
        : RecurrencesLeft switch
        {
            null => $"↻ Repeats {RecurrenceInterval.Phrase(RecurrencePattern)}",
            <= 1 => $"↻ Repeats {RecurrenceInterval.Phrase(RecurrencePattern)} · last {(MonthDayRange.Parse(RecurrencePattern) is null ? "one" : "month")}",
            var left => MonthDayRange.Parse(RecurrencePattern) is null
                ? $"↻ Repeats {RecurrenceInterval.Phrase(RecurrencePattern)} · {left - 1} more"
                : $"↻ Repeats {RecurrencePattern} · {left - 1} more month{(left == 2 ? "" : "s")}"
        };

    // True once this specific card has already spawned its next occurrence on completion - prevents
    // a duplicate spawn if the card is later reactivated (e.g. from Archive) and marked Done again.
    public bool NextOccurrenceSpawned
    {
        get => Model.NextOccurrenceSpawned;
        set
        {
            if (Model.NextOccurrenceSpawned == value) return;
            Model.NextOccurrenceSpawned = value;
            OnPropertyChanged();
        }
    }

    public DateTime? LastUpdated
    {
        get => Model.LastUpdated;
        set
        {
            if (Model.LastUpdated == value) return;
            Model.LastUpdated = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LastUpdatedDisplay));
            OnPropertyChanged(nameof(StatusStampDisplay));
        }
    }

    public string LastUpdatedDisplay => LastUpdated is null ? "Updated: unknown" : $"Updated {LastUpdated:MMM d, h:mm tt}";

    public DateTime? CompletedAt
    {
        get => Model.CompletedAt;
        set
        {
            if (Model.CompletedAt == value) return;
            Model.CompletedAt = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StatusStampDisplay));
        }
    }

    // The small stamp on the card: when it was finished once it's Done (editing it afterwards
    // doesn't move this), otherwise when it was last touched. The year is added only when it isn't
    // this year, since a finished task can sit in Done for a long time before being archived.
    public string StatusStampDisplay => CompletedAt is { } completed
        ? $"Completed {completed.ToString(completed.Year == DateTime.Today.Year ? "MMM d, h:mm tt" : "MMM d, yyyy, h:mm tt")}"
        : LastUpdatedDisplay;

    // The fuller stamps shown beside the Help button in the Edit Task dialog, where there's room for
    // the year and both times can be seen at once.
    public string? CompletedFullDisplay => CompletedAt is { } completed ? $"Completed {completed:MMM d, yyyy, h:mm tt}" : null;
    public string UpdatedFullDisplay => LastUpdated is { } updated ? $"Last updated {updated:MMM d, yyyy, h:mm tt}" : "Last updated: unknown";

    private bool _isVisible = true;
    public bool IsVisible
    {
        get => _isVisible;
        set => SetField(ref _isVisible, value);
    }

    // Picked for a multi-card drag (Ctrl/Shift+click). Screen state only, never saved.
    private bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set => SetField(ref _isSelected, value);
    }

    private bool _isOverdue;
    public bool IsOverdue
    {
        get => _isOverdue;
        set => SetField(ref _isOverdue, value);
    }

    private List<FlagViewModel> _flags = [];
    public List<FlagViewModel> Flags
    {
        get => _flags;
        set
        {
            _flags = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(FlagsDisplay));
        }
    }

    public string FlagsDisplay => Flags.Count == 0 ? string.Empty : $"Flags: {string.Join(", ", Flags.Select(f => f.Name))}";

    private List<SubTaskViewModel> _subTasks = [];
    public List<SubTaskViewModel> SubTasks
    {
        get => _subTasks;
        set
        {
            _subTasks = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSubTasks));
            OnPropertyChanged(nameof(SubTaskProgressDisplay));
        }
    }

    public bool HasSubTasks => SubTasks.Count > 0;

    // The sub-tasks are choices: one of them is picked (marked done), or none. See SubTaskRules.
    public bool SubTasksPickOne
    {
        get => Model.SubTasksPickOne;
        set
        {
            if (Model.SubTasksPickOne == value) return;
            Model.SubTasksPickOne = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SubTaskProgressDisplay));
        }
    }

    public string SubTaskProgressDisplay
    {
        get
        {
            if (SubTasks.Count == 0) return string.Empty;
            if (SubTasksPickOne) return SubTaskRules.ChoiceText(SubTasks.Select(s => (s.Title, s.IsDone)));
            var done = SubTasks.Count(s => s.IsDone);
            return $"Subtasks: {done}/{SubTasks.Count} ({done * 100 / SubTasks.Count}%)";
        }
    }

    public void RefreshSubTaskProgress()
    {
        OnPropertyChanged(nameof(SubTaskProgressDisplay));
    }

    // Links to other tasks (set by MainViewModel.RefreshLinkInfo): how many, how many open tasks this one is
    // waiting on, and how many open tasks are waiting on it.
    public int RelatedCount { get; private set; }
    public int WaitingOnTasksCount { get; private set; }
    public int BlockingCount { get; private set; }
    public bool HasRelated => RelatedCount > 0;
    public bool IsBlocked => WaitingOnTasksCount > 0;
    public bool IsBlocking => BlockingCount > 0; // open tasks are waiting on this one: the card says so in red

    public string RelatedDisplay =>
        IsBlocked ? $"\U0001F517 Blocked: waiting on {WaitingOnTasksCount} task{(WaitingOnTasksCount == 1 ? "" : "s")}"
        : BlockingCount > 0 ? $"\U0001F517 Blocking {BlockingCount} task{(BlockingCount == 1 ? "" : "s")}"
        : $"\U0001F517 {RelatedCount} related task{(RelatedCount == 1 ? "" : "s")}";

    public string RelatedToolTip => "Linked to other tasks. Right-click, Related Tasks, opens one; the task screen lists them all.";

    public void SetLinkInfo(int related, int waitingOn, int blocking)
    {
        if (related == RelatedCount && waitingOn == WaitingOnTasksCount && blocking == BlockingCount) return;
        RelatedCount = related;
        WaitingOnTasksCount = waitingOn;
        BlockingCount = blocking;
        OnPropertyChanged(nameof(RelatedCount));
        OnPropertyChanged(nameof(HasRelated));
        OnPropertyChanged(nameof(IsBlocked));
        OnPropertyChanged(nameof(IsBlocking));
        OnPropertyChanged(nameof(RelatedDisplay));
    }

    private List<AttachmentViewModel> _attachments = [];
    public List<AttachmentViewModel> Attachments
    {
        get => _attachments;
        set
        {
            _attachments = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasAttachments));
            OnPropertyChanged(nameof(AttachmentsCountDisplay));
        }
    }

    public bool HasAttachments => Attachments.Count > 0;

    public string AttachmentsCountDisplay =>
        Attachments.Count == 0 ? string.Empty : $"📎 {Attachments.Count} attachment{(Attachments.Count == 1 ? "" : "s")}";

    // Used by Undo: copies every stored value from a freshly loaded copy of this same task onto
    // the card already on the board, so anything still holding this card (an open reminder, a drag,
    // the selection) keeps pointing at the live one. Screen state (IsVisible, IsSelected) is left
    // alone. A new stored field needs adding here as well as to the loader.
    public void TakeValuesFrom(CardViewModel other)
    {
        Title = other.Title;
        ColumnId = other.ColumnId;
        ProjectId = other.ProjectId;
        ProjectName = other.ProjectName;
        GoalId = other.GoalId;
        GoalName = other.GoalName;
        Priority = other.Priority;
        Color = other.Color;
        NeedsReview = other.NeedsReview;
        DueDate = other.DueDate;
        DueTime = other.DueTime;
        StartDate = other.StartDate;
        WaitingOn = other.WaitingOn;
        People = other.People;
        Notes = other.Notes;
        NextActions = other.NextActions;
        CustomValues = other.CustomValues;
        WebsiteUrl = other.WebsiteUrl;
        IsImported = other.IsImported;
        ForceEditOnComplete = other.ForceEditOnComplete;
        IsRecurring = other.IsRecurring;
        RecurrencePattern = other.RecurrencePattern;
        NextOccurrenceSpawned = other.NextOccurrenceSpawned;
        RecurrencesLeft = other.RecurrencesLeft;
        ShareId = other.ShareId;
        LastUpdated = other.LastUpdated;
        CompletedAt = other.CompletedAt;
        Flags = other.Flags;
        SubTasksPickOne = other.SubTasksPickOne;
        SubTasks = other.SubTasks;
        Attachments = other.Attachments;
    }
}
