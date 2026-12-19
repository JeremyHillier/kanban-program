using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using KanbanApp.Models;
using KanbanApp.Services;
using KanbanApp.ViewModels;

namespace KanbanApp.Views;

// Deleted tasks: filter by when they were deleted, then bring back or permanently delete the selected ones (Shift/Ctrl
// and click, Ctrl+A or Select All pick several). The list logic is shared with Archived Tasks in RecoverableTaskList.
public partial class DeletedTasksWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly RecoverableTaskList<DeletedCardInfo> _list;

    public DeletedTasksWindow(MainViewModel viewModel, List<DeletedCardInfo> deletedCards)
    {
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height * 0.9;
        _viewModel = viewModel;
        _list = new RecoverableTaskList<DeletedCardInfo>(deletedCards, i => i.DeletedAt);
        DeletedList.ItemsSource = _list.Shown;
        UpdateEmptyState();
    }

    private List<DeletedCardInfo> Selected => [.. DeletedList.SelectedItems.Cast<DeletedCardInfo>()];

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        DeletedList.SelectAll();
        DeletedList.Focus();
    }

    private void DeletedList_SelectionChanged(object sender, SelectionChangedEventArgs e) => ShowSelection();

    // The buttons work on the selection, so they wait for one; the count says how many of the list it is.
    private void ShowSelection()
    {
        var count = DeletedList.SelectedItems.Count;
        ReactivateButton.IsEnabled = PermanentlyDeleteButton.IsEnabled = count > 0;
        SelectAllButton.IsEnabled = !_list.IsEmpty;
        SelectedCountText.Text = count == 0 ? "" : $"{count} of {_list.Shown.Count} selected";
    }

    private void DeletedList_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Delete || Keyboard.Modifiers != ModifierKeys.None) return;
        ConfirmAndPermanentlyDelete(Selected);
        e.Handled = true;
    }

    private void PermanentlyDelete_Click(object sender, RoutedEventArgs e) => ConfirmAndPermanentlyDelete(Selected);

    private void DateRange_Changed(object sender, SelectionChangedEventArgs e) => ApplyDateFilter();

    private void DatePicker_Loaded(object sender, RoutedEventArgs e) => CalendarWheelSupport.Attach((DatePicker)sender);

    private void ClearDates_Click(object sender, RoutedEventArgs e)
    {
        FromDatePicker.SelectedDate = null;
        ToDatePicker.SelectedDate = null;
        ApplyDateFilter();
    }

    private void ApplyDateFilter()
    {
        _list.Filter(FromDatePicker.SelectedDate, ToDatePicker.SelectedDate);
        UpdateEmptyState();
    }

    private void Reactivate_Click(object sender, RoutedEventArgs e)
    {
        var selected = Selected;
        if (selected.Count == 0)
        {
            RecoverableTaskPrompts.NothingSelected(this);
            return;
        }
        Reactivate(selected);
    }

    internal void Reactivate(IReadOnlyList<DeletedCardInfo> items)
    {
        foreach (var item in items)
        {
            _viewModel.ReactivateCard(item.Id, item.Title);
            _list.Remove(item);
        }
        UpdateEmptyState();
    }

    // Right-click a task outside the selection and it becomes the selection; inside it, the menu covers them all.
    private void DeletedItem_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: DeletedCardInfo item } element) return;

        if (!DeletedList.SelectedItems.Contains(item)) DeletedList.SelectedItem = item;
        var items = Selected;
        RecoverableTaskPrompts.ShowPermanentDeleteMenu(element, () => ConfirmAndPermanentlyDelete(items), items.Count);
        e.Handled = true;
    }

    private void ConfirmAndPermanentlyDelete(List<DeletedCardInfo> items)
    {
        if (items.Count == 0) return;
        if (!RecoverableTaskPrompts.ConfirmPermanentDelete(this, [.. items.Select(i => i.Title)])) return;

        // Deferred via BeginInvoke: it can fire from a ContextMenu opened on an item's container that's about to be
        // removed - the same WPF deadlock documented on the board's quick-edit popups if the change happens at once.
        Dispatcher.BeginInvoke(new Action(() => PermanentlyDelete(items)), DispatcherPriority.Background);
    }

    // Erases them with no question asked: the confirmation is the caller's (tests call this directly).
    internal void PermanentlyDelete(IReadOnlyList<DeletedCardInfo> items)
    {
        foreach (var item in items)
        {
            _viewModel.PermanentlyDeleteCard(item.Id, item.Title, "Deleted");
            _list.Remove(item);
        }
        UpdateEmptyState();
    }

    private void UpdateEmptyState()
    {
        EmptyStateText.Visibility = _list.IsEmpty ? Visibility.Visible : Visibility.Collapsed;
        ShowSelection();
    }
}
