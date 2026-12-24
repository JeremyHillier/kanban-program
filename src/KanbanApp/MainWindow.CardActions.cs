using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using KanbanApp.Models;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp;

// What a card's own controls do - the quick edits on its project, priority, who and due date,
// its move, delete and done buttons - plus adding and editing tasks and the Waiting On prompts.
public partial class MainWindow
{
    private void ColumnHeader_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount != 2) return;
        if (sender is not FrameworkElement { DataContext: ColumnViewModel column } || DataContext is not MainViewModel viewModel) return;

        OpenAddTaskDialog(viewModel, RealColumn(column), lane: (column as LaneColumnViewModel)?.Lane);
        e.Handled = true;
    }

    // True when the task was saved.
    private bool OpenAddTaskDialog(MainViewModel viewModel, ColumnViewModel? initialColumn, KanbanApp.Models.TaskTemplate? template = null, LaneViewModel? lane = null,
        IReadOnlyList<(string FilePath, string DisplayName, bool WasSaved)>? droppedFiles = null, bool showWaitingOn = false)
    {
        var dialog = new AddTaskWindow(viewModel) { Owner = this };
        if (initialColumn is not null) dialog.PreselectColumn(initialColumn);
        // A task started in a project or goal lane begins in that project or goal.
        if (lane is { Id: { } laneId })
        {
            if (lane.Mode == SwimlaneMode.Project) dialog.PreselectPlan(viewModel.Projects.FirstOrDefault(p => p.Id == laneId), null);
            else if (lane.Mode == SwimlaneMode.Goal) dialog.PreselectPlan(null, viewModel.Goals.FirstOrDefault(g => g.Id == laneId));
        }
        if (template is not null) dialog.StartFromTemplate(template);
        if (droppedFiles is not null)
        {
            // Files dropped on the board (MainWindow.FileDrop) or emails from Outlook's Add to Kanban button: the task is
            // named after the first, so the cursor starts in Project. Ctrl+click on the button shows Waiting On as well.
            dialog.AttachDroppedFiles(droppedFiles);
            dialog.FocusProjectField(showWaitingOn);
        }

        if (dialog.ShowDialog() != true) return false;
        dialog.AddTo(viewModel);
        return true;
    }

    private void EditCard(CardViewModel card, MainViewModel viewModel, bool focusNotes = false)
    {
        var currentColumn = viewModel.Columns.FirstOrDefault(c => c.Cards.Contains(card));
        if (currentColumn is null) return;

        var dialog = new AddTaskWindow(viewModel, card, currentColumn) { Owner = this };
        if (focusNotes) dialog.FocusNotesField();
        if (dialog.ShowDialog() != true) return;

        dialog.SaveTo(viewModel, card);
        if (dialog.MarkDoneRequested && viewModel.DoneColumn is { } done) MoveCardDeferred(card, done, viewModel);
    }

    private void WaitingOnDisplay_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CardViewModel card } || DataContext is not MainViewModel viewModel) return;
        e.Handled = true;
        Dispatcher.BeginInvoke(new Action(() => PromptWaitingOn([card], viewModel)), DispatcherPriority.Background);
    }

    // Asks who or what the task (or group of tasks) is waiting on. The box starts with the current
    // answer when they all share one; saving it empty clears it. Asked while moving tasks into
    // Waiting, the move has already happened, so the way out is Skip rather than Cancel.
    private void PromptWaitingOn(IReadOnlyList<CardViewModel> cards, MainViewModel viewModel, bool whileMoving = false)
    {
        if (cards.Count == 0) return;

        var shared = cards.Select(c => c.WaitingOn).Distinct().Count() == 1 ? cards[0].WaitingOn : null;
        var question = cards.Count == 1 ? "Who or what is this task waiting on?" : $"Who or what are these {cards.Count} tasks waiting on?";
        var dialog = new PromptWindow("Waiting On", question, shared, "Save and Close", viewModel.WaitingOnSuggestions, viewModel.ForgetWaitingOnSuggestion,
            owner => { new ManageWaitingOnWindow(viewModel) { Owner = owner }.ShowDialog(); return viewModel.WaitingOnSuggestions; }) { Owner = this };
        if (whileMoving)
        {
            dialog.CancelText = "Skip";
            dialog.CancelToolTip = cards.Count == 1
                ? "Leave it in Waiting without saying what it is waiting on. You can add that later from the card."
                : "Leave them in Waiting without saying what they are waiting on. You can add that later from the cards.";
        }
        if (dialog.ShowDialog() != true) return;

        viewModel.SetCardsWaitingOn(cards, dialog.Value);
    }

    // Moving a task into the Waiting column is the natural moment to say what it's waiting on, so
    // ask - once, for however many were moved, and only for tasks that don't already say. Skip
    // just leaves it blank.
    private void MaybePromptWaitingOn(IEnumerable<CardViewModel> moved, ColumnViewModel targetColumn, MainViewModel viewModel)
    {
        if (targetColumn.Name != "Waiting") return;
        PromptWaitingOn(moved.Where(c => !c.IsWaiting).ToList(), viewModel, whileMoving: true);
    }

    private void DeleteQuickAction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CardViewModel card } || DataContext is not MainViewModel viewModel) return;
        DeleteCardWithConfirm(card, viewModel);
    }

    // Shared by the card's X button and its right-click Delete.
    private void DeleteCardWithConfirm(CardViewModel card, MainViewModel viewModel)
    {
        // A recurring task that hasn't completed yet (so hasn't already spawned its next occurrence)
        // gets a real three-way choice instead of the plain confirm - deleting it is how you'd "skip"
        // today's instance, and whether the series should keep going is a decision worth asking for
        // every time, not something the ConfirmDelete setting should be able to skip past.
        var offerRecurrenceChoice = card.HasNextOccurrence;
        var spawnNext = false;

        if (offerRecurrenceChoice)
        {
            var dialog = new DeleteRecurringTaskWindow(card.Title) { Owner = this };
            if (dialog.ShowDialog() != true || dialog.SpawnNext is null) return;
            spawnNext = dialog.SpawnNext.Value;
        }
        else if (viewModel.ConfirmDelete)
        {
            // Undo brings it back, so Enter still deletes: this is asked many times a day.
            if (!Dialogs.Confirm(this, DialogMessage.AskDanger("Delete Task",
                    $"Delete \"{card.Title}\"?\n\nUndo (Ctrl+Z) brings it back.", "Delete") with { EnterChoosesMain = true }))
                return;
        }

        // Deferred via BeginInvoke: same reason as QuickMove_Click — removing the card tears down
        // this button's own container mid-Click-dispatch.
        Dispatcher.BeginInvoke(new Action(() => viewModel.DeleteCard(card, spawnNext)), DispatcherPriority.Background);
    }

    // Skip, from a repeating task's right-click menu: no question, since Undo brings it back.
    private void SkipOccurrence(CardViewModel card, MainViewModel viewModel)
    {
        viewModel.SkipOccurrence(card);
        ShowStatusMessage("Skipped. The next one is on the board.");
    }

    // Deleting a whole selection always asks, whatever the ConfirmDelete setting says: it is one
    // question for many tasks. If any of them would still create a next occurrence, the
    // recurring-task choice is asked once for the group instead.
    private void DeleteCardsWithConfirm(List<CardViewModel> cards, MainViewModel viewModel)
    {
        var recurring = cards.Count(c => c.HasNextOccurrence);
        var spawnNext = false;

        if (recurring > 0)
        {
            var dialog = new DeleteRecurringTaskWindow(cards.Count, recurring) { Owner = this };
            if (dialog.ShowDialog() != true || dialog.SpawnNext is null) return;
            spawnNext = dialog.SpawnNext.Value;
        }
        else
        {
            if (!Dialogs.Confirm(this, DialogMessage.AskDanger("Delete Tasks",
                    $"Delete these {cards.Count} tasks?\n\nUndo (Ctrl+Z) brings them all back.", "Delete Them")))
                return;
        }

        Dispatcher.BeginInvoke(new Action(() => viewModel.DeleteCards(cards, spawnNext)), DispatcherPriority.Background);
    }

    // Shared by every card quick-edit popup below (Flags/Priority/Who/Project): builds a
    // ContextMenu with one MenuItem per option and opens it anchored to placementTarget.
    // Each selection is deferred via BeginInvoke - mutating the card collection (e.g. ApplySort)
    // synchronously from inside a MenuItem.Click handler tears down the popup's PlacementTarget
    // while it's still closing, which deadlocks WPF's layout engine; running it after the menu has
    // actually closed avoids that. Always deferring (even where the specific onSelect action
    // doesn't currently touch the collection, like AddFlagToCard) keeps this helper safe regardless
    // of what a future onSelect ends up doing.
    private void ShowQuickEditMenu<T>(FrameworkElement placementTarget, IEnumerable<(string Header, bool IsChecked, T Value)> items, Action<T> onSelect)
    {
        var menu = new System.Windows.Controls.ContextMenu();
        foreach (var (header, isChecked, value) in items)
        {
            var menuItem = new System.Windows.Controls.MenuItem { Header = header, IsChecked = isChecked };
            menuItem.Click += (_, _) => Dispatcher.BeginInvoke(new Action(() => onSelect(value)), DispatcherPriority.Background);
            menu.Items.Add(menuItem);
        }

        menu.PlacementTarget = placementTarget;
        menu.IsOpen = true;
    }

    private void AddFlagQuickAction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CardViewModel card } element || DataContext is not MainViewModel viewModel) return;

        var available = viewModel.Flags
            .Where(f => f.IsActive && card.Flags.All(cf => cf.Id != f.Id))
            .OrderBy(f => f.Name)
            .ToList();

        if (available.Count == 0)
        {
            Dialogs.Tell(this, "No Flags to Add",
                "There are no flags to add to this task.\n\nIt already has every flag, or none have been made yet. Flags are made with Manage Flags.");
            return;
        }

        var items = available.Select(flag => (Header: flag.Name, IsChecked: false, Value: flag));
        ShowQuickEditMenu(element, items, flag => viewModel.AddFlagToCard(card, flag));
    }

    private void EmailCardQuickAction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CardViewModel card } || !card.CanEmailCard) return;
        if (DataContext is not MainViewModel viewModel) return;

        OutlookEmailHelper.ComposeCardEmail(this, card, OutlookEmailHelper.JoinRecipients(card.PeopleEmails), viewModel);
    }

    private void ScheduleCardQuickAction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CardViewModel card } || DataContext is not MainViewModel viewModel) return;

        OutlookCalendarHelper.ScheduleCard(this, card, viewModel);
    }

    private void PriorityBadge_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CardViewModel card } element || DataContext is not MainViewModel viewModel) return;

        var items = viewModel.Priorities.Names
            .Select(priority => (Header: MenuText(priority), IsChecked: card.Priority == priority, Value: priority));
        ShowQuickEditMenu(element, items, priority => viewModel.SetCardPriority(card, priority));
        e.Handled = true;
    }

    private void WhoDisplay_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CardViewModel card } element || DataContext is not MainViewModel viewModel) return;

        var items = new List<(string Header, bool IsChecked, PersonViewModel? Value)> { ("Unassigned", card.WhoId is null, null) };
        items.AddRange(viewModel.People.Where(p => p.IsActive).Select(p =>
            (card.People.Count > 1 && card.WhoId == p.Id ? $"{p.Name}  (lead)" : p.Name, card.IsAssignedTo(p.Id), (PersonViewModel?)p)));
        ShowQuickEditMenu(element, items, who => { if (who is null) viewModel.SetCardWho(card, null); else viewModel.ToggleCardPerson(card, who); });
        e.Handled = true;
    }

    private void ProjectName_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CardViewModel card } element || DataContext is not MainViewModel viewModel) return;

        var items = viewModel.Projects.Where(p => p.IsActive)
            .Select(project => (Header: project.Name, IsChecked: card.ProjectId == project.Id, Value: project));
        ShowQuickEditMenu(element, items, project => viewModel.SetCardProject(card, project));
        e.Handled = true;
    }

    private void GoalDisplay_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CardViewModel card } element || DataContext is not MainViewModel viewModel) return;

        var items = new List<(string Header, bool IsChecked, GoalViewModel? Value)> { ("No Goal", card.GoalId is null, null) };
        items.AddRange(viewModel.Goals.Where(g => g.IsOffered).Select(goal => (goal.Name, card.GoalId == goal.Id, (GoalViewModel?)goal)));
        ShowQuickEditMenu(element, items, goal => viewModel.SetCardGoal(card, goal));
        e.Handled = true;
    }

    // The due-date calendar lives in MainWindow.DueDatePopup.cs, shared with the right-click menus.
    private void DueDateDisplay_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CardViewModel card } element || DataContext is not MainViewModel viewModel) return;
        ShowDueDateCalendar(element, [card], viewModel);
        e.Handled = true;
    }

    private void SubTaskCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.CheckBox { DataContext: SubTaskViewModel subTask, Tag: CardViewModel card } checkBox) return;
        if (DataContext is not MainViewModel viewModel) return;
        // The hidden checklist box of a pick-one task follows the choice; and a box only catching up with the task is no change.
        if (card.SubTasksPickOne || subTask.IsDone == (checkBox.IsChecked == true)) return;

        viewModel.SetSubTaskDone(card, subTask, checkBox.IsChecked == true);
    }

    // A pick-one task's round button: picks it, or clears the choice when it was the one picked.
    private void SubTaskRadio_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.RadioButton { DataContext: SubTaskViewModel subTask, Tag: CardViewModel card }) return;
        if (DataContext is not MainViewModel viewModel) return;

        viewModel.PickSubTask(card, subTask.IsDone ? null : subTask);
    }

    private void QuickMove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CardViewModel card } element ||
            element.Tag is not string targetColumnName ||
            DataContext is not MainViewModel viewModel)
        {
            return;
        }

        var targetColumn = viewModel.Columns.FirstOrDefault(c => c.Name == targetColumnName);
        if (targetColumn is null) return;

        MoveCardDeferred(card, targetColumn, viewModel);
    }

    // A task finished from another window (the Timeline's Mark as Done): the same move to Done and the same questions as
    // on the board - completion note, next occurrence, telling the sender - then the other window's own refresh.
    internal void MarkDoneFromElsewhere(CardViewModel card, MainViewModel viewModel, Action afterwards)
    {
        if (viewModel.DoneColumn is { } done) MoveCardDeferred(card, done, viewModel, afterwards);
        else afterwards();
    }

    // Shared by the card's quick-move buttons and its right-click Move To.
    // Deferred via BeginInvoke: moving the card to another column removes it from the clicked
    // button's own ItemsControl, tearing down the container mid-Click-dispatch — the same deadlock
    // documented on the Priority/Who/Project/Due Date quick-edits above.
    private void MoveCardDeferred(CardViewModel card, ColumnViewModel targetColumn, MainViewModel viewModel, Action? afterwards = null)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            viewModel.MoveCardCommand.Execute((card, targetColumn));
            if (!targetColumn.Cards.Contains(card)) { afterwards?.Invoke(); return; } // refused: it waits on an open task
            MaybePromptCompletionNote(card, targetColumn, viewModel);
            MaybePromptWaitingOn([card], targetColumn, viewModel);
            MaybePromptNotifySender([card], targetColumn, viewModel);
            afterwards?.Invoke();
        }), DispatcherPriority.Background);
    }

    // A task someone sent here, now Done: offer to tell them. The email carries the task with its new
    // status in the Excel file that updates their copy. One question per sender, however many of their
    // tasks were finished; Settings can switch it off.
    private void MaybePromptNotifySender(IReadOnlyList<CardViewModel> moved, ColumnViewModel targetColumn, MainViewModel viewModel)
    {
        if (targetColumn.Name != "Done" || !viewModel.NotifySenderOnDone) return;

        foreach (var (sender, cards) in viewModel.SendersToTell(moved))
        {
            var one = cards.Count == 1;
            var text = one
                ? $"\"{cards[0].Title}\" was sent to you by {sender.SenderLabel}.\n\nEmail them that it is done? Their copy is updated when they import the attached file."
                : $"{cards.Count} of the tasks {sender.SenderLabel} sent you are now done.\n\nEmail them? Their copies are updated when they import the attached file.";
            if (!Dialogs.Confirm(this, DialogMessage.Ask("Let the Sender Know", text, "Email Them", "Not Now"))) continue;

            var address = ImportService.NormalizeEmail(sender.SenderEmail)!;
            if (one) OutlookEmailHelper.ComposeCardEmail(this, cards[0], address, viewModel);
            else OutlookEmailHelper.ComposeTasksEmail(this, cards, viewModel, address);
        }
    }

    private void MaybePromptCompletionNote(CardViewModel card, ColumnViewModel targetColumn, MainViewModel viewModel, bool askForNote = true)
    {
        if (targetColumn.Name != "Done") return;

        if (card.ForceEditOnComplete)
        {
            EditCard(card, viewModel);
            return;
        }

        if (!askForNote || !viewModel.AddNoteOnComplete) return;

        if (!Dialogs.Confirm(this, DialogMessage.Ask("Task Complete",
                $"Add a completion note to \"{card.Title}\"?\n\nJot down any final details before it is marked Done.",
                "Add a Note", "No Note")))
            return;

        EditCard(card, viewModel, focusNotes: true);
    }
}
