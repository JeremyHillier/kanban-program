using KanbanApp.Models;
using KanbanApp.ViewModels;

namespace KanbanApp.Services;

// Report rows: which tasks a report takes, in what order and groups, and the lines that describe each one.
// Drawing them is in ReportService.Preview (on screen and printed) and ReportService.Pdf.
public static partial class ReportService
{
    // titleSearch, when given, narrows whatever else picks the tasks: a task's title must contain it (capitals ignored).
    // It is the one filter that still applies when unionFilters (custom filters) are used.
    //
    // unionFilters, when non-empty, REPLACES the six discrete filter params entirely for matching
    // purposes: a card is included if it matches ANY one of the selected saved custom filters (an
    // OR/union across filters, not an AND on top of the dropdowns above) - each captured slot's own
    // Due/DueFrom/DueTo is used as-is, independent of dueRangeFrom/dueRangeTo/includeNoDueDate below
    // (those are specific to this report's own due-date-range fields, not to the saved filters).
    public static List<ReportRow> BuildRows(
        IEnumerable<ColumnViewModel> columns,
        HashSet<string> includeColumns,
        List<string> projectFilter, List<string> priorityFilter, List<string> whoFilter, string goalFilter, string flagFilter, string dueFilter,
        DateTime? dueRangeFrom, DateTime? dueRangeTo, bool includeNoDueDate,
        List<CustomFilter>? unionFilters,
        string sortLevel1, string sortLevel2, string sortLevel3,
        ReportArchiveScope archiveScope = ReportArchiveScope.BoardOnly,
        IEnumerable<(CardViewModel Card, string ColumnName)>? archivedCards = null,
        DateTime? archivedFrom = null, DateTime? archivedTo = null,
        Func<CardViewModel, IReadOnlyList<CardEmailRecord>>? emailHistory = null, bool emailedOnly = false, string? titleSearch = null,
        IReadOnlyList<CustomFieldDef>? includeCustomFields = null, CustomFieldDef? customFilterField = null, string? customFilterText = null,
        DayOfWeek firstDayOfWeek = DayOfWeek.Monday, bool brief = false)
    {
        var search = titleSearch?.Trim();
        if (brief) includeCustomFields = null; // the short form is the task, its priority and when it is due
        // emailHistory looks up when a task was emailed (null when the report has no interest in that);
        // emailedOnly keeps only tasks that have been emailed at least once - a follow-up list.
        IReadOnlyList<CardEmailRecord> EmailsOf(CardViewModel card) => emailHistory?.Invoke(card) ?? [];

        bool CardMatches(CardViewModel card) =>
            (string.IsNullOrEmpty(search) || card.Title.Contains(search, StringComparison.OrdinalIgnoreCase))
            && CustomFieldMatches(card, customFilterField, customFilterText)
            && (unionFilters is { Count: > 0 }
                ? unionFilters.Any(f => Matches(card, f))
                : Matches(card, projectFilter, priorityFilter, whoFilter, goalFilter, flagFilter, dueFilter, dueRangeFrom, dueRangeTo, includeNoDueDate, firstDayOfWeek));

        var columnList = columns.ToList();
        var categoryOrder = columnList.Select(c => c.DisplayName).ToList();

        var rows = new List<ReportRow>();

        if (archiveScope != ReportArchiveScope.ArchivedOnly)
        {
            foreach (var column in columnList)
            {
                if (!includeColumns.Contains(column.Name)) continue;

                foreach (var card in column.Cards)
                {
                    if (!CardMatches(card)) continue;
                    var emails = EmailsOf(card);
                    if (emailedOnly && emails.Count == 0) continue;

                    rows.Add(BuildRow(card, column.DisplayName, isArchived: false, columnKey: column.Name, emails: emails, customFields: includeCustomFields));
                }
            }
        }

        if (archiveScope != ReportArchiveScope.BoardOnly && archivedCards is not null)
        {
            foreach (var (card, columnName) in archivedCards)
            {
                if (!CardMatches(card)) continue;
                if (archivedFrom is not null && (card.ArchivedAt is null || card.ArchivedAt.Value.Date < archivedFrom.Value.Date)) continue;
                if (archivedTo is not null && (card.ArchivedAt is null || card.ArchivedAt.Value.Date > archivedTo.Value.Date)) continue;
                var emails = EmailsOf(card);
                if (emailedOnly && emails.Count == 0) continue;

                rows.Add(BuildRow(card, columnName, isArchived: true, emails: emails, customFields: includeCustomFields));
            }
        }

        // Sorted here (not in BuildFixedDocument/SavePdf) so both rendering paths get the same order
        // for free: LINQ's GroupBy preserves input order within each group, so pre-sorting the flat
        // list before it's grouped downstream naturally orders rows within whatever group they land in.
        var today = DateTime.Today;
        foreach (var row in rows)
        {
            row.DueBucket = DueBucketOf(row.DueDate, today, firstDayOfWeek);
            row.Brief = brief;
        }
        return SortRows(rows, sortLevel1, sortLevel2, sortLevel3, categoryOrder);
    }

    public const string ThisWeek = "This Week";

    // A short row's priority and due date go on the title's own line, right-aligned, when both fit with this much
    // space between them; otherwise under the title, as in a full row. The same rule for the preview and the PDF.
    internal const double BesideGap = 24;

    internal static bool SharesTitleLine(double titleWidth, double detailsWidth, double available) =>
        titleWidth + BesideGap + detailsWidth <= available;

    // The due-date choices a report offers: the board's, with This Week after Within a Week.
    public static List<string> ReportDueOptions(IEnumerable<string> boardOptions)
    {
        var options = boardOptions.ToList();
        var at = options.IndexOf("Within a Week");
        options.Insert(at < 0 ? options.Count : at + 1, ThisWeek);
        return options;
    }

    // The last day of the week today falls in, for a week starting on firstDay (Settings: the week starts on Sunday or Monday).
    internal static DateTime EndOfWeek(DateTime today, DayOfWeek firstDay) =>
        today.Date.AddDays(6 - ((int)today.DayOfWeek - (int)firstDay + 7) % 7);

    // Grouping by due date: the groups, in the order a report lists them.
    internal static readonly string[] DueBuckets = ["Overdue", "Today", ThisWeek, "Later", "No Due Date"];

    internal static string DueBucketOf(DateTime? due, DateTime today, DayOfWeek firstDay)
    {
        if (due is not { } date) return "No Due Date";
        if (date.Date < today.Date) return "Overdue";
        if (date.Date == today.Date) return "Today";
        return date.Date <= EndOfWeek(today, firstDay) ? ThisWeek : "Later";
    }

    // What a summary-only report says when none of its tasks has sub-tasks.
    internal const string NoSubTasksText = "None of these tasks has sub-tasks.";

    public static List<SubTaskSummaryRow> BuildSubTaskSummary(List<ReportRow> rows) =>
        rows.SelectMany(r => r.SubTasks.Select(st => (ParentTitle: r.Title, SubTaskTitle: st.Title, st.IsDone, r.SubTasksPickOne)))
            .GroupBy(x => (x.ParentTitle, x.SubTaskTitle))
            .Select(g => new SubTaskSummaryRow
            {
                ParentTitle = g.Key.ParentTitle,
                SubTaskTitle = g.Key.SubTaskTitle,
                CompletedCount = g.Count(x => x.IsDone),
                TotalCount = g.Count(),
                IsChoice = g.Any(x => x.SubTasksPickOne)
            })
            .OrderBy(s => s.ParentTitle, StringComparer.OrdinalIgnoreCase)
            .ThenBy(s => s.SubTaskTitle, StringComparer.OrdinalIgnoreCase)
            .ToList();

    // The chosen custom fields a task holds a value in, in field order, as the report prints them: "Client: Dupont".
    private static List<(string Name, string Value)> ShownCustomFields(CardViewModel card, IReadOnlyList<CustomFieldDef>? fields) =>
        fields is null ? [] : fields.Select(f => (f.Name, Value: MainViewModel.CustomValueText(card, f))).Where(p => p.Value.Length > 0).ToList();

    // Whether the task's value in the field contains the text, capitals ignored. For a Yes / No field, "yes" is a task with it ticked and
    // "no" one without. No field, or no text, is no filter.
    internal static bool CustomFieldMatches(CardViewModel card, CustomFieldDef? field, string? text)
    {
        var wanted = text?.Trim();
        if (field is null || string.IsNullOrEmpty(wanted)) return true;

        var shown = MainViewModel.CustomValueText(card, field);
        if (field.Type == CustomFieldType.YesNo)
        {
            if (wanted.Equals("yes", StringComparison.OrdinalIgnoreCase) || wanted.Equals("y", StringComparison.OrdinalIgnoreCase)) return shown.Length > 0;
            if (wanted.Equals("no", StringComparison.OrdinalIgnoreCase) || wanted.Equals("n", StringComparison.OrdinalIgnoreCase)) return shown.Length == 0;
        }
        return shown.Contains(wanted, StringComparison.OrdinalIgnoreCase)
            || (card.CustomValues.GetValueOrDefault(field.Slot) ?? string.Empty).Contains(wanted, StringComparison.OrdinalIgnoreCase);
    }

    private static ReportRow BuildRow(CardViewModel card, string columnName, bool isArchived, string? columnKey = null, IReadOnlyList<CardEmailRecord>? emails = null,
        IReadOnlyList<CustomFieldDef>? customFields = null) => new()
    {
        Emailed = emails is { Count: > 0 } ? MainViewModel.EmailSummaryText(emails) : null,
        CustomFields = ShownCustomFields(card, customFields),
        CardId = card.Id,
        Title = card.Title,
        ColumnName = columnName,
        ColumnKey = columnKey,
        ProjectName = card.ProjectName,
        Priority = card.Priority,
        PriorityRank = card.PriorityRank,
        DueDate = card.DueDate,
        StartDate = card.StartDate,
        WaitingOn = card.WaitingOn,
        Who = card.WhoId is null ? null : card.WhoName,
        People = card.People.Select(p => p.Name).ToList(),
        GoalName = card.GoalName,
        Flags = card.Flags.Select(f => f.Name).ToList(),
        SubTasks = card.SubTasks.Select(s => (s.Title, s.IsDone)).ToList(),
        SubTasksPickOne = card.SubTasksPickOne,
        Notes = card.Notes,
        ArchivedAt = card.ArchivedAt,
        CompletedAt = card.CompletedAt,
        IsArchived = isArchived
    };

    private static bool Matches(CardViewModel card, List<string> projectFilter, List<string> priorityFilter, List<string> whoFilter,
        string goalFilter, string flagFilter, string dueFilter, DateTime? dueRangeFrom = null, DateTime? dueRangeTo = null, bool includeNoDueDate = false,
        DayOfWeek firstDayOfWeek = DayOfWeek.Monday)
    {
        if (projectFilter.Count > 0 && !projectFilter.Contains(card.ProjectName)) return false;
        if (priorityFilter.Count > 0 && !priorityFilter.Contains(card.Priority)) return false;

        if (whoFilter.Count > 0)
        {
            // A shared task counts for each of its people.
            var matchesWho = card.People.Count == 0 ? whoFilter.Contains("Unassigned") : card.People.Any(p => whoFilter.Contains(p.Name));
            if (!matchesWho) return false;
        }

        if (goalFilter == "Unassigned")
        {
            if (card.GoalId is not null) return false;
        }
        else if (goalFilter != "All" && card.GoalName != goalFilter) return false;

        if (flagFilter == "Unassigned")
        {
            if (card.Flags.Count > 0) return false;
        }
        else if (flagFilter != "All" && card.Flags.All(f => f.Name != flagFilter)) return false;

        // A due-date range (set on the report itself, not part of a saved custom filter) takes
        // priority over the preset Due bucket when both happen to be present.
        if (dueRangeFrom is not null || dueRangeTo is not null)
        {
            var inRange = card.DueDate is not null
                && (dueRangeFrom is null || card.DueDate.Value.Date >= dueRangeFrom.Value.Date)
                && (dueRangeTo is null || card.DueDate.Value.Date <= dueRangeTo.Value.Date);
            var noDueDateOk = includeNoDueDate && card.DueDate is null;
            if (!inRange && !noDueDateOk) return false;
        }
        else if (dueFilter != "All")
        {
            var today = DateTime.Today;
            var matchesDue = dueFilter switch
            {
                "Today" => (card.DueDate is not null && card.DueDate.Value.Date <= today) || MainViewModel.StartsBetween(card, today, today),
                "Tomorrow" => card.DueDate?.Date == today.AddDays(1) || MainViewModel.StartsBetween(card, today.AddDays(1), today.AddDays(1)),
                "Within a Week" => (card.DueDate is not null && card.DueDate.Value.Date >= today && card.DueDate.Value.Date <= today.AddDays(7)) || MainViewModel.StartsBetween(card, today, today.AddDays(7)),
                // Reports only: overdue, and everything due by the end of this week.
                "This Week" => (card.DueDate is not null && card.DueDate.Value.Date <= EndOfWeek(today, firstDayOfWeek)) || MainViewModel.StartsBetween(card, today, EndOfWeek(today, firstDayOfWeek)),
                "No Due Date" => card.DueDate is null,
                _ => true
            };
            if (!matchesDue) return false;
        }

        return true;
    }

    private static bool Matches(CardViewModel card, CustomFilter filter) =>
        Matches(card, filter.Project, filter.Priority, filter.Who, "All", filter.Flag, filter.Due,
            ParseDate(filter.DueFrom), ParseDate(filter.DueTo))
        && (filter.Goal.Count == 0 || (card.GoalId is null ? filter.Goal.Contains("Unassigned") : filter.Goal.Contains(card.GoalName)))
        && !IsExcluded(card, filter);

    // The right-click exclusions of a saved filter: any excluded project, priority, person or goal hides the task.
    private static bool IsExcluded(CardViewModel card, CustomFilter filter)
    {
        if (filter.ExcludeProject.Contains(card.ProjectName) || filter.ExcludePriority.Contains(card.Priority)) return true;
        if (filter.ExcludeWho.Count > 0)
        {
            var hidden = card.People.Count == 0 ? filter.ExcludeWho.Contains("Unassigned") : card.People.Any(p => filter.ExcludeWho.Contains(p.Name));
            if (hidden) return true;
        }
        if (filter.ExcludeGoal.Count == 0) return false;
        return (card.GoalId is null && filter.ExcludeGoal.Contains("Unassigned")) || (card.GoalId is not null && filter.ExcludeGoal.Contains(card.GoalName));
    }

    private static DateTime? ParseDate(string? value) => DateTime.TryParse(value, out var parsed) ? parsed : null;


    // Ranks by the board's own column order (categoryOrder, taken from the Columns passed into
    // BuildRows - already in SortOrder) rather than alphabetically, so the default To Do/In
    // Progress/On Hold/Waiting/Done ordering falls out for free. Archived rows carry whatever
    // column they were archived from, but are always ranked last, as their own "Archived" tier.
    private static int CategoryRank(ReportRow row, List<string> categoryOrder)
    {
        if (row.IsArchived) return categoryOrder.Count + 1;
        var index = categoryOrder.IndexOf(row.ColumnName);
        return index < 0 ? categoryOrder.Count : index;
    }

    // Sorts the flat row list by up to three keys before it's grouped downstream ("None" entries are
    // skipped). Category maps to the same ColumnName field GroupBy calls "Status" - the Add/Edit Task
    // dialog calls the column-selection field "Category", so this reuses that naming for consistency
    // in the UI even though the underlying model field is ColumnName.
    private static List<ReportRow> SortRows(List<ReportRow> rows, string sortLevel1, string sortLevel2, string sortLevel3, List<string> categoryOrder)
    {
        var keys = new[] { sortLevel1, sortLevel2, sortLevel3 }.Where(k => !string.IsNullOrEmpty(k) && k != "None").ToList();
        if (keys.Count == 0) return rows;

        var ordered = ApplyOrderBy(rows, keys[0], categoryOrder);
        for (var i = 1; i < keys.Count; i++)
        {
            ordered = ApplyThenBy(ordered, keys[i], categoryOrder);
        }
        return ordered.ToList();
    }

    private static IOrderedEnumerable<ReportRow> ApplyOrderBy(IEnumerable<ReportRow> rows, string key, List<string> categoryOrder) => key switch
    {
        "Category" => rows.OrderBy(r => CategoryRank(r, categoryOrder)),
        "Priority" => rows.OrderBy(r => r.PriorityRank),
        "Who" => rows.OrderBy(LeadOf, StringComparer.OrdinalIgnoreCase),
        "Due Date" => rows.OrderBy(r => r.DueDate ?? DateTime.MaxValue),
        "Completed Date" => rows.OrderBy(r => r.CompletedAt ?? DateTime.MaxValue), // unfinished tasks last
        "Project" => rows.OrderBy(r => r.ProjectName, StringComparer.OrdinalIgnoreCase),
        "Goal" => rows.OrderBy(r => r.GoalName, StringComparer.OrdinalIgnoreCase),
        _ => rows.OrderBy(_ => 0)
    };

    private static IOrderedEnumerable<ReportRow> ApplyThenBy(IOrderedEnumerable<ReportRow> rows, string key, List<string> categoryOrder) => key switch
    {
        "Category" => rows.ThenBy(r => CategoryRank(r, categoryOrder)),
        "Priority" => rows.ThenBy(r => r.PriorityRank),
        "Who" => rows.ThenBy(LeadOf, StringComparer.OrdinalIgnoreCase),
        "Due Date" => rows.ThenBy(r => r.DueDate ?? DateTime.MaxValue),
        "Completed Date" => rows.ThenBy(r => r.CompletedAt ?? DateTime.MaxValue),
        "Project" => rows.ThenBy(r => r.ProjectName, StringComparer.OrdinalIgnoreCase),
        "Goal" => rows.ThenBy(r => r.GoalName, StringComparer.OrdinalIgnoreCase),
        _ => rows
    };

    internal static List<IGrouping<string, ReportRow>> GroupRows(List<ReportRow> rows, string groupBy) => groupBy switch
    {
        "Status" => rows.GroupBy(r => r.ColumnName).ToList(),
        "Project" => rows.GroupBy(r => r.ProjectName).OrderBy(g => g.Key).ToList(),
        "Priority" => rows.GroupBy(r => r.Priority).OrderBy(g => g.Min(r => r.PriorityRank)).ThenBy(g => g.Key).ToList(),
        // A shared task is listed under each of its people, not just the lead.
        "Who" => rows.SelectMany(r => WhoKeys(r).Select(name => (name, r))).GroupBy(x => x.name, x => x.r).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase).ToList(),
        "Goal" => rows.GroupBy(r => r.GoalName).OrderBy(g => g.Key).ToList(),
        "Due" => rows.GroupBy(r => r.DueBucket).OrderBy(g => Array.IndexOf(DueBuckets, g.Key)).ToList(),
        _ => rows.GroupBy(_ => string.Empty).ToList()
    };

    // Rows built before tasks could be shared have only Who.
    private static List<string> WhoKeys(ReportRow row) =>
        row.People.Count > 0 ? row.People : [string.IsNullOrWhiteSpace(row.Who) ? "Unassigned" : row.Who];

    private static string LeadOf(ReportRow row) => WhoKeys(row)[0];

    // whoGroup is the person whose section the row is being printed in, when the report is grouped
    // by Who: a shared task then says whose sections it also appears in.
    internal static List<string> BuildMetaParts(ReportRow row, string? whoGroup = null)
    {
        if (row.Brief) return [$"Priority: {row.Priority}", row.DueDate is { } due ? $"Due {due:MMM d, yyyy}" : "No due date"];

        var parts = new List<string>
        {
            $"Status: {row.ColumnName}{(row.IsArchived ? " (Archived)" : "")}",
            $"Project: {row.ProjectName}",
            $"Priority: {row.Priority}"
        };

        if (row.StartDate is not null) parts.Add($"Start {row.StartDate:MMM d, yyyy}");
        if (!string.IsNullOrWhiteSpace(row.WaitingOn)) parts.Add($"Waiting on: {row.WaitingOn}");
        if (row.DueDate is not null) parts.Add($"Due {row.DueDate:MMM d, yyyy}");
        if (row.CompletedAt is not null) parts.Add($"Completed {row.CompletedAt:MMM d, yyyy h:mm tt}");
        var others = whoGroup is null ? [] : row.People.Where(p => !string.Equals(p, whoGroup, StringComparison.OrdinalIgnoreCase)).ToList();
        parts.Add(string.IsNullOrWhiteSpace(row.Who) ? "Unassigned"
            : others.Count == 0 ? $"Who: {row.Who}"
            : $"Who: {row.Who} (shared - also listed under {string.Join(", ", others)})");
        if (row.GoalName != "No Goal") parts.Add($"Goal: {row.GoalName}");
        if (row.Flags.Count > 0) parts.Add($"Flags: {string.Join(", ", row.Flags)}");
        if (row.SubTasks.Count > 0 && row.SubTasksPickOne) parts.Add(SubTaskRules.ChoiceText(row.SubTasks));
        else if (row.SubTasks.Count > 0)
        {
            var done = row.SubTasks.Count(s => s.IsDone);
            parts.Add($"Sub-tasks: {done}/{row.SubTasks.Count}");
        }

        return parts;
    }

    private static string BuildStatusSummary(List<ReportRow> rows)
    {
        var counts = rows.GroupBy(r => r.IsArchived ? "Archived" : r.ColumnName)
            .OrderByDescending(g => g.Count())
            .Select(g => $"{g.Key}: {g.Count()}");
        return string.Join("   •   ", counts);
    }
}
