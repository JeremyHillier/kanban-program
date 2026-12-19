using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using KanbanApp.Models;
using KanbanApp.Services;
using KanbanApp.ViewModels;

namespace KanbanApp.Views;

// Archived tasks: filter by when they were archived, then bring back (button, or double-click one) or permanently delete
// the selected ones (Shift/Ctrl and click, Ctrl+A or Select All pick several). Works like Deleted Tasks; the list logic
// is shared in RecoverableTaskList.
public partial class ArchivedTasksWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly RecoverableTaskList<ArchivedCardInfo> _list;

    public ArchivedTasksWindow(MainViewModel viewModel, List<ArchivedCardInfo> archivedCards)
    {
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height * 0.9;
        _viewModel = viewModel;
        _list = new RecoverableTaskList<ArchivedCardInfo>(archivedCards, i => i.ArchivedAt);
        ArchivedList.ItemsSource = _list.Shown;
        UpdateEmptyState();
    }

    private List<ArchivedCardInfo> Selected => [.. ArchivedList.SelectedItems.Cast<ArchivedCardInfo>()];

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        ArchivedList.SelectAll();
        ArchivedList.Focus();
    }

    private void ArchivedList_SelectionChanged(object sender, SelectionChangedEventArgs e) => ShowSelection();

    // The buttons work on the selection, so they wait for one; the count says how many of the list it is.
    private void ShowSelection()
    {
        var count = ArchivedList.SelectedItems.Count;
        ReactivateButton.IsEnabled = PermanentlyDeleteButton.IsEnabled = count > 0;
        SelectAllButton.IsEnabled = !_list.IsEmpty;
        SelectedCountText.Text = count == 0 ? "" : $"{count} of {_list.Shown.Count} selected";
    }

    private void ArchivedList_PreviewKeyDown(object sender, KeyEventArgs e)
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

    private void ArchivedList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ArchivedList.SelectedItem is not ArchivedCardInfo selected) return;

        // Deferred via BeginInvoke: this double-click still bubbles up from the clicked ListBoxItem,
        // so removing it from the bound list synchronously here tears down that item's own container
        // mid-dispatch — the same WPF deadlock documented on the board's quick-edit popups.
        Dispatcher.BeginInvoke(new Action(() => Reactivate([selected])), DispatcherPriority.Background);
    }

    internal void Reactivate(IReadOnlyList<ArchivedCardInfo> items)
    {
        foreach (var item in items)
        {
            _viewModel.ReactivateCard(item.Id, item.Title);
            _list.Remove(item);
        }
        UpdateEmptyState();
    }

    // Right-click a task outside the selection and it becomes the selection; inside it, the menu covers them all.
    private void ArchivedItem_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: ArchivedCardInfo item } element) return;

        if (!ArchivedList.SelectedItems.Contains(item)) ArchivedList.SelectedItem = item;
        var items = Selected;
        RecoverableTaskPrompts.ShowPermanentDeleteMenu(element, () => ConfirmAndPermanentlyDelete(items), items.Count);
        e.Handled = true;
    }

    private void ConfirmAndPermanentlyDelete(List<ArchivedCardInfo> items)
    {
        if (items.Count == 0) return;
        if (!RecoverableTaskPrompts.ConfirmPermanentDelete(this, [.. items.Select(i => i.Title)])) return;

        // Deferred via BeginInvoke: same reasoning as Reactivate above - it can fire from a ContextMenu opened on an
        // item's container that's about to be removed.
        Dispatcher.BeginInvoke(new Action(() => PermanentlyDelete(items)), DispatcherPriority.Background);
    }

    // Erases them with no question asked: the confirmation is the caller's (tests call this directly).
    internal void PermanentlyDelete(IReadOnlyList<ArchivedCardInfo> items)
    {
        foreach (var item in items)
        {
            _viewModel.PermanentlyDeleteCard(item.Id, item.Title, "Archived");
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
