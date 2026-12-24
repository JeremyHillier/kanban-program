using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using KanbanApp.Models;
using KanbanApp.Services;
using KanbanApp.ViewModels;

namespace KanbanApp.Views;

public partial class AddTaskWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly List<string> _sessionPastedFilePaths = [];
    private CardViewModel? _cardToEdit;
    private Point _subTaskDragStartPoint;
    private Grid? _subTaskDragCandidate;

    // What the form looked like once it finished being populated. Captured on Loaded rather than at
    // the end of the constructor because callers still set things up afterwards (PreselectColumn),
    // and those programmatic changes must not count as the user having typed something.
    private string? _openingSignature;

    public string TaskDetails { get; private set; } = string.Empty;
    public ColumnViewModel? SelectedColumn { get; private set; }
    public ProjectViewModel? SelectedProject { get; private set; }
    public GoalViewModel? SelectedGoal { get; private set; }
    public List<FlagViewModel> SelectedFlags { get; private set; } = [];
    public List<SubTaskViewModel> SelectedSubTasks { get; private set; } = [];
    public bool SubTasksPickOne { get; private set; } // the sub-tasks are choices, one of them picked
    public List<AttachmentViewModel> SelectedAttachments { get; private set; } = [];
    public string SelectedPriority { get; private set; } = "Normal";
    public DateTime? SelectedDueDate { get; private set; }
    public string? SelectedDueTime { get; private set; }
    public DateTime? SelectedStartDate { get; private set; }
    // Everyone the task is assigned to, lead first. SelectedWho is the lead.
    public List<PersonViewModel> SelectedPeople { get; private set; } = [];
    public PersonViewModel? SelectedWho => SelectedPeople.FirstOrDefault();
    public string? Notes { get; private set; }
    public string NextActions { get; private set; } = string.Empty;
    private List<RichBlock>? _notesBlocks; // the Notes with their formatting, saved beside the plain text
    public string? WebsiteUrl { get; private set; }

    private readonly Action _fixEndsOfAutoCorrectBoxes;
    public string? WaitingOn { get; private set; }
    public bool IsRecurring { get; private set; }
    public string? RecurrencePattern { get; private set; }
    public int? RecurrencesLeft { get; private set; } // times in all, counting this one; null has no end
    public bool ForceEditOnComplete { get; private set; }

    // Saves what was entered, after Save: as a new task, or onto the task the window was opened
    // for. The board and the Timeline both open this window, so a task field added later is passed
    // on here, once, rather than at each place that opens it.
    public void AddTo(MainViewModel viewModel)
    {
        if (SelectedColumn is null) return;
        var added = viewModel.AddCard(TaskDetails, SelectedColumn, SelectedProject,
            SelectedPriority, SelectedDueDate, SelectedWho, IsRecurring, RecurrencePattern,
            SelectedGoal, SelectedFlags, SelectedSubTasks, Notes, attachments: SelectedAttachments,
            forceEditOnComplete: ForceEditOnComplete, websiteUrl: WebsiteUrl, dueTime: SelectedDueTime,
            startDate: SelectedStartDate, waitingOn: WaitingOn, people: SelectedPeople, recurrencesLeft: RecurrencesLeft, color: SelectedColor,
            customValues: SelectedCustomValues, subTasksPickOne: SubTasksPickOne, nextActions: NextActions);
        viewModel.SaveRichNotes(added, _notesBlocks);
        viewModel.SetCardLinks(added, LinksFor(added.Id));
    }

    // True when the task was closed with Mark as Done: the board saves it, then moves it to Done the same
    // way its Done button does (completion note, next occurrence, telling the sender).
    public bool MarkDoneRequested { get; private set; }

    private void MarkDone_Click(object sender, RoutedEventArgs e)
    {
        MarkDoneRequested = true;
        Add_Click(sender, e);
        if (DialogResult != true) MarkDoneRequested = false; // the form was not complete, so nothing was saved
    }

    public void SaveTo(MainViewModel viewModel, CardViewModel card)
    {
        if (SelectedColumn is null) return;
        viewModel.EditCard(card, TaskDetails, SelectedColumn, SelectedProject,
            SelectedPriority, SelectedDueDate, SelectedPeople, IsRecurring, RecurrencePattern,
            SelectedGoal, SelectedFlags, SelectedSubTasks, Notes, attachments: SelectedAttachments,
            forceEditOnComplete: ForceEditOnComplete, websiteUrl: WebsiteUrl, dueTime: SelectedDueTime,
            startDate: SelectedStartDate, waitingOn: WaitingOn, recurrencesLeft: RecurrencesLeft, customValues: SelectedCustomValues,
            subTasksPickOne: SubTasksPickOne, nextActions: NextActions);
        viewModel.SetCardColor(card, SelectedColor); // its own write and Undo step; nothing happens when it is unchanged
        viewModel.SetCardLinks(card, LinksFor(card.Id));
        viewModel.SaveRichNotes(card, _notesBlocks);
    }

    internal const string PlacementKey = "TaskWindow";

    public AddTaskWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        AccessKeys.Bind(this);
        // The task's words, quietly in the title band after NEW TASK or EDIT TASK, following the Task box as it changes.
        SetBinding(Theming.DialogBand.WordsProperty, new System.Windows.Data.Binding(nameof(TextBox.Text)) { Source = DetailsTextBox });
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.S || Keyboard.Modifiers != ModifierKeys.Control) return;
            Add_Click(this, new RoutedEventArgs()); // Ctrl+S saves, as everywhere in Windows; Enter can't from the Notes box
            e.Handled = true;
        };
        MaxHeight = SystemParameters.WorkArea.Height * 0.9;
        // Constrains the scrollable form area directly, rather than relying on the Grid row it
        // sits in to propagate the window's MaxHeight down during a SizeToContent="Height" measure
        // pass (it doesn't, reliably) - this is what actually makes the ScrollViewer's own scrollbar
        // activate once content (e.g. a long sub-task list) overflows, instead of the window just
        // growing past the screen's bottom edge and taking the Cancel/Add Task buttons with it.
        LimitForm(SystemParameters.WorkArea);
        Theming.WindowFit.WhenCapped(this, LimitForm); // the screen it opens on, or is moved to, once that is known
        void LimitForm(Rect area) => FormScrollViewer.MaxHeight = SecondaryScrollViewer.MaxHeight = area.Height * 0.75;

        // Base spell-check language is en-CA (set in XAML); this custom dictionary adds American
        // spelling variants (color, favorite, traveled, ...) on top so both are accepted instead of
        // one dialect flagging the other as misspelled.
        var americanVariantsDictionary = new Uri("pack://application:,,,/Assets/AmericanSpellingVariants.lex", UriKind.Absolute);
        // The user's own words come with the American spellings: Add to Dictionary on a flagged word's menu.
        viewModel.Dictionary.Attach(DetailsTextBox, americanVariantsDictionary);
        DataObject.AddPastingHandler(DetailsTextBox, PasteTaskOnOneLine);
        viewModel.Dictionary.Attach(NextActionsTextBox, americanVariantsDictionary);
        viewModel.Dictionary.AttachRich(NotesEditor.TextBox, americanVariantsDictionary);
        // Spell check starts just after the window is drawn (StartSpellCheck), not while it is built: Windows takes
        // about 0.2 s to set up each checked box, which made the window slow to appear. The lists above are attached
        // while it is off, which costs nothing, and an edited task's notes are filled in before it starts, so the
        // Notes box is set up once rather than twice.
        ContentRendered += (_, _) => Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, StartSpellCheck);

        var fixTaskEnd = AutoCorrectBox.Attach(DetailsTextBox, () => viewModel.AutoCorrectEnabled, () => viewModel.AutoCorrectOwn);
        var fixNextActionsEnd = AutoCorrectBox.Attach(NextActionsTextBox, () => viewModel.AutoCorrectEnabled, () => viewModel.AutoCorrectOwn);
        var fixNotesEnd = AutoCorrectBox.AttachRich(NotesEditor.TextBox, () => viewModel.AutoCorrectEnabled, () => viewModel.AutoCorrectOwn);
        _fixEndsOfAutoCorrectBoxes = () => { fixTaskEnd(); fixNextActionsEnd(); fixNotesEnd(); };

        _viewModel = viewModel;
        // Opens where a task window was last left on this PC, for every task, and remembers that again on close.
        WindowPlacementMemory.AttachPosition(this, viewModel, PlacementKey);
        RestoreBoxHeights();
        CalendarWheelSupport.Attach(DueDatePicker);
        CalendarWheelSupport.Attach(StartDatePicker);
        CategoryComboBox.ItemsSource = viewModel.Columns;
        RebuildPriorityItems();
        RebuildProjectItems();
        RebuildGoalItems();
        RebuildWhoItems();
        RebuildFlagCheckboxes();
        BuildColourSwatches();
        InitializeCustomFields();
        InitializeTemplates();
        InitializeWhoTypeAhead();
        _waitingOnSuggestions = TextBoxSuggestions.Attach(WaitingOnTextBox, viewModel.WaitingOnSuggestions, viewModel.ForgetWaitingOnSuggestion);
        UpdateSubTaskProgressLabel();
        ApplyViewMode(viewModel.SimplifiedTaskWindow);

        ProjectComboBox.Focus();

        Loaded += (_, _) => _openingSignature = BuildSignature();
    }

    // The Task, Next Actions and Notes boxes; each sub-task's starts when it is first clicked into (AddSubTaskRow).
    internal void StartSpellCheck()
    {
        SpellCheck.SetIsEnabled(DetailsTextBox, true);
        SpellCheck.SetIsEnabled(NextActionsTextBox, true);
        SpellCheck.SetIsEnabled(NotesEditor.TextBox, true);
    }

    // Everything the form would save, rendered as one comparable string. Built from the same
    // controls Add_Click reads, so a field can't be added to the save path and silently left out of
    // the unsaved-changes check.
    private string BuildSignature()
    {
        var flags = string.Join("|", FlagsPanel.Children.OfType<CheckBox>()
            .Where(cb => cb.IsChecked == true)
            .Select(cb => ((FlagViewModel)cb.Tag).Id));

        var subTasks = string.Join("|", SubTasksPanel.Children.OfType<Grid>()
            .Select(row => $"{((TextBox)row.Children[2]).Text}{((System.Windows.Controls.Primitives.ToggleButton)row.Children[1]).IsChecked == true}"))
            + (SubTasksPickOneCheckBox.IsChecked == true ? "|pick one" : string.Empty);

        var attachments = string.Join("|", AttachmentsPanel.Children.OfType<Grid>()
            .Select(row => ((AttachmentViewModel)row.Tag).FilePath));

        return string.Join("",
            DetailsTextBox.Text,
            (ProjectComboBox.SelectedItem as ProjectViewModel)?.Id.ToString() ?? "-",
            (CategoryComboBox.SelectedItem as ColumnViewModel)?.Id.ToString() ?? "-",
            (PriorityComboBox.SelectedItem as ComboBoxItem)?.Content as string ?? "-",
            DueDatePicker.SelectedDate?.ToString("yyyy-MM-dd") ?? "-",
            StartDatePicker.SelectedDate?.ToString("yyyy-MM-dd") ?? "-",
            CurrentDueTime() ?? DueTimeTextBox.Text.Trim(),
            string.Join(",", _selectedPeople.Select(p => p.Id)),
            (GoalComboBox.SelectedItem as GoalViewModel)?.Id.ToString() ?? "-",
            RecurringCheckBox.IsChecked == true,
            ((RecurrenceComboBox.SelectedItem as ComboBoxItem)?.Content as string ?? "-")
                + $"|{RecurrenceRangeKindComboBox.SelectedIndex}|{RecurrenceRangeFromTextBox.Text.Trim()}|{RecurrenceRangeToTextBox.Text.Trim()}|{RecurrenceEveryTextBox.Text.Trim()}",
            RecurrenceCountTextBox.Text.Trim(),
            ForceEditOnCompleteCheckBox.IsChecked == true,
            SelectedColor ?? "-",
            RelatedSignature(),
            RichNotes.Serialize(NotesEditor.Blocks), // the words and their formatting
            NextActionsTextBox.Text,
            WebsiteUrlTextBox.Text,
            WaitingOnTextBox.Text,
            CustomSignature(),
            flags, subTasks, attachments);
    }

    private bool HasUnsavedChanges() => _openingSignature is not null && BuildSignature() != _openingSignature;

    // Covers every way of abandoning the dialog - Escape (the Cancel button is IsCancel), the Cancel
    // button itself, and the title bar's X. DialogResult is true only when Add/Save actually ran, so
    // a successful save never prompts.
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        base.OnClosing(e);
        if (e.Cancel || DialogResult == true || !HasUnsavedChanges()) return;

        if (!UnsavedChangesGuard.ConfirmDiscard(this))
        {
            e.Cancel = true;
        }
    }

    private void Help_Click(object sender, RoutedEventArgs e)
    {
        HelpWindow.Open(_viewModel, "HelpSection_AddEditTask");
    }

    public void PreselectColumn(ColumnViewModel column)
    {
        CategoryComboBox.SelectedItem = column;
    }

    // A task started from an email or a dropped file already has its name, so the cursor starts in Project, the next
    // thing to choose. showWaitingOn: the task was started in Waiting from Outlook (Ctrl+click), so Waiting On is
    // shown too, ready to say who or what it waits for.
    public void FocusProjectField(bool showWaitingOn = false)
    {
        Loaded += (_, _) =>
        {
            ShowMainTab(); // Project and Waiting On are on the main page
            if (showWaitingOn)
            {
                if (_simplified) ApplyViewMode(false); // Waiting On is in the full view only
                RefreshWaitingOnRow();
            }
            ProjectComboBox.Focus();
        };
    }

    public void FocusNotesField()
    {
        Loaded += (_, _) =>
        {
            NotesEditor.FocusAtEnd();
        };
    }

    public AddTaskWindow(MainViewModel viewModel, CardViewModel cardToEdit, ColumnViewModel currentColumn) : this(viewModel)
    {
        Title = "Edit Task";
        SubmitButton.Content = "Save and Close"; // Ctrl+S, see the constructor
        SubmitButton.ToolTip = "Save and close (Enter or Ctrl+S)";

        _cardToEdit = cardToEdit;
        RestoreBoxHeights(); // this task's own heights, now it is known which task
        RefreshTemplatePanel();

        TaskStampPanel.Visibility = Visibility.Visible;
        UpdatedStampText.Text = cardToEdit.UpdatedFullDisplay;
        if (cardToEdit.CompletedFullDisplay is { } completed)
        {
            CompletedStampText.Text = completed;
            CompletedStampText.Visibility = Visibility.Visible;
        }
        RefreshEmailedStamp();
        RefreshScheduledStamp();
        RefreshHistoryStamp();
        ScheduleButton.Visibility = Visibility.Visible;
        RefreshSendBackButton();
        MarkDoneButton.Visibility = currentColumn.Name == "Done" ? Visibility.Collapsed : Visibility.Visible;

        DetailsTextBox.Text = TaskTitle.OneLine(cardToEdit.Title); // an older title may have line breaks
        CategoryComboBox.SelectedItem = currentColumn;
        RebuildProjectItems(_viewModel.Projects.FirstOrDefault(p => p.Id == cardToEdit.ProjectId));
        RebuildGoalItems(_viewModel.Goals.FirstOrDefault(g => g.Id == cardToEdit.GoalId));

        _priorityWhenOpened = cardToEdit.Priority;
        RebuildPriorityItems(cardToEdit.Priority);

        DueDatePicker.SelectedDate = cardToEdit.DueDate;
        StartDatePicker.SelectedDate = cardToEdit.StartDate;
        DueTimeTextBox.Text = DueTimeParser.Format(cardToEdit.DueTime);
        SetSelectedPeople(cardToEdit.People);
        NextActionsTextBox.Text = cardToEdit.NextActions ?? string.Empty;
        // Its formatting if it has some and still matches the plain Notes; else the plain Notes as paragraphs.
        NotesEditor.Blocks = viewModel.RichNotesOf(cardToEdit) ?? RichNotes.FromPlainText(cardToEdit.Notes);
        WebsiteUrlTextBox.Text = cardToEdit.WebsiteUrl ?? string.Empty;
        WaitingOnTextBox.Text = cardToEdit.WaitingOn ?? string.Empty;
        RefreshWaitingOnRow();
        ForceEditOnCompleteCheckBox.IsChecked = cardToEdit.ForceEditOnComplete;
        ShowColour(cardToEdit.Color);
        LoadRelated(cardToEdit);
        LoadCustomValues(cardToEdit.CustomValues);

        RecurringCheckBox.IsChecked = cardToEdit.IsRecurring;
        RecurrenceComboBox.Visibility = cardToEdit.IsRecurring ? Visibility.Visible : Visibility.Collapsed;
        RecurrenceCountTextBox.Text = cardToEdit.IsRecurring ? cardToEdit.RecurrencesLeft?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty : string.Empty;
        ShowRecurrencePattern(cardToEdit.RecurrencePattern);

        RebuildFlagCheckboxes(forceCheckedIds: cardToEdit.Flags.Select(f => f.Id));

        SubTasksPickOneCheckBox.IsChecked = cardToEdit.SubTasksPickOne; // first, so each row is made with the right kind of tick
        foreach (var subTask in cardToEdit.SubTasks)
        {
            AddSubTaskRow(subTask.Title, subTask.IsDone);
        }
        UpdateSubTaskProgressLabel();

        foreach (var attachment in cardToEdit.Attachments)
        {
            AddAttachmentRow(attachment);
        }
    }

    private void ClearWaitingOn_Click(object sender, RoutedEventArgs e) => WaitingOnTextBox.Text = string.Empty;

    private TextBoxSuggestions? _waitingOnSuggestions;

    // Opens the Waiting On list. Apart from the case noted below, what is in the box is left alone.
    private void ManageWaitingOn_Click(object sender, RoutedEventArgs e)
    {
        var before = _cardToEdit?.WaitingOn;
        new ManageWaitingOnWindow(_viewModel) { Owner = this }.ShowDialog();

        // Renaming or deleting there can reword this very task on the board. If the box still holds
        // the old wording, follow it - otherwise saving would put the old wording straight back.
        if (_cardToEdit is not null && _cardToEdit.WaitingOn != before && WaitingOnTextBox.Text.Trim() == (before ?? string.Empty))
        {
            WaitingOnTextBox.Text = _cardToEdit.WaitingOn ?? string.Empty;
        }

        if (_waitingOnSuggestions is null) _waitingOnSuggestions = TextBoxSuggestions.Attach(WaitingOnTextBox, _viewModel.WaitingOnSuggestions, _viewModel.ForgetWaitingOnSuggestion);
        else _waitingOnSuggestions.Replace(_viewModel.WaitingOnSuggestions);
    }

    // Browse: pick a file, or - from the second choice - a folder. The path goes into the box as a link.
    private void BrowseLink_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = (UIElement)sender, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        var file = new MenuItem { Header = "Choose a _File..." };
        var folder = new MenuItem { Header = "Choose a F_older..." };
        // Deferred: the dialog opens after the menu has closed, the same re-entrancy care as the board's menus.
        file.Click += (_, _) => Dispatcher.BeginInvoke(new Action(() =>
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Title = "Choose a File to Link To", CheckFileExists = true };
            if (dialog.ShowDialog(this) == true) SetLinkText(dialog.FileName);
        }));
        folder.Click += (_, _) => Dispatcher.BeginInvoke(new Action(() =>
        {
            var dialog = new Microsoft.Win32.OpenFolderDialog { Title = "Choose a Folder to Link To" };
            if (dialog.ShowDialog(this) == true) SetLinkText(dialog.FolderName);
        }));
        menu.Items.Add(file);
        menu.Items.Add(folder);
        menu.IsOpen = true;
    }

    private void SetLinkText(string text)
    {
        WebsiteUrlTextBox.Text = text;
        WebsiteUrlTextBox.CaretIndex = text.Length;
    }

    // A file or folder dragged from Explorer fills the box with its path. Only the first one is
    // taken; anything that is not a file drop is left to the box as ordinary text.
    private static bool HasDroppedPath(DragEventArgs e) =>
        e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 };

    private void LinkTextBox_PreviewDragOver(object sender, DragEventArgs e)
    {
        if (!HasDroppedPath(e)) return;
        e.Effects = DragDropEffects.Link;
        e.Handled = true;
    }

    private void LinkTextBox_PreviewDrop(object sender, DragEventArgs e)
    {
        if (!HasDroppedPath(e)) return;
        SetLinkText(((string[])e.Data.GetData(DataFormats.FileDrop))[0]);
        e.Handled = true;
    }

    // Opens whatever is currently typed, not the card's saved value, so a link pasted in during
    // this edit can be tried out before saving.
    private void OpenWebsite_Click(object sender, RoutedEventArgs e)
    {
        UrlLauncher.Open(WebsiteUrlTextBox.Text, this);
    }

    // The Task box is one line: text pasted with line breaks comes in with spaces instead, rather than cut at the first break.
    private static void PasteTaskOnOneLine(object sender, DataObjectPastingEventArgs e)
    {
        if (e.DataObject.GetData(DataFormats.UnicodeText) is not string text || !text.Contains('\n') && !text.Contains('\r')) return;
        var oneLine = new DataObject();
        oneLine.SetData(DataFormats.UnicodeText, TaskTitle.OneLine(text));
        e.DataObject = oneLine;
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        _fixEndsOfAutoCorrectBoxes(); // Ctrl+S and Enter move no focus, so a slip ending the box is fixed here
        var details = TaskTitle.Keep(DetailsTextBox.Text.Trim(), _cardToEdit?.Title);
        if (string.IsNullOrWhiteSpace(details) ||
            CategoryComboBox.SelectedItem is not ColumnViewModel column ||
            PriorityComboBox.SelectedItem is not ComboBoxItem priorityItem)
        {
            return;
        }

        if (ProjectComboBox.SelectedItem is not ProjectViewModel project)
        {
            ShowMainTab();
            Dialogs.Tell(this, "Project Required", "Choose a project before saving.\n\nEvery task belongs to a project.", DialogTone.Warning);
            return;
        }

        var dueTime = CurrentDueTime();
        if (dueTime is null && !string.IsNullOrWhiteSpace(DueTimeTextBox.Text))
        {
            Dialogs.Tell(this, "Time Not Recognised", "The due time is not recognised.\n\nEnter it like 2:30 PM or 14:30, or leave it blank.", DialogTone.Warning);
            ShowMainTab();
            DueTimeTextBox.Focus();
            return;
        }
        if (dueTime is not null && DueDatePicker.SelectedDate is null)
        {
            Dialogs.Tell(this, "Due Date Required", "A due time needs a due date.\n\nPick a due date, or clear the time.", DialogTone.Warning);
            ShowMainTab();
            DueDatePicker.Focus();
            return;
        }
        if (StartDatePicker.SelectedDate is { } startDate && DueDatePicker.SelectedDate is { } dueDate && startDate.Date > dueDate.Date)
        {
            Dialogs.Tell(this, "Start Date After Due Date", "The start date is after the due date.\n\nMove one of them, or clear the start date.", DialogTone.Warning);
            ShowMainTab();
            StartDatePicker.Focus();
            return;
        }
        if (!string.IsNullOrWhiteSpace(WebsiteUrlTextBox.Text) && UrlLauncher.ValidLink(WebsiteUrlTextBox.Text) is null)
        {
            Dialogs.Tell(this, "Link Not Allowed", "The Link field cannot be saved as it is.\n\n" + UrlLauncher.AllowedLinksMessage + " Fix the field, or clear it.", DialogTone.Warning);
            ShowSecondaryTab();
            WebsiteUrlTextBox.Focus();
            WebsiteUrlTextBox.SelectAll();
            return;
        }

        if (IsDayRangeChosen && !TryReadRecurrenceRange(out _))
        {
            Dialogs.Tell(this, "Days of the Month",
                $"Enter the first and last day of the month for this task to repeat on, from 1 to {MonthDayRange.Largest}, with the first no later than the last.\n\nFor example 1 to 10, or 5 to 12.", DialogTone.Warning);
            ShowMainTab();
            RecurrenceRangeFromTextBox.Focus();
            RecurrenceRangeFromTextBox.SelectAll();
            return;
        }

        if (IsEveryChosen && !TryReadRecurrenceEvery(out _))
        {
            Dialogs.Tell(this, "Repeat Every",
                $"Enter how often this task repeats as a whole number from 1 to {RecurrenceInterval.Largest}.\n\nFor example 2 for every 2 years, or leave it at 1.", DialogTone.Warning);
            ShowMainTab();
            RecurrenceEveryTextBox.Focus();
            RecurrenceEveryTextBox.SelectAll();
            return;
        }

        if (!TryReadRecurrenceCount(out var recurrencesLeft))
        {
            Dialogs.Tell(this, "Number of Times",
                "Enter how many times this task should happen in all, from 1 to 999.\n\nOr leave the box empty to keep it repeating with no end.", DialogTone.Warning);
            ShowMainTab();
            RecurrenceCountTextBox.Focus();
            RecurrenceCountTextBox.SelectAll();
            return;
        }

        if (!TryReadCustomValues(out var customValues, out var failedField))
        {
            ShowSecondaryTab();
            Dialogs.Tell(this, "Custom Field", $"\"{failedField!.Field.Name}\" must be a number, like 12 or 3.5.\n\nFix it, or clear the box.", DialogTone.Warning);
            failedField.Control.Focus();
            return;
        }

        // Finishing it - Mark Done, or saving it into Done - while it waits on a task still open is refused.
        var alreadyDone = _cardToEdit is not null && (_viewModel.DoneColumn?.Cards.Contains(_cardToEdit) ?? false);
        if ((MarkDoneRequested || (column.Name == "Done" && !alreadyDone)) && OpenTasksThisWaitsOn() is { Count: > 0 } waitingOn)
        {
            ShowSecondaryTab(); // Related tasks
            Dialogs.Tell(this, "Waiting on Another Task",
                $"This task can't be marked Done yet. It is waiting on {MainViewModel.QuoteTitles(waitingOn)}.\n\n"
                + $"Finish {(waitingOn.Count == 1 ? "that task" : "those tasks")} first, or remove the link under Related tasks.", DialogTone.Warning);
            return;
        }

        TaskDetails = details;
        SelectedCustomValues = customValues;
        SelectedDueTime = dueTime;
        SelectedColumn = column;
        SelectedProject = project;
        SelectedGoal = GoalComboBox.SelectedItem as GoalViewModel;
        SelectedPriority = (string)priorityItem.Content;
        SelectedDueDate = DueDatePicker.SelectedDate;
        SelectedStartDate = StartDatePicker.SelectedDate;
        SelectedPeople = [.. _selectedPeople];
        _notesBlocks = NotesEditor.Blocks;
        var notesText = RichNotes.ToPlainText(_notesBlocks);
        Notes = string.IsNullOrWhiteSpace(notesText) ? null : notesText.Trim();
        NextActions = NextActionsTextBox.Text.Trim();
        WebsiteUrl = UrlLauncher.ValidLink(WebsiteUrlTextBox.Text);
        WaitingOn = string.IsNullOrWhiteSpace(WaitingOnTextBox.Text) ? null : WaitingOnTextBox.Text.Trim();

        IsRecurring = RecurringCheckBox.IsChecked == true;
        RecurrencePattern = ChosenRecurrencePattern();

        // A day range is due on one of its own days: a date outside it moves to the next one in it.
        if (MonthDayRange.Parse(RecurrencePattern) is { } dayRange && (SelectedDueDate is not { } due || !dayRange.Contains(due)))
        {
            SelectedDueDate = dayRange.FirstOnOrAfter(SelectedDueDate ?? DateTime.Today);
            if (SelectedStartDate is not null) SelectedStartDate = SelectedDueDate;
        }
        RecurrencesLeft = IsRecurring ? recurrencesLeft : null;
        ForceEditOnComplete = ForceEditOnCompleteCheckBox.IsChecked == true;

        SelectedFlags = FlagsPanel.Children.OfType<CheckBox>()
            .Where(cb => cb.IsChecked == true)
            .Select(cb => (FlagViewModel)cb.Tag)
            .ToList();

        SelectedSubTasks = SubTasksPanel.Children.OfType<Grid>()
            .Select(row => new
            {
                Title = ((TextBox)row.Children[2]).Text.Trim(),
                IsDone = ((System.Windows.Controls.Primitives.ToggleButton)row.Children[1]).IsChecked == true
            })
            .Where(s => !string.IsNullOrWhiteSpace(s.Title))
            .Select(s => new SubTaskViewModel(new SubTaskItem { Title = s.Title, IsDone = s.IsDone }))
            .ToList();
        SubTasksPickOne = SubTasksPickOneCheckBox.IsChecked == true;

        SelectedAttachments = AttachmentsPanel.Children.OfType<Grid>()
            .Select(row => (AttachmentViewModel)row.Tag)
            .ToList();

        DialogResult = true;
        Close();
    }
}
