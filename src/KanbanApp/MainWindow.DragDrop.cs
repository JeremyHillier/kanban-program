using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp;

// Dragging cards: picking one (or a selected group) up, moving it to another column, and
// reordering within a column with the insertion line.
public partial class MainWindow
{
    // Set when a plain click lands on a card that's part of a multi-selection: the selection is
    // only cleared if the button comes back up without a drag, since the press may be the start of
    // dragging the whole group.
    private bool _pickOnlyOnMouseUp;

    private void Card_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            if (sender is FrameworkElement { DataContext: CardViewModel card } && DataContext is MainViewModel viewModel)
            {
                EditCard(card, viewModel);
            }
            e.Handled = true;
            return;
        }

        _dragStartPoint = e.GetPosition(null);
        _pickOnlyOnMouseUp = false;

        // Clicks on a card's own buttons (quick-move, flag, email, delete) act on that card only and
        // leave the selection alone.
        if (IsInsideButton(e.OriginalSource as DependencyObject)) return;
        if (sender is not FrameworkElement { DataContext: CardViewModel clicked } || DataContext is not MainViewModel board) return;

        switch (Keyboard.Modifiers)
        {
            case ModifierKeys.Control:
                board.ToggleCardSelection(clicked);
                e.Handled = true;
                break;
            case ModifierKeys.Shift:
                board.SelectCardRange(clicked);
                e.Handled = true;
                break;
            case ModifierKeys.None when clicked.IsSelected:
                // Already picked, perhaps with others: they stay picked in case this starts a drag of them all, and
                // a click that ends without a drag picks just this one.
                _pickOnlyOnMouseUp = true;
                LeaveTextBox();
                break;
            case ModifierKeys.None:
                board.SelectOnlyCard(clicked);
                LeaveTextBox();
                break;
        }
    }

    private void Card_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_pickOnlyOnMouseUp) return;
        _pickOnlyOnMouseUp = false;
        if (sender is FrameworkElement { DataContext: CardViewModel card } && DataContext is MainViewModel board) board.SelectOnlyCard(card);
    }

    // Delete deletes the picked task only when no text box has the key, so clicking a card takes the keyboard out of
    // the search box, or any other text box it was in.
    private void LeaveTextBox()
    {
        if (Keyboard.FocusedElement is not System.Windows.Controls.Primitives.TextBoxBase) return;
        if (!Focus()) Keyboard.ClearFocus();
    }

    private static bool IsInsideButton(DependencyObject? element)
    {
        for (var current = element; current is not null; current = current is System.Windows.Media.Visual
                 ? System.Windows.Media.VisualTreeHelper.GetParent(current)
                 : LogicalTreeHelper.GetParent(current))
        {
            if (current is System.Windows.Controls.Primitives.ButtonBase) return true;
            if (current is System.Windows.Controls.ContentPresenter { Content: CardViewModel }) return false; // reached the card
        }
        return false;
    }

    // What a card drag carries: the grabbed card (the single-card format every handler already
    // understands), plus, when it's part of a multi-selection, the whole group in board order.
    private const string CardGroupFormat = "KanbanApp.CardGroup";

    internal static DataObject CreateCardDragData(CardViewModel grabbed, IReadOnlyList<CardViewModel> selected)
    {
        var data = new DataObject(typeof(CardViewModel), grabbed);
        if (selected.Count > 1 && selected.Contains(grabbed)) data.SetData(CardGroupFormat, selected.ToList());
        return data;
    }

    internal static List<CardViewModel> GetDraggedCards(IDataObject data)
    {
        if (data.GetDataPresent(CardGroupFormat) && data.GetData(CardGroupFormat) is List<CardViewModel> group) return group;
        return data.GetData(typeof(CardViewModel)) is CardViewModel card ? [card] : [];
    }

    private void Card_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;

        var currentPosition = e.GetPosition(null);
        var diff = _dragStartPoint - currentPosition;
        if (Math.Abs(diff.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(diff.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        if (sender is FrameworkElement { DataContext: CardViewModel card } element && DataContext is MainViewModel viewModel)
        {
            // A drag, not a click, so the mouse-up mustn't clear the selection being dragged.
            _pickOnlyOnMouseUp = false;

            // Dragging a card that isn't selected drags just that card, and drops the selection so
            // what's highlighted always matches what the next group drag would carry.
            if (!card.IsSelected && viewModel.SelectedCardCount > 0) viewModel.ClearCardSelection();

            // The lane it is dragged out of, if the board is in swimlane mode: dropping on another person's lane swaps them.
            _dragFromLane = null;
            for (DependencyObject? up = element; up is not null; up = System.Windows.Media.VisualTreeHelper.GetParent(up))
            {
                if (up is FrameworkElement { DataContext: LaneColumnViewModel fromColumn }) { _dragFromLane = fromColumn.Lane; break; }
            }

            viewModel.SetLaneDragActive(true); // every lane shows while dragging, empty ones too
            DragDrop.DoDragDrop(element, CreateCardDragData(card, viewModel.SelectedCards), DragDropEffects.Move);
            viewModel.SetLaneDragActive(false);
            _dragFromLane = null;

            // DoDragDrop blocks until the drag ends, however it ends (drop, Esc-cancel, focus loss).
            // Clearing every column's insertion-line indicator here, unconditionally, guarantees none
            // are left stuck visible even when a DragLeave/Drop never fired for whichever column last
            // showed one - e.g. a drop landing on Column_Drop's cross-column move instead of the
            // card area's own manual-reorder Drop, which was the only path resetting it before.
            foreach (var col in viewModel.Columns)
            {
                col.IsDropIndicatorVisible = false;
            }
            foreach (var laneColumn in viewModel.Lanes.SelectMany(l => l.Columns)) laneColumn.IsDropIndicatorVisible = false;
        }
    }

    private LaneViewModel? _dragFromLane;

    private void Card_DragOver(object sender, DragEventArgs e)
    {
        var canDrop = OutlookDragDropHelper.HasDroppableFiles(e.Data);
        e.Effects = canDrop ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = canDrop;
    }

    private void Card_Drop(object sender, DragEventArgs e)
    {
        if (!OutlookDragDropHelper.HasDroppableFiles(e.Data)) return;
        e.Handled = true;

        if (sender is not FrameworkElement { DataContext: CardViewModel card } || DataContext is not MainViewModel viewModel) return;

        if (OutlookDragDropHelper.ReadDroppedFiles(this, e.Data, viewModel.AttachmentsDir) is not { } files) return;

        foreach (var file in files)
        {
            viewModel.AddAttachmentToCard(card, file.FilePath, file.DisplayName);
        }
    }

    private void Column_Drop(object sender, DragEventArgs e)
    {
        var dragged = GetDraggedCards(e.Data);
        if (dragged.Count > 0 &&
            sender is FrameworkElement { DataContext: ColumnViewModel column } &&
            DataContext is MainViewModel viewModel)
        {
            var fromLane = _dragFromLane; // read now: it is cleared when the drag ends, before the deferred move below runs
            // Deferred via BeginInvoke: same defensive reasoning as QuickMove_Click — this handler
            // still runs nested inside DoDragDrop's own message loop (Drop fires before DoDragDrop
            // returns to Card_MouseMove), so mutating the collection here immediately carries the
            // same class of risk as mutating it from inside a Click handler.
            Dispatcher.BeginInvoke(new Action(() =>
            {
                // On a swimlane's column the task also joins that lane (its project, goal or person changes).
                var moved = column is LaneColumnViewModel laneColumn ? viewModel.DropOnLane(laneColumn, dragged, null, fromLane) : viewModel.MoveCards(dragged, column);
                column = RealColumn(column);

                // One card gets the usual completion prompt. A group moved into Done skips the
                // optional "add a note?" question rather than asking once per card, but a task set
                // to force an edit on completion still opens, since that is the task's own setting.
                var askForNote = dragged.Count == 1;
                foreach (var card in moved) MaybePromptCompletionNote(card, column, viewModel, askForNote);
                MaybePromptWaitingOn(moved, column, viewModel);
                MaybePromptNotifySender(moved, column, viewModel);
            }), DispatcherPriority.Background);
        }
    }

    // Positional drag-to-reorder within a column, always available - a card (or a selected group
    // of cards) dragged over its own current column is reordered there, and the board switches into
    // manual sort mode (see MainViewModel.ReorderCardsWithinColumn). A drag that includes any card
    // from a different column keeps using Column_Drop's move, so this deliberately returns false
    // (leaving the event unhandled, to bubble up to Column_Drop) for every other case.
    // The sender is the Grid wrapping each column's card list and its insertion line.
    private static bool TryGetManualReorderContext(object sender, DragEventArgs e,
        out System.Windows.Controls.ItemsControl itemsControl, out ColumnViewModel column, out List<CardViewModel> draggedCards)
    {
        itemsControl = null!;
        column = null!;
        draggedCards = null!;

        if (sender is not System.Windows.Controls.Grid { DataContext: ColumnViewModel col } grid) return false;
        var cards = GetDraggedCards(e.Data);
        if (cards.Count == 0 || !cards.All(RealColumn(col).Cards.Contains)) return false;

        var ic = grid.Children.OfType<System.Windows.Controls.ItemsControl>().FirstOrDefault();
        if (ic is null) return false;

        itemsControl = ic;
        column = col;
        draggedCards = cards;
        return true;
    }

    private void CardsArea_DragOver(object sender, DragEventArgs e)
    {
        if (!TryGetManualReorderContext(sender, e, out var itemsControl, out var column, out var draggedCards)) return;

        e.Handled = true;
        e.Effects = DragDropEffects.Move;

        var (_, indicatorY) = GetCardDropTarget(itemsControl, RealColumn(column), e.GetPosition(itemsControl), draggedCards);
        column.DropIndicatorY = indicatorY;
        column.IsDropIndicatorVisible = true;
    }

    private void CardsArea_DragLeave(object sender, DragEventArgs e)
    {
        if (sender is not System.Windows.Controls.Grid { DataContext: ColumnViewModel column } area) return;

        // Same spurious-DragLeave guard as the sub-task drag indicator (AddTaskWindow.xaml.cs):
        // only actually hide once the mouse has genuinely left the card area's bounds, not just
        // crossed onto a child card that isn't itself drop-enabled.
        var position = e.GetPosition(area);
        if (position.X >= 0 && position.X <= area.ActualWidth &&
            position.Y >= 0 && position.Y <= area.ActualHeight)
        {
            return;
        }

        column.IsDropIndicatorVisible = false;
    }

    private void CardsArea_Drop(object sender, DragEventArgs e)
    {
        if (!TryGetManualReorderContext(sender, e, out var itemsControl, out var column, out var draggedCards)) return;

        e.Handled = true;
        column.IsDropIndicatorVisible = false;
        if (DataContext is not MainViewModel viewModel) return;

        var (newIndex, _) = GetCardDropTarget(itemsControl, RealColumn(column), e.GetPosition(itemsControl), draggedCards);

        var fromLane = _dragFromLane;
        // Deferred via BeginInvoke: same reasoning as Column_Drop/QuickMove_Click above - this
        // handler still runs nested inside DoDragDrop's own message loop, so mutating the Cards
        // collection here immediately carries the same class of risk as mutating it from inside a
        // Click handler.
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (column is LaneColumnViewModel laneColumn) viewModel.DropOnLane(laneColumn, draggedCards, newIndex, fromLane); // also changes the lane if it differs
            else viewModel.ReorderCardsWithinColumn(draggedCards, column, newIndex);
        }), DispatcherPriority.Background);
    }

    // Returns both where a drop would land (Index, in "before anything moves" Cards-count space -
    // matching MainViewModel.ReorderCardsWithinColumn) and the Y position (relative to itemsControl,
    // i.e. on screen) for the insertion-line indicator, so DragOver and Drop always agree. The
    // dragged cards themselves are never a target.
    //
    // The list is virtualized and filtered, so this walks the list's own items (the visible cards)
    // and only the ones that currently have an on-screen element, then maps the matched card back
    // to its position in the full column. Cards without an element are all either above or below
    // the visible area, and the mouse is inside it, so skipping them can't change the answer.
    internal static (int Index, double IndicatorY) GetCardDropTarget(System.Windows.Controls.ItemsControl itemsControl, ColumnViewModel column,
        Point positionInItemsControl, IReadOnlyCollection<CardViewModel> draggedCards)
    {
        CardViewModel? lastCard = null;
        var lastIndex = -1;
        var lastBottom = 0.0;
        var sideBySide = itemsControl.Tag is int columns && columns > 1; // a block showing cards side by side

        var built = BuiltCards(itemsControl, out var total);
        foreach (var (card, container, index) in built)
        {
            var corner = container.TranslatePoint(new Point(0, 0), itemsControl);
            var top = corner.Y;
            if (!draggedCards.Contains(card) &&
                Views.BoardBlocks.DropsBefore(positionInItemsControl, new Rect(corner, new Size(container.ActualWidth, container.ActualHeight)), sideBySide))
            {
                return (column.Cards.IndexOf(card), top);
            }

            lastCard = card;
            lastIndex = index;
            lastBottom = top + container.ActualHeight;
        }

        if (lastCard is null) return (0, 0);

        // Below every card that has an element: after the last visible card in the list means the
        // very end of the column (past any hidden ones too, as before); otherwise straight after
        // the last card on screen.
        return lastIndex == total - 1
            ? (column.Cards.Count, lastBottom)
            : (column.Cards.IndexOf(lastCard) + 1, lastBottom);
    }

    // The cards a list has built, in reading order, each with its place among all the cards the list shows (total): one per
    // item, or row by row when a block shows its cards side by side (Views.CardRow).
    private static List<(CardViewModel Card, FrameworkElement Container, int Index)> BuiltCards(System.Windows.Controls.ItemsControl list, out int total)
    {
        var built = new List<(CardViewModel, FrameworkElement, int)>();
        var items = list.Items;
        if (items.Count > 0 && items[0] is Views.CardRow)
        {
            var index = 0;
            for (var i = 0; i < items.Count; i++)
            {
                var row = (Views.CardRow)items[i];
                if (list.ItemContainerGenerator.ContainerFromIndex(i) is DependencyObject rowContainer && InnerList(rowContainer) is { } inner)
                {
                    for (var j = 0; j < row.Count; j++)
                    {
                        if (inner.ItemContainerGenerator.ContainerFromIndex(j) is FrameworkElement container) built.Add((row[j], container, index + j));
                    }
                }
                index += row.Count;
            }
            total = index;
            return built;
        }

        for (var i = 0; i < items.Count; i++)
        {
            if (list.ItemContainerGenerator.ContainerFromIndex(i) is FrameworkElement container) built.Add(((CardViewModel)items[i], container, i));
        }
        total = items.Count;
        return built;
    }

    private static System.Windows.Controls.ItemsControl? InnerList(DependencyObject element)
    {
        for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(element); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(element, i);
            if (child is System.Windows.Controls.ItemsControl list) return list;
            if (InnerList(child) is { } found) return found;
        }
        return null;
    }
}
