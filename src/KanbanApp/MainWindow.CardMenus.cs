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

// The right-click menus: one for a single card, one for a multi-card selection.
public partial class MainWindow
{
    // Set while another window's menu is being built (the Timeline's, ShowCardMenu): every entry runs it after its
    // action, so that window can redraw for what the action changed. The board's own menus have none - the board binds.
    private Action? _menuFollowUp;

    // Every right-click menu action runs after the menu has closed - see ShowQuickEditMenu for why.
    private System.Windows.Controls.MenuItem AddMenuItem(System.Windows.Controls.ItemsControl parent, string header, Action action,
        bool isEnabled = true, bool isChecked = false, string? gesture = null)
    {
        var item = new System.Windows.Controls.MenuItem { Header = header, IsEnabled = isEnabled, IsChecked = isChecked, InputGestureText = gesture ?? string.Empty };
        var followUp = _menuFollowUp;
        item.Click += (_, _) => Dispatcher.BeginInvoke(new Action(() =>
        {
            action();
            // After the action, including one that defers itself (MoveCardDeferred) - ContextIdle comes after Background.
            if (followUp is not null) Dispatcher.BeginInvoke(followUp, DispatcherPriority.ContextIdle);
        }), DispatcherPriority.Background);
        parent.Items.Add(item);
        return item;
    }

    private static System.Windows.Controls.MenuItem AddSubmenu(System.Windows.Controls.ContextMenu menu, string header)
    {
        var item = new System.Windows.Controls.MenuItem { Header = header };
        menu.Items.Add(item);
        return item;
    }

    // A person or list name is data, not a caption: without this a name containing an underscore
    // would lose it to WPF's access-key handling.
    private static string MenuText(string name) => name.Replace("_", "__");

    // "Mark as Done", or the Done column's own name if it was renamed. The access key is O: D is
    // already Set Due Date and Delete.
    internal static string DoneLabel(ColumnViewModel done, bool all = false)
    {
        var prefix = all ? "Mark All as " : "Mark as ";
        var name = MenuText(done.DisplayName);
        var o = name.IndexOf('o', StringComparison.OrdinalIgnoreCase);
        return prefix + (o >= 0 ? name.Insert(o, "_") : name);
    }

    // The card's right-click menu. Built fresh on every open so it reflects the card as it is now
    // (its column, priority, assignee, remaining flags, whether it has a website or an email).
    // Every entry reuses the path its button or quick-edit already takes, so a right-click Delete
    // or Move behaves exactly like the X or quick-move button, prompts included.
    //
    // Right-clicking a card that is part of a multi-card selection opens the selection's menu
    // instead. Right-clicking a card outside the selection drops the selection first (as dragging
    // one does), so what's highlighted always matches what a menu action would touch.
    private void Card_PreviewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CardViewModel card } element || DataContext is not MainViewModel viewModel) return;
        e.Handled = true;

        var menu = new System.Windows.Controls.ContextMenu
        {
            PlacementTarget = element,
            Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint
        };

        if (card.IsSelected && viewModel.SelectedCardCount > 1)
        {
            BuildSelectionMenu(menu, viewModel.SelectedCards, viewModel);
        }
        else
        {
            if (!card.IsSelected && viewModel.SelectedCardCount > 0) viewModel.ClearCardSelection();
            BuildCardMenu(menu, card, viewModel);
        }

        menu.IsOpen = true;
    }

    // The same menu for a task shown in another window (the Timeline's boxes): built here so the entries, their
    // letters and what they do stay one thing. `editCard` is that window's own way of opening the task, so the
    // task screen sits over it; `afterwards` runs after every action so the window can redraw. Any prompt an
    // action opens (a completion note, Delete's confirmation) belongs to the board, under the modal Timeline.
    internal void ShowCardMenu(FrameworkElement target, CardViewModel card, MainViewModel viewModel, Action editCard, Action afterwards)
    {
        var menu = new System.Windows.Controls.ContextMenu
        {
            PlacementTarget = target,
            Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint
        };
        _menuFollowUp = afterwards;
        try { BuildCardMenu(menu, card, viewModel, editCard); }
        finally { _menuFollowUp = null; }
        menu.IsOpen = true;
    }

    private void BuildCardMenu(System.Windows.Controls.ContextMenu menu, CardViewModel card, MainViewModel viewModel, Action? editCard = null)
    {
        // Every entry has its own underlined letter, as in a Windows menu: D is Delete's, so Set Due Date
        // uses S, Schedule H, Open Link N, Email Task I, Email All K and Send Back B.
        var currentColumn = viewModel.Columns.FirstOrDefault(c => c.Cards.Contains(card));
        void Separator() => menu.Items.Add(new System.Windows.Controls.Separator());

        // First, because finishing a task is the commonest thing done from this menu. Same path as
        // the check-mark button, prompts included.
        if (viewModel.DoneColumn is { } done)
        {
            AddMenuItem(menu, DoneLabel(done), () => MoveCardDeferred(card, done, viewModel), isEnabled: currentColumn != done);
            // A repeating task can skip this time. No underlined letter: S, K, I and P are all taken in this menu.
            if (card.HasNextOccurrence) AddMenuItem(menu, "Skip", () => SkipOccurrence(card, viewModel));
            Separator();
        }

        AddMenuItem(menu, "_Edit Task...", editCard ?? (() => EditCard(card, viewModel)), gesture: "Double-click");
        if (card.NeedsReview)
        {
            // A Quick Add task not reviewed yet: review it with the others, or simply take it off the list. No access keys: every free letter is taken.
            AddMenuItem(menu, "Review Quick Entries...", () => ReviewQuickEntries(viewModel, card));
            AddMenuItem(menu, "Mark Reviewed", () => viewModel.MarkReviewed(card));
        }
        AddMenuItem(menu, "_Copy as Text", () => CopyToClipboard(CardTextFormatter.Format(card, currentColumn?.DisplayName ?? string.Empty, viewModel.ActiveCustomFields)));
        AddMenuItem(menu, "Copy _Title", () => CopyToClipboard(card.Title));
        // The link Outlook events and emails carry: pasted anywhere, it opens this task (on this PC, in this task file).
        AddMenuItem(menu, "Cop_y Link", () => { CopyToClipboard(viewModel.TaskLinkFor(card)); ShowStatusMessage("Link to the task copied"); });
        AddMenuItem(menu, "D_uplicate", () => viewModel.DuplicateCard(card));
        AddMenuItem(menu, "Select All Visible", viewModel.SelectAllVisible, gesture: "Ctrl+A");
        AddMenuItem(menu, "Sa_ve as Template...", () => TemplatePrompts.SaveAs(this, viewModel, MainViewModel.TemplateFromCard(card)));
        Separator();

        var moveTo = AddSubmenu(menu, "_Move To");
        foreach (var column in viewModel.Columns)
        {
            var isCurrent = column == currentColumn;
            AddMenuItem(moveTo, MenuText(column.DisplayName), () => MoveCardDeferred(card, column, viewModel), isEnabled: !isCurrent, isChecked: isCurrent);
        }

        AddDueDateSubmenu(menu, "_Set Due Date", [card], viewModel);
        var priority = AddSubmenu(menu, "_Priority");
        foreach (var level in viewModel.Priorities.Names)
        {
            AddMenuItem(priority, MenuText(level), () => viewModel.SetCardPriority(card, level), isChecked: card.Priority == level);
        }
        priority.Items.Add(new System.Windows.Controls.Separator());
        AddMenuItem(priority, "Manage Priorities...", () => ManagePriorities(viewModel));

        var assign = AddSubmenu(menu, "_Assign To");
        AddMenuItem(assign, "Unassigned", () => viewModel.SetCardWho(card, null), isChecked: card.WhoId is null);
        foreach (var person in viewModel.People.Where(p => p.IsActive))
        {
            // Ticks the person on or off, leaving the others: a task can have several people.
            var label = card.People.Count > 1 && card.WhoId == person.Id ? $"{person.Name}  (lead)" : person.Name;
            AddMenuItem(assign, MenuText(label), () => viewModel.ToggleCardPerson(card, person), isChecked: card.IsAssignedTo(person.Id));
        }

        var project = AddSubmenu(menu, "P_roject");
        foreach (var option in viewModel.Projects.Where(p => p.IsActive))
        {
            AddMenuItem(project, MenuText(option.Name), () => viewModel.SetCardProject(card, option), isChecked: card.ProjectId == option.Id);
        }

        var goal = AddSubmenu(menu, "_Goal");
        AddMenuItem(goal, "No Goal", () => viewModel.SetCardGoal(card, null), isChecked: card.GoalId is null);
        foreach (var option in viewModel.Goals.Where(g => g.IsOffered))
        {
            AddMenuItem(goal, MenuText(option.Name), () => viewModel.SetCardGoal(card, option), isChecked: card.GoalId == option.Id);
        }

        var waiting = AddSubmenu(menu, "_Waiting On");
        AddMenuItem(waiting, card.IsWaiting ? "Change..." : "Set...", () => PromptWaitingOn([card], viewModel));
        AddMenuItem(waiting, "Clear", () => viewModel.SetCardWaitingOn(card, null), isEnabled: card.IsWaiting);
        waiting.Items.Add(new System.Windows.Controls.Separator());
        AddMenuItem(waiting, "Manage List...", () => ManageWaitingOn(viewModel));

        AddColourSubmenu(menu, "Co_lour", card.Color, colour => viewModel.SetCardColor(card, colour));

        // Only a task with links: each opens that task, after offering to clear a filter that is hiding it.
        var related = viewModel.RelatedTasksOf(card.Id);
        if (related.Count > 0)
        {
            var relatedMenu = AddSubmenu(menu, "Related Tasks");
            foreach (var other in related)
            {
                var item = AddMenuItem(relatedMenu, $"{CardLinkRules.Label(other.Type)}: {MenuText(other.Title)}  ({other.Status})", () => OpenRelatedTask(other.OtherId, viewModel), isEnabled: other.OnBoard);
                if (other.Type == RelationType.Blocks && other.OnBoard && other.Status != "Done") // still waiting on this task
                {
                    item.Foreground = (System.Windows.Media.Brush)FindResource("BlockingTextBrush");
                }
            }
        }

        var availableFlags = viewModel.Flags
            .Where(f => f.IsActive && card.Flags.All(cf => cf.Id != f.Id))
            .OrderBy(f => f.Name)
            .ToList();
        var addFlag = AddSubmenu(menu, "Add _Flag");
        addFlag.IsEnabled = availableFlags.Count > 0;
        foreach (var flag in availableFlags)
        {
            AddMenuItem(addFlag, MenuText(flag.Name), () => viewModel.AddFlagToCard(card, flag));
        }

        Separator();
        AddMenuItem(menu, "Ope_n Link", () => UrlLauncher.Open(card.WebsiteUrl, this), isEnabled: !string.IsNullOrWhiteSpace(card.WebsiteUrl));
        AddMenuItem(menu, "Ema_il Task...", () => OutlookEmailHelper.ComposeCardEmail(this, card, OutlookEmailHelper.JoinRecipients(card.PeopleEmails), viewModel), isEnabled: card.CanEmailCard);
        // Every open task of this card's project in one email, with one Excel file to import them all.
        var projectTasks = viewModel.OpenTasksInProject(card.ProjectId);
        var projectLabel = string.IsNullOrWhiteSpace(card.ProjectName) ? "Email All Tas_ks With No Project" : $"Email All {MenuText(card.ProjectName)} Tas_ks";
        AddMenuItem(menu, $"{projectLabel} ({projectTasks.Count})...", () => OutlookEmailHelper.ComposeTasksEmail(this, projectTasks, viewModel), isEnabled: projectTasks.Count > 0);
        AddMenuItem(menu, "Sc_hedule in Outlook...", () => OutlookCalendarHelper.ScheduleCard(this, card, viewModel));
        // No underlined letter: E, X and the rest of the word are taken in this menu.
        AddMenuItem(menu, "Export Task...", () => ExportTasks([card], viewModel, card.Title));
        // A task someone sent here can go back to them with its status; their copy updates when they import it.
        if (viewModel.SenderOf(card) is { } sentBy)
        {
            AddMenuItem(menu, $"Send _Back to {MenuText(sentBy.SenderLabel)}...", () => OutlookEmailHelper.SendBack(this, card, viewModel),
                isEnabled: ImportService.NormalizeEmail(sentBy.SenderEmail) is not null);
        }
        Separator();
        AddMenuItem(menu, "_Delete...", () => DeleteCardWithConfirm(card, viewModel));
    }

    // The same menu for a whole selection. One-card-only entries (Edit, Open Link, Email) are
    // left out. A tick means every selected card already has that value; choosing an entry changes
    // only the cards that differ. The cards are captured when the menu opens, so the action applies
    // to what was highlighted at that moment.
    private void BuildSelectionMenu(System.Windows.Controls.ContextMenu menu, List<CardViewModel> cards, MainViewModel viewModel)
    {
        void Separator() => menu.Items.Add(new System.Windows.Controls.Separator());
        ColumnViewModel? ColumnOf(CardViewModel card) => viewModel.Columns.FirstOrDefault(c => c.Cards.Contains(card));

        menu.Items.Add(new System.Windows.Controls.MenuItem { Header = $"{cards.Count} tasks selected", IsEnabled = false, FontWeight = FontWeights.Bold });
        AddMenuItem(menu, "Mass Update...", () => MassUpdate(cards, viewModel));
        AddMenuItem(menu, "Select All Visible", viewModel.SelectAllVisible, gesture: "Ctrl+A");
        Separator();

        // As with dragging a group: no "add a note?" per card, but a task set to force an edit on
        // completion still opens.
        void MoveAll(ColumnViewModel column)
        {
            var movedCards = viewModel.MoveCards(cards, column);
            foreach (var moved in movedCards) MaybePromptCompletionNote(moved, column, viewModel, askForNote: false);
            MaybePromptWaitingOn(movedCards, column, viewModel);
            MaybePromptNotifySender(movedCards, column, viewModel);
        }

        if (viewModel.DoneColumn is { } done)
        {
            AddMenuItem(menu, DoneLabel(done, all: true), () => MoveAll(done), isEnabled: !cards.All(done.Cards.Contains));
            Separator();
        }

        const string divider = "\r\n----------------------------------------\r\n\r\n";
        AddMenuItem(menu, "_Copy All as Text", () => CopyToClipboard(string.Join(divider,
            cards.Select(c => CardTextFormatter.Format(c, ColumnOf(c)?.DisplayName ?? string.Empty, viewModel.ActiveCustomFields)))));
        AddMenuItem(menu, "Copy _Titles", () => CopyToClipboard(string.Join("\r\n", cards.Select(c => c.Title))));
        AddMenuItem(menu, "D_uplicate All", () => viewModel.DuplicateCards(cards));
        Separator();

        var moveTo = AddSubmenu(menu, "_Move All To");
        foreach (var column in viewModel.Columns)
        {
            var allHere = cards.All(column.Cards.Contains);
            AddMenuItem(moveTo, MenuText(column.DisplayName), () => MoveAll(column), isEnabled: !allHere, isChecked: allHere);
        }

        AddDueDateSubmenu(menu, "_Set Due Date for All", cards.ToList(), viewModel);
        var priority = AddSubmenu(menu, "_Priority");
        foreach (var level in viewModel.Priorities.Names)
        {
            AddMenuItem(priority, MenuText(level), () => viewModel.SetCardsPriority(cards, level), isChecked: cards.All(c => c.Priority == level));
        }
        priority.Items.Add(new System.Windows.Controls.Separator());
        AddMenuItem(priority, "Manage Priorities...", () => ManagePriorities(viewModel));

        var assign = AddSubmenu(menu, "_Assign To");
        AddMenuItem(assign, "Unassigned", () => viewModel.SetCardsWho(cards, null), isChecked: cards.All(c => c.WhoId is null));
        foreach (var person in viewModel.People.Where(p => p.IsActive))
        {
            // Ticked only when every task has them; clicking adds them to the ones that do not,
            // or takes them off all of them when they are already on every one.
            var onAll = cards.All(c => c.IsAssignedTo(person.Id));
            AddMenuItem(assign, MenuText(person.Name), () => { if (onAll) viewModel.RemovePersonFromCards(cards, person); else viewModel.AddPersonToCards(cards, person); }, isChecked: onAll);
        }

        var project = AddSubmenu(menu, "P_roject");
        foreach (var option in viewModel.Projects.Where(p => p.IsActive))
        {
            AddMenuItem(project, MenuText(option.Name), () => viewModel.SetCardsProject(cards, option), isChecked: cards.All(c => c.ProjectId == option.Id));
        }

        var goal = AddSubmenu(menu, "_Goal");
        AddMenuItem(goal, "No Goal", () => viewModel.SetCardsGoal(cards, null), isChecked: cards.All(c => c.GoalId is null));
        foreach (var option in viewModel.Goals.Where(g => g.IsOffered))
        {
            AddMenuItem(goal, MenuText(option.Name), () => viewModel.SetCardsGoal(cards, option), isChecked: cards.All(c => c.GoalId == option.Id));
        }

        var waiting = AddSubmenu(menu, "_Waiting On");
        AddMenuItem(waiting, "Set...", () => PromptWaitingOn(cards, viewModel));
        AddMenuItem(waiting, "Clear", () => viewModel.SetCardsWaitingOn(cards, null), isEnabled: cards.Any(c => c.IsWaiting));
        waiting.Items.Add(new System.Windows.Controls.Separator());
        AddMenuItem(waiting, "Manage List...", () => ManageWaitingOn(viewModel));

        // A flag is offered while at least one selected card lacks it.
        AddColourSubmenu(menu, "Co_lour All", cards.Select(c => c.Color).Distinct().Count() == 1 ? cards[0].Color : null, colour => viewModel.SetCardsColor(cards, colour));

        var availableFlags = viewModel.Flags
            .Where(f => f.IsActive && cards.Any(c => c.Flags.All(cf => cf.Id != f.Id)))
            .OrderBy(f => f.Name)
            .ToList();
        var addFlag = AddSubmenu(menu, "Add _Flag");
        addFlag.IsEnabled = availableFlags.Count > 0;
        foreach (var flag in availableFlags)
        {
            AddMenuItem(addFlag, MenuText(flag.Name), () => viewModel.AddFlagToCards(cards, flag));
        }

        AddCopyToFileMenu(menu, cards, viewModel);
        AddMenuItem(menu, $"Export These {cards.Count} Tasks...", () => ExportTasks(cards, viewModel, $"{cards.Count} tasks"));
        Separator();
        AddMenuItem(menu, $"Ema_il These {cards.Count} Tasks...", () => OutlookEmailHelper.ComposeTasksEmail(this, cards, viewModel));
        Separator();
        AddMenuItem(menu, "Clear Selectio_n", viewModel.ClearCardSelection, gesture: "Esc");
        Separator();
        AddMenuItem(menu, $"_Delete {cards.Count} Tasks...", () => DeleteCardsWithConfirm(cards, viewModel));
    }

    // Colour (or Colour All): None, then each CardColors entry with a swatch of it in this theme. The current
    // colour is ticked; for a selection, only when every card has the same one.
    private void AddColourSubmenu(System.Windows.Controls.ContextMenu menu, string header, string? current, Action<string?> apply)
    {
        var colour = AddSubmenu(menu, header);
        AddMenuItem(colour, "None", () => apply(null), isChecked: current is null).Icon = ColourSwatch(null); // an empty box: no colour
        foreach (var entry in CardColors.All)
        {
            var item = AddMenuItem(colour, entry.Key, () => apply(entry.Key), isChecked: string.Equals(current, entry.Key, StringComparison.OrdinalIgnoreCase));
            item.Icon = ColourSwatch(Application.Current.Resources[CardColors.ResourceKey(entry.Key)] as System.Windows.Media.Brush);
        }
    }

    // The small square of colour beside a colour's name in a menu (the menu item template shows an item's Icon there).
    internal static System.Windows.Shapes.Rectangle ColourSwatch(System.Windows.Media.Brush? fill) => new()
    {
        Width = 14, Height = 14, RadiusX = 3, RadiusY = 3, StrokeThickness = 1,
        Fill = fill ?? System.Windows.Media.Brushes.Transparent,
        Stroke = Application.Current.Resources["CardOutlineBrush"] as System.Windows.Media.Brush
    };

    private void CopyToClipboard(string text)
    {
        // Another program (a clipboard manager, a remote-desktop session) can briefly hold the
        // clipboard open, which makes SetText throw. Say so rather than letting it reach the crash
        // handler, so the user knows to just try again.
        try
        {
            Clipboard.SetText(text);
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            Dialogs.Tell(this, "Could Not Copy", "The task was not copied.\n\nAnother program is using the clipboard. Try again in a moment.", DialogTone.Warning);
        }
    }
}
