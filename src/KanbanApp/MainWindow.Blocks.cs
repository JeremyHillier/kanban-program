using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp;

// The crosses where the blocks meet, one on each line between rows of blocks (BoardBlocks.CrossCount): dragging one moves
// where the blocks meet across and its own line up or down, holding Shift keeps the drag to one direction, and where they
// were left is kept in the task file.
public partial class MainWindow
{
    // The cross being dragged (the number of its line from the top), where in the blocks area the drag began, and the
    // splits then: the splits follow the pointer from there.
    private bool _crossDragging;
    private int _crossLine;
    private Point _crossDragStart;
    private (double X, IReadOnlyList<double> RowSplits) _crossSplitsAtStart;

    private void BlocksCross_DragStarted(object sender, DragStartedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel || sender is not FrameworkElement { DataContext: int line }) return;

        _crossDragging = true;
        _crossLine = line;
        _crossDragStart = Mouse.GetPosition(BlocksArea);
        _crossSplitsAtStart = (viewModel.BlocksSplitX, viewModel.BlocksRowSplits);
        PreviewKeyDown += CrossDrag_KeyChanged;
        PreviewKeyUp += CrossDrag_KeyChanged;
    }

    private void BlocksCross_DragDelta(object sender, DragDeltaEventArgs e) => FollowCrossDrag();

    // Shift pressed or let go without the mouse moving still takes effect at once.
    private void CrossDrag_KeyChanged(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.LeftShift or Key.RightShift) FollowCrossDrag();
    }

    private void FollowCrossDrag()
    {
        if (!_crossDragging || BlocksArea is not { ActualWidth: > 0, ActualHeight: > 0 } area || DataContext is not MainViewModel viewModel) return;

        var (x, rowSplits) = BoardBlocks.DragCross(_crossLine, _crossSplitsAtStart, Mouse.GetPosition(area) - _crossDragStart,
            Keyboard.Modifiers.HasFlag(ModifierKeys.Shift), area.ActualWidth, area.ActualHeight, viewModel.BlockCount);
        viewModel.BlocksSplitX = x;
        viewModel.BlocksRowSplits = rowSplits;
    }

    private void BlocksCross_DragCompleted(object sender, DragCompletedEventArgs e)
    {
        PreviewKeyDown -= CrossDrag_KeyChanged;
        PreviewKeyUp -= CrossDrag_KeyChanged;
        _crossDragging = false;
        (DataContext as MainViewModel)?.SaveBlocksSplit();
    }

    private void BlocksCross_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        (DataContext as MainViewModel)?.ResetBlocksSplit();
        e.Handled = true;
    }
}
