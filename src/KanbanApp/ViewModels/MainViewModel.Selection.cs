using KanbanApp.Models;
namespace KanbanApp.ViewModels;

// Picking cards - a plain click picks one, Ctrl+click and Shift+click several - so they can be handled together: dragged to
// another column or as a block to a new place in their own column, or changed from the right-click
// menu. Selection is screen state only and is never saved.
public partial class MainViewModel
{
    private CardViewModel? _selectionAnchor;

    // Selected cards in board order (column by column, top to bottom). Only cards currently shown
    // count - ApplyFilters deselects anything it hides, and hiding a column deselects its cards, so
    // this is belt and braces.
    public List<CardViewModel> SelectedCards =>
        Columns.Where(c => !c.IsHidden).SelectMany(c => c.Cards).Where(c => c.IsSelected && c.IsVisible).ToList();

    public int SelectedCardCount => SelectedCards.Count;

    private void NotifySelectionChanged()
    {
        OnPropertyChanged(nameof(SelectedCardCount));
        OnPropertyChanged(nameof(ShowSelectedCount));
    }

    // The Selected count at the top of the board: for two or more, since a plain click picks one.
    public bool ShowSelectedCount => SelectedCardCount > 1;

    // A plain click: just this card, so Delete and the right-click menu act on it.
    public void SelectOnlyCard(CardViewModel card)
    {
        foreach (var other in Columns.SelectMany(c => c.Cards).Where(c => c.IsSelected && c != card)) other.IsSelected = false;
        card.IsSelected = true;
        _selectionAnchor = card;
        NotifySelectionChanged();
    }

    public void ToggleCardSelection(CardViewModel card)
    {
        card.IsSelected = !card.IsSelected;
        _selectionAnchor = card;
        NotifySelectionChanged();
    }

    // Shift+click: everything between the last card clicked and this one, in the list as shown. A
    // range can't span columns, so a Shift+click in a different column just selects that card.
    public void SelectCardRange(CardViewModel card)
    {
        var column = Columns.FirstOrDefault(c => c.Cards.Contains(card));
        if (column is null) return;

        var shown = column.Cards.Where(c => c.IsVisible).ToList();
        var from = _selectionAnchor is null ? -1 : shown.IndexOf(_selectionAnchor);
        var to = shown.IndexOf(card);
        if (from < 0 || to < 0)
        {
            ToggleCardSelection(card);
            return;
        }

        for (var i = Math.Min(from, to); i <= Math.Max(from, to); i++) shown[i].IsSelected = true;
        NotifySelectionChanged();
    }

    public void ClearCardSelection()
    {
        foreach (var card in Columns.SelectMany(c => c.Cards).Where(c => c.IsSelected)) card.IsSelected = false;
        _selectionAnchor = null;
        NotifySelectionChanged();
    }

    // Moves each card that isn't already in the target column there, in board order, exactly as
    // moving them one at a time would (history, completion time, recurring next occurrence).
    // Returns the cards that actually moved.
    public List<CardViewModel> MoveCards(IEnumerable<CardViewModel> cards, ColumnViewModel targetColumn)
    {
        var moving = cards.Where(c => !targetColumn.Cards.Contains(c)).ToList();
        if (moving.Count == 0) return moving;

        using var undo = RecordUndo(DescribeAction("Move", moving, $"to {targetColumn.DisplayName}"), moving);
        foreach (var card in moving) MoveCard(card, targetColumn);
        return moving.Where(targetColumn.Cards.Contains).ToList(); // not one refused Done for waiting on an open task
    }

    // Drag-reorder within a column for one or more cards: they end up together, in their current
    // order, at newIndex (counted in the column before any of them move, the same as the drop
    // target). Persists the column's order and switches to manual sort, since otherwise the next
    // automatic re-sort would undo the drag.
    //
    // Only the dragged cards are moved, so nothing else in the column is disturbed: one Move for a
    // single card, and for a group two passes - each card to the end, then the block back into
    // place - which is 2 moves per card however far it travels.
    public void ReorderCardsWithinColumn(IEnumerable<CardViewModel> cards, ColumnViewModel column, int newIndex)
    {
        var list = column.Cards;
        var draggedSet = cards.ToHashSet();
        var dragged = list.Where(draggedSet.Contains).ToList();
        if (dragged.Count == 0) return;

        using var undo = RecordUndo(DescribeAction("Reorder", dragged), [], column);

        var insertAt = list.Take(Math.Clamp(newIndex, 0, list.Count)).Count(c => !draggedSet.Contains(c));
        var rest = list.Where(c => !draggedSet.Contains(c)).ToList();
        var final = rest.Take(insertAt).Concat(dragged).Concat(rest.Skip(insertAt)).ToList();

        if (!final.SequenceEqual(list))
        {
            if (dragged.Count == 1)
            {
                list.Move(list.IndexOf(dragged[0]), insertAt);
            }
            else
            {
                foreach (var card in dragged) list.Move(list.IndexOf(card), list.Count - 1);
                var firstDragged = list.Count - dragged.Count;
                for (var j = 0; j < dragged.Count && insertAt < firstDragged; j++) list.Move(firstDragged + j, insertAt + j);
            }

            _db.UpdateSortOrders(list.Select((c, i) => (c.Id, i)));
        }

        if (!IsManualSort)
        {
            _sortKeys.Clear();
            _sortKeys.Add(SortKey.Manual);
            NotifySortRanksChanged();
        }
    }

    // The right-click menu's actions for a whole selection. Each does what the single-card version
    // does to every card, but re-sorts and refreshes the dashboard once at the end rather than once
    // per card, so a long Shift+click range doesn't crawl. A card the change hides (because it no
    // longer matches the filters) drops out of the selection, the same as anywhere else.
    private void ChangeCards(string verb, IEnumerable<CardViewModel> cards, Func<CardViewModel, bool> needsChange, Action<CardViewModel> change)
    {
        var changing = cards.Where(needsChange).ToList();
        if (changing.Count == 0) return;

        using var undo = RecordUndo(DescribeAction(verb, changing), changing);

        foreach (var card in changing)
        {
            change(card);
            PersistCard(card);
        }

        var criteria = BuildFilterCriteria();
        foreach (var card in changing) SetCardVisible(card, Matches(card, criteria));
        ApplySort();
        RefreshDashboardStats();
    }

    // The same rules as SetCardDueDate: no date means no time, and a start date never stays after the due date.
    public void SetCardsDueDate(IEnumerable<CardViewModel> cards, DateTime? dueDate) =>
        ChangeCards("Change due date of", cards, c => c.DueDate != dueDate, c =>
        {
            c.DueDate = dueDate;
            if (dueDate is null) c.DueTime = null;
            if (dueDate is not null && c.StartDate > dueDate) c.StartDate = dueDate;
        });

    public void SetCardsPriority(IEnumerable<CardViewModel> cards, string priority) =>
        ChangeCards("Change priority of", cards, c => c.Priority != priority, c => c.Priority = priority);

    public void SetCardsColor(IEnumerable<CardViewModel> cards, string? color)
    {
        color = CardColors.Get(color)?.Key;
        ChangeCards("Change colour of", cards, c => c.Color != color, c =>
        {
            c.Color = color;
            _db.SetCardColor(c.Id, color); // not one of the fields PersistCard writes
        });
    }

    // Makes this one person the whole assignment of every task (or nobody, for null).
    public void SetCardsWho(IEnumerable<CardViewModel> cards, PersonViewModel? who) =>
        ChangeCards("Reassign", cards, c => c.People.Count != (who is null ? 0 : 1) || c.WhoId != who?.Id, c =>
        {
            c.People = who is null ? [] : [who];
            PersistPeople(c);
        });

    // Adds the person to each task that doesn't have them yet, leaving whoever is already there.
    public void AddPersonToCards(IEnumerable<CardViewModel> cards, PersonViewModel person) =>
        ChangeCards("Add a person to", cards, c => !c.IsAssignedTo(person.Id), c =>
        {
            c.People = [.. c.People, person];
            PersistPeople(c);
        });

    // Takes the person off each task that has them. Where they were the lead, the next person steps up.
    public void RemovePersonFromCards(IEnumerable<CardViewModel> cards, PersonViewModel person) =>
        ChangeCards("Take a person off", cards, c => c.IsAssignedTo(person.Id), c =>
        {
            c.People = c.People.Where(p => p.Id != person.Id).ToList();
            PersistPeople(c);
        });

    public void SetCardsProject(IEnumerable<CardViewModel> cards, ProjectViewModel project) =>
        ChangeCards("Change project of", cards, c => c.ProjectId != project.Id, c =>
        {
            c.ProjectId = project.Id;
            c.ProjectName = project.Name;
        });


    public void SetCardsGoal(IEnumerable<CardViewModel> cards, GoalViewModel? goal) =>
        ChangeCards(goal is null ? "Clear goal of" : "Change goal of", cards, c => c.GoalId != goal?.Id, c =>
        {
            c.GoalId = goal?.Id;
            c.GoalName = goal?.Name ?? "No Goal";
        });

    public void SetCardsWaitingOn(IEnumerable<CardViewModel> cards, string? waitingOn)
    {
        var cleaned = string.IsNullOrWhiteSpace(waitingOn) ? null : waitingOn.Trim();
        RememberWaitingOn(cleaned);
        ChangeCards(cleaned is null ? "Clear waiting-on of" : "Set waiting-on of", cards, c => c.WaitingOn != cleaned, c => c.WaitingOn = cleaned);
    }

    public void AddFlagToCards(IEnumerable<CardViewModel> cards, FlagViewModel flag)
    {
        var flagging = cards.Where(c => c.Flags.All(f => f.Id != flag.Id)).ToList();
        if (flagging.Count == 0) return;

        using var undo = RecordUndo(DescribeAction("Flag", flagging), flagging);
        foreach (var card in flagging) AddFlagToCard(card, flag);
    }

    // Copies go in board order, and the originals stay selected (the copies are not).
    public List<CardViewModel> DuplicateCards(IEnumerable<CardViewModel> cards)
    {
        var originals = cards.ToList();
        using var undo = RecordUndo(DescribeAction("Duplicate", originals), []);
        return originals.Select(DuplicateCard).OfType<CardViewModel>().ToList();
    }

    // spawnNextOccurrence only affects the recurring cards in the group that haven't already
    // created their next occurrence - see DeleteCard.
    public void DeleteCards(IEnumerable<CardViewModel> cards, bool spawnNextOccurrence = false)
    {
        var deleting = cards.ToList();
        using (RecordUndo(DescribeAction("Delete", deleting), deleting))
        {
            foreach (var card in deleting) DeleteCard(card, spawnNextOccurrence);
        }

        NotifySelectionChanged();
    }
}
