using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using KanbanApp.Services;
using KanbanApp.ViewModels;

namespace KanbanApp.Views;

public partial class ImportedTasksWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly ObservableCollection<ImportedRowEditViewModel> _rows;

    // The grid's contents as last saved (or as first loaded), so Close can tell whether there are
    // edits to lose. Unlike the task dialog this window stays open after saving, so it's re-taken
    // on every successful save rather than only once.
    private string _savedSignature;

    public ImportedTasksWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width * 0.95);
        _viewModel = viewModel;
        DataContext = viewModel;

        _rows = new ObservableCollection<ImportedRowEditViewModel>(
            viewModel.GetImportedCards().Select(c => new ImportedRowEditViewModel(c, viewModel)));
        RowsList.ItemsSource = _rows;
        EmptyStateText.Visibility = _rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        foreach (var row in _rows) row.PropertyChanged += (_, _) => ShowAllImported();
        _rows.CollectionChanged += (_, _) => ShowAllImported();
        ShowAllImported();

        _savedSignature = BuildSignature();
    }

    // The box at the top of the Imported column: ticked, clear, or a dash when the rows differ.
    private void ShowAllImported()
    {
        var rows = _rows.Where(r => !r.IsDeleting).ToList();
        AllImportedCheckBox.IsEnabled = rows.Count > 0;
        AllImportedCheckBox.IsChecked = rows.Count > 0 && rows.All(r => r.IsImported) ? true : rows.Any(r => r.IsImported) ? null : false;
    }

    private void AllImported_Click(object sender, RoutedEventArgs e) => ToggleAllImported();

    // Ticks every row, or clears them when all are ticked already. Nothing is written until the list is saved.
    internal void ToggleAllImported()
    {
        var rows = _rows.Where(r => !r.IsDeleting).ToList();
        var tick = !rows.All(r => r.IsImported);
        foreach (var row in rows) row.IsImported = tick;
        ShowAllImported(); // the click itself flipped the box, whatever the rows say
    }

    private string BuildSignature() => string.Join("|", _rows.Select(r =>
        $"{r.Card.Id}{r.Title}{r.ColumnId}{r.ProjectId}{r.GoalId}{string.Join(",", r.PeopleIds)}{r.Priority}{r.DueDate:yyyy-MM-dd}{r.IsImported}{r.IsDeleting}"));

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        base.OnClosing(e);
        if (e.Cancel || BuildSignature() == _savedSignature) return;

        if (!UnsavedChangesGuard.ConfirmDiscard(this))
        {
            e.Cancel = true;
        }
    }

    private void DatePicker_Loaded(object sender, RoutedEventArgs e) => CalendarWheelSupport.Attach((DatePicker)sender);

    // The rows lose width to the vertical scrollbar whenever there are enough of them to scroll, so
    // the header gives up the same width on its right to keep its columns over the right cells.
    private void RowsScrollViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        var scrollBarWidth = Math.Max(0, RowsScrollViewer.ActualWidth - RowsScrollViewer.ViewportWidth);
        HeaderGrid.Margin = new Thickness(1, 10, 1 + scrollBarWidth, 4);
    }

    // Who: Unassigned, then a tick box per person. The list stays open, so several can be ticked; the first ticked is the
    // lead, shown with (lead) once there are two or more.
    private void WhoCell_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ImportedRowEditViewModel row } cell) return;
        var menu = new ContextMenu { PlacementTarget = cell, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom, MinWidth = cell.ActualWidth };
        var unassigned = new MenuItem { Header = "Unassigned", IsCheckable = true, IsChecked = row.PeopleIds.Count == 0, StaysOpenOnClick = true };
        menu.Items.Add(unassigned);
        menu.Items.Add(new Separator());
        var boxes = new List<(MenuItem Item, PersonViewModel Person)>();
        foreach (var person in row.AvailablePeople)
        {
            var item = new MenuItem { IsCheckable = true, StaysOpenOnClick = true };
            item.Click += (_, _) => { row.TogglePerson(person.Id); Refresh(); };
            boxes.Add((item, person));
            menu.Items.Add(item);
        }
        unassigned.Click += (_, _) => { row.ClearPeople(); Refresh(); };
        Refresh();
        menu.IsOpen = true;

        void Refresh()
        {
            unassigned.IsChecked = row.PeopleIds.Count == 0;
            foreach (var (item, person) in boxes)
            {
                item.IsChecked = row.HasPerson(person.Id);
                item.Header = row.PeopleIds.Count > 1 && row.PeopleIds[0] == person.Id ? $"{person.Name}  (lead)" : person.Name;
            }
        }
    }

    // Delete on a row marks it (and Keep unmarks it); nothing is deleted until the list is saved.
    private void DeleteRow_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is ImportedRowEditViewModel row) row.IsDeleting = !row.IsDeleting;
    }

    private void SaveChanges_Click(object sender, RoutedEventArgs e)
    {
        if (SaveRows() is { } deleted)
            Dialogs.Tell(this, "Imported Tasks", deleted == 0 ? "Changes saved."
                : $"Changes saved. {deleted} task{(deleted == 1 ? " was" : "s were")} deleted and can be found in Deleted Tasks.");
    }

    // Writes the list to the board: the edits, the Imported ticks, and the tasks marked Delete (one Undo step, to Deleted Tasks).
    // Returns how many were deleted, or null when a row with no task details stopped the save.
    internal int? SaveRows()
    {
        var toRemove = new List<ImportedRowEditViewModel>();
        var deleting = _rows.Where(r => r.IsDeleting).ToList();

        foreach (var row in _rows.Except(deleting))
        {
            if (string.IsNullOrWhiteSpace(row.Title))
            {
                Dialogs.Tell(this, "Missing Task Details", "A row has no task details, so nothing was saved.\n\nFill it in, or click Delete on its row, then save again.", DialogTone.Warning);
                return null;
            }

            var column = _viewModel.Columns.FirstOrDefault(c => c.Id == row.ColumnId);
            if (column is null) continue;

            var project = row.ProjectId is null ? null : _viewModel.Projects.FirstOrDefault(p => p.Id == row.ProjectId);
            var goal = row.GoalId is null ? null : _viewModel.Goals.FirstOrDefault(g => g.Id == row.GoalId);
            // Everyone ticked on the row, the lead first.
            IReadOnlyList<PersonViewModel> people = [.. row.PeopleIds.Select(id => _viewModel.People.FirstOrDefault(p => p.Id == id)).OfType<PersonViewModel>()];

            _viewModel.EditCard(row.Card, row.Title, column, project, row.Priority, row.DueDate, people,
                row.Card.IsRecurring, row.Card.RecurrencePattern, goal, row.Card.Flags, row.Card.SubTasks, row.Card.Notes,
                attachments: row.Card.Attachments, forceEditOnComplete: row.Card.ForceEditOnComplete,
                websiteUrl: row.Card.WebsiteUrl, dueTime: row.Card.DueTime, startDate: row.Card.StartDate,
                waitingOn: row.Card.WaitingOn, recurrencesLeft: row.Card.RecurrencesLeft);

            _viewModel.SetCardImported(row.Card, row.IsImported);
            if (!row.IsImported) toRemove.Add(row);
        }

        if (deleting.Count > 0) _viewModel.DeleteCards(deleting.Select(r => r.Card));

        foreach (var row in toRemove.Concat(deleting))
        {
            _rows.Remove(row);
        }

        EmptyStateText.Visibility = _rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        // Re-baseline so closing straight after a save doesn't claim there's unsaved work. Only
        // reached once every row has been written - the blank-title path returns before this.
        _savedSignature = BuildSignature();
        return deleting.Count;
    }
}
