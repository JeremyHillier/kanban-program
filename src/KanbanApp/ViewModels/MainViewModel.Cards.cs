using KanbanApp.Models;

namespace KanbanApp.ViewModels;

// Core card CRUD: create, full edit, the board's quick-edit setters (priority/due date/who/
// project/flags/sub-tasks), delete, and move between columns (including the recurring-task
// next-occurrence spawn hookup in MoveCard).
public partial class MainViewModel
{
    public CardViewModel AddCard(string title, ColumnViewModel column, ProjectViewModel? project, string priority, DateTime? dueDate, PersonViewModel? who,
        bool isRecurring, string? recurrencePattern, GoalViewModel? goal, List<FlagViewModel>? flags = null, List<SubTaskViewModel>? subTasks = null,
        string? notes = null, bool isImported = false, List<AttachmentViewModel>? attachments = null, bool forceEditOnComplete = false,
        string? websiteUrl = null, string? dueTime = null, DateTime? startDate = null, string? waitingOn = null,
        IReadOnlyList<PersonViewModel>? people = null, int? recurrencesLeft = null, string? color = null, IReadOnlyDictionary<int, string>? customValues = null,
        bool subTasksPickOne = false, string? nextActions = null)
    {
        flags ??= [];
        subTasks ??= [];
        if (subTasksPickOne) subTasks = OnePicked(subTasks);
        attachments ??= [];
        if (dueDate is null) dueTime = null;
        // `people` is everyone, lead first; callers with just one person pass `who` and leave it out.
        people ??= who is null ? [] : [who];
        using var undo = RecordUndo(DescribeAction("Add", title.Trim()), []);
        var card = _db.AddCard(column.Id, title.Trim(), project?.Id, column.Name, priority, dueDate, people.FirstOrDefault()?.Id, isRecurring, recurrencePattern, goal?.Id, notes, isImported, forceEditOnComplete, websiteUrl, dueTime, startDate,
            string.IsNullOrWhiteSpace(waitingOn) ? null : waitingOn.Trim(), isRecurring ? recurrencesLeft : null, customValues, subTasksPickOne,
            string.IsNullOrWhiteSpace(nextActions) ? null : nextActions.Trim());
        RememberWaitingOn(waitingOn);
        StampDayRange(isRecurring, recurrencePattern);
        StampPathLink(websiteUrl);
        _db.SetCardFlags(card.Id, flags.Select(f => f.Id), record: false); // a new task's history starts with "Created"
        _db.SetCardPeople(card.Id, people.Select(p => p.Id), record: false);
        var subTaskItems = _db.SetCardSubTasks(card.Id, subTasks.Select(s => (s.Title, s.IsDone)).ToList(), record: false);
        var attachmentItems = _db.SetCardAttachments(card.Id, attachments.Select(a => (a.FilePath, a.DisplayName, a.AddedDate)).ToList());
        var cardVm = new CardViewModel(card)
        {
            PriorityList = Priorities,
            ProjectName = project?.Name ?? "No Project",
            GoalName = goal?.Name ?? "No Goal",
            People = people,
            Flags = flags,
            SubTasks = subTaskItems.Select(s => new SubTaskViewModel(s)).ToList(),
            Attachments = attachmentItems.Select(a => new AttachmentViewModel(a)).ToList(),
            LastUpdated = card.LastUpdated
        };
        // The colour has its own write (see SetCardColor); a new task picks it on the task screen.
        if (CardColors.Get(color)?.Key is { } colorKey)
        {
            cardVm.Color = colorKey;
            _db.SetCardColor(cardVm.Id, colorKey);
        }
        column.Cards.Add(cardVm);
        _recording?.CreatedIds.Add(cardVm.Id);

        RefreshAfterCardChange(cardVm);

        return cardVm;
    }

    // Deliberately no default values: every field is overwritten, so a caller that left one out
    // would silently clear it on save. Without defaults, forgetting a field is a compile error.
    public void EditCard(CardViewModel card, string title, ColumnViewModel newColumn, ProjectViewModel? project, string priority, DateTime? dueDate, IReadOnlyList<PersonViewModel>? people,
        bool isRecurring, string? recurrencePattern, GoalViewModel? goal, List<FlagViewModel>? flags, List<SubTaskViewModel>? subTasks,
        string? notes, List<AttachmentViewModel>? attachments, bool forceEditOnComplete,
        string? websiteUrl, string? dueTime, DateTime? startDate, string? waitingOn, int? recurrencesLeft,
        IReadOnlyDictionary<int, string>? customValues = null, bool? subTasksPickOne = null, string? nextActions = null)
    {
        if (string.IsNullOrWhiteSpace(title)) return;

        using var undo = RecordUndo(DescribeAction("Edit", [card]), [card]);
        StampDayRange(isRecurring, recurrencePattern);
        StampPathLink(websiteUrl);

        flags ??= [];
        subTasks ??= [];
        attachments ??= [];
        var previousAttachments = card.Attachments;

        card.Title = title.Trim();
        card.ProjectId = project?.Id;
        card.ProjectName = project?.Name ?? "No Project";
        card.Priority = priority;
        card.DueDate = dueDate;
        card.DueTime = dueDate is null ? null : dueTime;
        card.StartDate = startDate;
        card.WaitingOn = waitingOn;
        RememberWaitingOn(waitingOn);
        card.People = people ?? [];
        card.IsRecurring = isRecurring;
        card.RecurrencePattern = recurrencePattern;
        card.RecurrencesLeft = isRecurring ? recurrencesLeft : null;
        card.GoalId = goal?.Id;
        card.GoalName = goal?.Name ?? "No Goal";
        card.Flags = flags;
        card.Notes = notes;
        card.ForceEditOnComplete = forceEditOnComplete;
        card.WebsiteUrl = websiteUrl;
        // Unlike the fields above, no values given means leave them as they are: only the task window knows the custom fields.
        if (customValues is not null) card.CustomValues = customValues;
        // The same for pick one: only the task window and an Excel file say; null leaves it as it is.
        if (subTasksPickOne is { } pickOne) card.SubTasksPickOne = pickOne;
        if (nextActions is not null) card.NextActions = nextActions; // likewise; empty clears them
        if (card.SubTasksPickOne) subTasks = OnePicked(subTasks);

        PersistCard(card);
        _db.SetCardFlags(card.Id, flags.Select(f => f.Id));
        PersistPeople(card);
        var subTaskItems = _db.SetCardSubTasks(card.Id, subTasks.Select(s => (s.Title, s.IsDone)).ToList());
        card.SubTasks = subTaskItems.Select(s => new SubTaskViewModel(s)).ToList();
        var attachmentItems = _db.SetCardAttachments(card.Id, attachments.Select(a => (a.FilePath, a.DisplayName, a.AddedDate)).ToList());
        card.Attachments = attachmentItems.Select(a => new AttachmentViewModel(a)).ToList();
        DeleteOrphanedAttachmentFiles(card.Id, previousAttachments, attachments);

        var sourceColumn = Columns.FirstOrDefault(c => c.Cards.Contains(card));
        if (sourceColumn is not null && sourceColumn != newColumn)
        {
            MoveCard(card, newColumn);
        }

        RefreshAfterCardChange(card);
    }

    public void AddAttachmentToCard(CardViewModel card, string filePath, string displayName)
    {
        var updatedAttachments = card.Attachments
            .Select(a => (a.FilePath, a.DisplayName, a.AddedDate))
            .Append((filePath, displayName, DateTime.Now))
            .ToList();

        var attachmentItems = _db.SetCardAttachments(card.Id, updatedAttachments);
        card.Attachments = attachmentItems.Select(a => new AttachmentViewModel(a)).ToList();
        PersistCard(card);
    }

    public void SetSubTaskDone(CardViewModel card, SubTaskViewModel subTask, bool isDone)
    {
        using var undo = RecordUndo(DescribeAction(isDone ? "Tick a sub-task of" : "Untick a sub-task of", [card]), [card]);
        subTask.IsDone = isDone;
        _db.SetSubTaskDone(subTask.Id, isDone);
        card.RefreshSubTaskProgress();
    }

    // For a task whose sub-tasks are choices: picks this one (the others are unpicked), or none when null. One Undo step.
    public void PickSubTask(CardViewModel card, SubTaskViewModel? subTask)
    {
        if (card.SubTasks.All(s => s.IsDone == (s == subTask))) return;

        using var undo = RecordUndo(DescribeAction(subTask is null ? "Clear the sub-task choice of" : "Choose a sub-task of", [card]), [card]);
        foreach (var each in card.SubTasks) each.IsDone = each == subTask;
        _db.SetPickedSubTask(card.Id, subTask?.Id);
        card.RefreshSubTaskProgress();
    }

    private static List<SubTaskViewModel> OnePicked(List<SubTaskViewModel> subTasks)
    {
        var kept = SubTaskRules.KeepFirstPicked(subTasks.Select(s => (s.Title, s.IsDone)));
        return kept.Select(s => new SubTaskViewModel(new SubTaskItem { Title = s.Title, IsDone = s.IsDone })).ToList();
    }

    public void AddFlagToCard(CardViewModel card, FlagViewModel flag)
    {
        if (card.Flags.Any(f => f.Id == flag.Id)) return;

        using var undo = RecordUndo(DescribeAction("Flag", [card]), [card]);
        card.Flags = card.Flags.Append(flag).ToList();
        _db.SetCardFlags(card.Id, card.Flags.Select(f => f.Id));
    }

    // Writes the card's current state back to the database. Every caller below had previously spelled
    // out the same twelve-argument UpdateCard call, each assigning the changed property to the card
    // first and then passing that same value through again - which is how a newly added column can
    // silently get dropped from one path but not the others. Reading straight off the card removes
    // that whole failure mode: a new field is added in one place.
    private void PersistCard(CardViewModel card)
    {
        card.LastUpdated = _db.UpdateCard(card.Id, card.Title, card.ProjectId, card.Priority, card.DueDate, card.WhoId,
            card.IsRecurring, card.RecurrencePattern, card.GoalId, card.Notes, card.ForceEditOnComplete, card.WebsiteUrl, card.DueTime, card.StartDate, card.WaitingOn,
            card.RecurrencesLeft, card.CustomValues, card.SubTasksPickOne, card.NextActions);
    }

    // The follow-up every card change shares: re-test the changed card against the active filters,
    // re-apply the sort, and refresh the dashboard counts and overdue highlighting.
    private void RefreshAfterCardChange(CardViewModel? changed = null)
    {
        // The column's live list picks the change up by itself (see ColumnViewModel.CardsView).
        if (changed is not null) SetCardVisible(changed, MatchesFilters(changed));
        ApplySort();
        RefreshDashboardStats();
    }

    public void SetCardPriority(CardViewModel card, string priority)
    {
        if (card.Priority == priority) return;

        using var undo = RecordUndo(DescribeAction("Change priority of", [card]), [card]);
        card.Priority = priority;
        PersistCard(card);
        RefreshAfterCardChange(card);
    }

    // A background colour for the card (a CardColors key), or none. Undo puts the old one back.
    public void SetCardColor(CardViewModel card, string? color)
    {
        color = CardColors.Get(color)?.Key;
        if (card.Color == color) return;

        using var undo = RecordUndo(DescribeAction("Change colour of", [card]), [card]);
        card.Color = color;
        _db.SetCardColor(card.Id, color);
    }

    public void SetCardDueDate(CardViewModel card, DateTime? dueDate)
    {
        if (card.DueDate == dueDate) return;

        using var undo = RecordUndo(DescribeAction("Change due date of", [card]), [card]);
        card.DueDate = dueDate;
        if (dueDate is null) card.DueTime = null;
        if (dueDate is not null && card.StartDate > dueDate) card.StartDate = dueDate; // a start can never be after the due date
        PersistCard(card);
        RefreshAfterCardChange(card);
    }

    // Both dates at once (dragging a task on the Timeline). The same rules as SetCardDueDate: no due date means no
    // time, and a start never stays after the due date.
    public void SetCardDates(CardViewModel card, DateTime? start, DateTime? due)
    {
        if (start is not null && due is not null && start > due) start = due;
        if (card.StartDate == start && card.DueDate == due) return;

        using var undo = RecordUndo(DescribeAction("Move", [card]), [card]);
        card.StartDate = start;
        card.DueDate = due;
        if (due is null) card.DueTime = null;
        PersistCard(card);
        RefreshAfterCardChange(card);
    }

    // Makes this one person the whole assignment (or nobody, for null).
    public void SetCardWho(CardViewModel card, PersonViewModel? who) => SetCardPeople(card, who is null ? [] : [who]);

    // Everyone the task is assigned to, lead first.
    public void SetCardPeople(CardViewModel card, IReadOnlyList<PersonViewModel> people)
    {
        if (card.People.Select(p => p.Id).SequenceEqual(people.Select(p => p.Id))) return;

        using var undo = RecordUndo(DescribeAction("Reassign", [card]), [card]);
        card.People = people;
        PersistCard(card);
        PersistPeople(card);
        RefreshAfterCardChange(card);
    }

    // Ticks one person on or off a task, as the card's Assigned menu does. A newly ticked person
    // goes on the end, so the lead only changes when the lead is the one taken off.
    public void ToggleCardPerson(CardViewModel card, PersonViewModel person) =>
        SetCardPeople(card, card.IsAssignedTo(person.Id)
            ? card.People.Where(p => p.Id != person.Id).ToList()
            : [.. card.People, person]);

    private void PersistPeople(CardViewModel card) => _db.SetCardPeople(card.Id, card.People.Select(p => p.Id));

    // Blank or null clears it.
    public void SetCardWaitingOn(CardViewModel card, string? waitingOn)
    {
        var cleaned = string.IsNullOrWhiteSpace(waitingOn) ? null : waitingOn.Trim();
        if (card.WaitingOn == cleaned) return;

        using var undo = RecordUndo(DescribeAction(cleaned is null ? "Clear waiting-on of" : "Set waiting-on of", [card]), [card]);
        card.WaitingOn = cleaned;
        RememberWaitingOn(cleaned);
        PersistCard(card);
        RefreshAfterCardChange(card);
    }

    public void SetCardProject(CardViewModel card, ProjectViewModel project)
    {
        if (card.ProjectId == project.Id) return;

        using var undo = RecordUndo(DescribeAction("Change project of", [card]), [card]);
        card.ProjectId = project.Id;
        card.ProjectName = project.Name;
        PersistCard(card);
        RefreshAfterCardChange(card);
    }

    public void SetCardGoal(CardViewModel card, GoalViewModel? goal)
    {
        if (card.GoalId == goal?.Id) return;

        using var undo = RecordUndo(DescribeAction(goal is null ? "Clear goal of" : "Change goal of", [card]), [card]);
        card.GoalId = goal?.Id;
        card.GoalName = goal?.Name ?? "No Goal";
        PersistCard(card);
        RefreshAfterCardChange(card);
    }

    // spawnNextOccurrence lets deleting an incomplete recurring task ("skip today, but keep the
    // series going") behave like the MoveCard-to-Done completion path below, without requiring the
    // card to ever actually reach Done. Guarded the same way: only recurring, only if it hasn't
    // already spawned (so completing then later deleting the same card can't double-spawn).
    public void DeleteCard(CardViewModel? card, bool spawnNextOccurrence = false)
    {
        if (card is null) return;

        using var undo = RecordUndo(DescribeAction("Delete", [card]), [card]);

        var column = Columns.FirstOrDefault(c => c.Cards.Contains(card));

        if (spawnNextOccurrence && card.HasNextOccurrence)
        {
            SpawnNextOccurrence(card, column); // skipped: the next one starts where this one was
        }
        ReconcileAttachmentLocations(card, "Deleted");
        column?.Cards.Remove(card);
        _recording?.Removed.TryAdd(card.Id, card);
        _db.DeleteCard(card.Id, card.Title, column?.Name ?? "Unknown");
        RefreshDashboardStats();
    }

    // Skip, on a repeating task's right-click menu: this one goes to Deleted and the next one comes up in the same
    // column, as deleting it with the series kept going does, as one Undo step called Skip.
    public void SkipOccurrence(CardViewModel card)
    {
        if (!card.HasNextOccurrence) return;
        using var undo = RecordUndo(DescribeAction("Skip", [card]), [card]);
        DeleteCard(card, spawnNextOccurrence: true);
    }

    // A copy of the card in the same column with every field carried over, for starting a similar
    // task without retyping it. Sub-tasks come across unticked, since the copy is new work. Attached
    // files don't: each file lives in its own task's folder and is moved or removed along with that
    // task, so two tasks sharing one would lose it when either was archived or deleted.
    public CardViewModel? DuplicateCard(CardViewModel card)
    {
        var column = Columns.FirstOrDefault(c => c.Cards.Contains(card));
        if (column is null) return null;

        using var undo = RecordUndo(DescribeAction("Duplicate", [card]), []);

        var freshSubTasks = card.SubTasks
            .Select(s => new SubTaskViewModel(new SubTaskItem { Title = s.Title, IsDone = false }))
            .ToList();

        var copy = AddCard($"{card.Title} (copy)", column,
            Projects.FirstOrDefault(p => p.Id == card.ProjectId), card.Priority, card.DueDate,
            card.People.FirstOrDefault(), card.IsRecurring, card.RecurrencePattern,
            Goals.FirstOrDefault(g => g.Id == card.GoalId), [.. card.Flags], freshSubTasks, card.Notes,
            forceEditOnComplete: card.ForceEditOnComplete, websiteUrl: card.WebsiteUrl, dueTime: card.DueTime, startDate: card.StartDate,
            waitingOn: card.WaitingOn, people: [.. card.People], recurrencesLeft: card.RecurrencesLeft, customValues: card.CustomValues,
            subTasksPickOne: card.SubTasksPickOne, nextActions: card.NextActions);
        if (RichNotesOf(card) is { } formatted) SaveRichNotes(copy, formatted);
        return copy;
    }

    private void MoveCard(CardViewModel card, ColumnViewModel targetColumn)
    {
        var sourceColumn = Columns.FirstOrDefault(c => c.Cards.Contains(card));
        if (sourceColumn is null || sourceColumn == targetColumn) return;

        // Waiting on a task that is still open: not finished, and the board is told why (MainViewModel.BlockedDone.cs).
        if (RefusesDone(card, targetColumn))
        {
            DoneRefused?.Invoke(card);
            return;
        }

        using var undo = RecordUndo(DescribeAction("Move", [card], $"to {targetColumn.DisplayName}"), [card]);

        sourceColumn.Cards.Remove(card);
        card.ColumnId = targetColumn.Id;
        targetColumn.Cards.Add(card);

        card.LastUpdated = _db.MoveCard(card.Id, targetColumn.Id, card.Title, sourceColumn.Name, targetColumn.Name);
        card.CompletedAt = targetColumn.Name == "Done" ? card.LastUpdated : null;
        ReconcileAttachmentLocations(card, targetColumn.Name == "Done" ? "Done" : null);

        // A finished task isn't waiting on anything any more.
        if (targetColumn.Name == "Done" && card.IsWaiting)
        {
            card.WaitingOn = null;
            PersistCard(card);
        }

        if (targetColumn.Name == "Done" && card.HasNextOccurrence)
        {
            SpawnNextOccurrence(card, sourceColumn); // the next one starts in the column this one left
            card.NextOccurrenceSpawned = true;
            _db.MarkNextOccurrenceSpawned(card.Id);
        }

        // No card passed: moving between columns can't change whether a card matches the filters
        // (none of them look at the column), so re-testing it would be wasted work.
        RefreshAfterCardChange();
    }
}
