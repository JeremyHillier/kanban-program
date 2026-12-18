using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using KanbanApp.Models;
using KanbanApp.Services;
using KanbanApp.ViewModels;

namespace KanbanApp.Views;

// Sub-tasks: the rows, ticking them (done ones sink to the bottom), dragging to reorder, and
// the progress label. With Pick one ticked the rows are choices: each has a round button instead of a tick box,
// at most one is picked (stored as the one done), and Clear picks none.
// Each row is a Grid: drag handle, the tick (a CheckBox, or a RadioButton for a choice), the title box, the remove button.
// The rows sit in two columns, read across (1 2 / 3 4), so a drop lands before the row the pointer is in the first half of.
public partial class AddTaskWindow
{
    private void AddSubTaskRow(string title = "", bool isDone = false)
    {
        var row = new Grid { Margin = new Thickness(3, 0, 3, 3) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var dragHandle = new TextBlock
        {
            Text = "☰",
            FontSize = 12,
            Foreground = (Brush)FindResource("SecondaryTextBrush"),
            Cursor = Cursors.SizeAll,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 6, 0),
            ToolTip = "Drag to reorder"
        };
        Grid.SetColumn(dragHandle, 0);
        dragHandle.PreviewMouseLeftButtonDown += (_, args) =>
        {
            _subTaskDragStartPoint = args.GetPosition(null);
            _subTaskDragCandidate = row;
        };
        dragHandle.MouseMove += (_, args) =>
        {
            if (args.LeftButton != MouseButtonState.Pressed || !ReferenceEquals(_subTaskDragCandidate, row)) return;

            var currentPosition = args.GetPosition(null);
            var diff = _subTaskDragStartPoint - currentPosition;
            if (Math.Abs(diff.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(diff.Y) < SystemParameters.MinimumVerticalDragDistance)
            {
                return;
            }

            DragDrop.DoDragDrop(dragHandle, row, DragDropEffects.Move);
            _subTaskDragCandidate = null;
            // Safety net: DragOver/Drop normally clear this, but a drag that ends outside the panel
            // (dropped elsewhere, or cancelled with Escape) wouldn't otherwise get a chance to.
            SubTaskInsertionIndicator.Visibility = Visibility.Collapsed;
        };

        var checkBox = NewSubTaskTick(isDone);

        var textBox = new TextBox
        {
            Text = title,
            Padding = new Thickness(6, 3, 6, 3),
            Style = (Style)FindResource("HoverTextBoxStyle"),
            Background = (Brush)FindResource("InputBackgroundBrush"),
            Foreground = (Brush)FindResource("PrimaryTextBrush"),
            // Set here rather than in XAML because these rows are built in code, one per sub-task.
            Language = System.Windows.Markup.XmlLanguage.GetLanguage("en-US")
        };
        // Spell check starts when the row is first clicked into, not when the window opens: Windows takes about
        // 0.2 s to set up each checked box, so a task with many sub-tasks opened slowly. The list and the right-click
        // menu are attached now, which costs nothing while it is off.
        _viewModel.Dictionary.Attach(textBox);
        void StartSpellCheck(object sender, System.Windows.Input.KeyboardFocusChangedEventArgs e)
        {
            textBox.GotKeyboardFocus -= StartSpellCheck;
            SpellCheck.SetIsEnabled(textBox, true);
        }
        textBox.GotKeyboardFocus += StartSpellCheck;
        Grid.SetColumn(textBox, 2);

        var deleteButton = new Button
        {
            Width = 22,
            Height = 22,
            Margin = new Thickness(6, 0, 0, 0),
            Padding = new Thickness(0),
            Background = (Brush)FindResource("ButtonBackgroundBrush"),
            Foreground = (Brush)FindResource("PrimaryTextBrush"),
            ToolTip = "Remove sub-task"
        };
        ButtonGlyph.SetShape(deleteButton, ButtonGlyphShape.Cross);
        Grid.SetColumn(deleteButton, 3);
        deleteButton.Click += (_, _) =>
        {
            SubTasksPanel.Children.Remove(row);
            UpdateSubTaskProgressLabel();
        };

        row.Children.Add(dragHandle);
        row.Children.Add(checkBox);
        row.Children.Add(textBox);
        row.Children.Add(deleteButton);
        SubTasksPanel.Children.Add(row);

        if (string.IsNullOrEmpty(title))
        {
            textBox.Focus();
        }

        UpdateSubTaskProgressLabel();
    }

    private bool IsPickOne => SubTasksPickOneCheckBox.IsChecked == true;

    // The tick for a row: a tick box, or a round button when the sub-tasks are choices. Each row is its own panel, so the
    // round buttons are not grouped by WPF; picking one unpicks the others here.
    private ToggleButton NewSubTaskTick(bool isDone)
    {
        ToggleButton tick = IsPickOne
            ? new RadioButton { ToolTip = "Choose this one" }
            : new CheckBox();
        tick.IsChecked = isDone;
        tick.VerticalAlignment = VerticalAlignment.Center;
        tick.Margin = new Thickness(0, 0, 6, 0);
        tick.Checked += SubTaskCheckBox_Changed;
        tick.Unchecked += SubTaskCheckBox_Changed;
        Grid.SetColumn(tick, 1);
        return tick;
    }

    private IEnumerable<ToggleButton> SubTaskTicks() => SubTasksPanel.Children.OfType<Grid>().Select(row => (ToggleButton)row.Children[1]);

    // Switching between a checklist and choices swaps each row's tick, keeping what is ticked; for choices, only the first.
    private void SubTasksPickOne_Changed(object sender, RoutedEventArgs e)
    {
        var picked = false;
        foreach (var row in SubTasksPanel.Children.OfType<Grid>())
        {
            var old = (ToggleButton)row.Children[1];
            var isDone = old.IsChecked == true && !(IsPickOne && picked);
            picked |= isDone;
            old.Checked -= SubTaskCheckBox_Changed;
            old.Unchecked -= SubTaskCheckBox_Changed;
            row.Children.RemoveAt(1);
            row.Children.Insert(1, NewSubTaskTick(isDone));
        }
        UpdateSubTaskProgressLabel();
    }

    private void ClearSubTaskPick_Click(object sender, RoutedEventArgs e)
    {
        foreach (var tick in SubTaskTicks()) tick.IsChecked = false;
        UpdateSubTaskProgressLabel();
    }

    private void SubTaskCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        // A choice picked unpicks the others.
        if (IsPickOne && sender is RadioButton { IsChecked: true } chosen)
        {
            foreach (var tick in SubTaskTicks().Where(t => !ReferenceEquals(t, chosen))) tick.IsChecked = false;
        }

        UpdateSubTaskProgressLabel();
        if (IsPickOne) return; // choices stay in the order given; only a checklist sinks done ones to the bottom

        // Deferred via BeginInvoke: reordering the panel while this CheckBox's own Checked/Unchecked
        // handler is still dispatching would tear down its row mid-event - the same WPF deadlock
        // documented throughout this codebase (see ReminderWindow.MarkDoneCheckBox_Checked).
        Dispatcher.BeginInvoke(new Action(ReorderSubTasksByDoneState), DispatcherPriority.Background);
    }

    // Stable sort: not-done rows first, done rows last, preserving each group's existing relative
    // order (LINQ OrderBy is a stable sort) so completed sub-tasks settle at the bottom without
    // otherwise reshuffling anything - including rows the user just manually dragged into place.
    private void ReorderSubTasksByDoneState()
    {
        var sorted = SubTasksPanel.Children.OfType<Grid>()
            .OrderBy(row => ((ToggleButton)row.Children[1]).IsChecked == true)
            .ToList();

        SubTasksPanel.Children.Clear();
        foreach (var row in sorted)
        {
            SubTasksPanel.Children.Add(row);
        }
    }

    private void SubTasksPanel_DragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(typeof(Grid)) is not Grid draggedRow)
        {
            SubTaskInsertionIndicator.Visibility = Visibility.Collapsed;
            return; // a file: the window attaches it
        }
        e.Handled = true;

        e.Effects = DragDropEffects.Move;
        var (_, at, height) = GetSubTaskDropTarget(e.GetPosition(SubTasksPanel), draggedRow);
        SubTaskInsertionIndicator.Margin = new Thickness(Math.Max(0, at.X - 2), at.Y, 0, 0);
        SubTaskInsertionIndicator.Height = height;
        SubTaskInsertionIndicator.Visibility = Visibility.Visible;
    }

    private void SubTasksPanel_DragLeave(object sender, DragEventArgs e)
    {
        // DragLeave fires spuriously whenever the mouse crosses onto a child element that isn't
        // itself drop-enabled (a row's TextBox/CheckBox/delete button) - the immediate hit-test
        // target briefly stops being "droppable" even though the mouse is still well within the
        // panel, which was making the indicator flicker as it tracked the cursor across row content.
        // Only actually hide it once the mouse has genuinely left the panel's bounds.
        var position = e.GetPosition(SubTasksPanel);
        if (position.X >= 0 && position.X <= SubTasksPanel.ActualWidth &&
            position.Y >= 0 && position.Y <= SubTasksPanel.ActualHeight)
        {
            return;
        }

        SubTaskInsertionIndicator.Visibility = Visibility.Collapsed;
    }

    private void SubTasksPanel_Drop(object sender, DragEventArgs e)
    {
        SubTaskInsertionIndicator.Visibility = Visibility.Collapsed;
        if (e.Data.GetData(typeof(Grid)) is not Grid draggedRow) return; // a file: the window attaches it
        e.Handled = true;

        var dropPosition = e.GetPosition(SubTasksPanel);
        var (newIndex, _, _) = GetSubTaskDropTarget(dropPosition, draggedRow);

        // Deferred via BeginInvoke: same reasoning as SubTaskCheckBox_Changed above - this handler
        // still runs nested inside DoDragDrop's own message loop when Drop fires (Drop fires before
        // DoDragDrop returns to the drag handle's MouseMove), so mutating SubTasksPanel.Children here
        // immediately carries the same risk as mutating it from inside a Checked/Click handler.
        Dispatcher.BeginInvoke(new Action(() =>
        {
            var children = SubTasksPanel.Children;
            var oldIndex = children.IndexOf(draggedRow);
            if (oldIndex < 0) return;

            children.RemoveAt(oldIndex);
            var insertAt = newIndex;
            if (insertAt > oldIndex) insertAt--;
            children.Insert(Math.Clamp(insertAt, 0, children.Count), draggedRow);
        }), DispatcherPriority.Background);
    }

    // Where a drop would land (Index, in "before removal" Children-count space - see the adjustment in SubTasksPanel_Drop
    // above), and where the insertion bar goes: the left edge of the row it lands before, or the right edge of the last
    // row, relative to SubTasksPanel. DragOver and Drop both ask here, so they always agree.
    private (int Index, Point Bar, double Height) GetSubTaskDropTarget(Point positionInPanel, Grid draggedRow)
    {
        var rows = SubTasksPanel.Children.OfType<Grid>().Where(r => !ReferenceEquals(r, draggedRow)).ToList();
        foreach (var row in rows)
        {
            var corner = row.TranslatePoint(new Point(0, 0), SubTasksPanel);
            var above = positionInPanel.Y < corner.Y;
            var leftHalfOfIt = positionInPanel.Y < corner.Y + row.ActualHeight && positionInPanel.X < corner.X + row.ActualWidth / 2;
            if (above || leftHalfOfIt) return (SubTasksPanel.Children.IndexOf(row), corner, row.ActualHeight);
        }

        if (rows.Count == 0) return (SubTasksPanel.Children.Count, new Point(0, 0), 0);
        var last = rows[^1];
        var end = last.TranslatePoint(new Point(last.ActualWidth, 0), SubTasksPanel);
        return (SubTasksPanel.Children.Count, end, last.ActualHeight);
    }

    private void UpdateSubTaskProgressLabel()
    {
        var checkBoxes = SubTaskTicks().ToList();
        ClearSubTaskPickButton.Visibility = IsPickOne && checkBoxes.Any(cb => cb.IsChecked == true) ? Visibility.Visible : Visibility.Collapsed;

        if (checkBoxes.Count == 0)
        {
            SubTaskProgressLabel.Text = string.Empty;
            return;
        }

        if (IsPickOne)
        {
            SubTaskProgressLabel.Text = SubTaskRules.ChoiceText(SubTasksPanel.Children.OfType<Grid>()
                .Select(row => (((TextBox)row.Children[2]).Text.Trim(), ((ToggleButton)row.Children[1]).IsChecked == true)));
            return;
        }

        var done = checkBoxes.Count(cb => cb.IsChecked == true);
        SubTaskProgressLabel.Text = $"{done}/{checkBoxes.Count} ({done * 100 / checkBoxes.Count}%)";
    }

    private void AddSubTaskRow_Click(object sender, RoutedEventArgs e)
    {
        AddSubTaskRow();
    }
}
