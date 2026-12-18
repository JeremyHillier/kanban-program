using System.Windows.Controls.Primitives;

namespace KanbanApp.Views;

// The grips under the Next Actions and Notes boxes: drag one to make its box taller or shorter. Each task remembers
// its own heights; a new task (and a task never dragged) opens at the heights last dragged for a new task. The Task box
// is one line and has no grip; the setting still holds a Task height, which older copies read with the Notes one.
public partial class AddTaskWindow
{
    private const double SmallestBoxHeight = 40;
    private const double TallestBoxHeight = 600;

    private void NotesGrip_DragDelta(object sender, DragDeltaEventArgs e) =>
        NotesEditor.BoxHeight = Math.Clamp(NotesEditor.BoxHeight + e.VerticalChange, SmallestBoxHeight, TallestBoxHeight);

    private void Grip_DragCompleted(object sender, DragCompletedEventArgs e) =>
        _viewModel.SaveTaskBoxHeights(_cardToEdit?.Id, _viewModel.TaskBoxHeightsFor(_cardToEdit?.Id)?.Task ?? OlderTaskBoxHeight, NotesEditor.BoxHeight);

    private const double OlderTaskBoxHeight = 54; // the Task box's height before it was one line

    private void NextActionsGrip_DragDelta(object sender, DragDeltaEventArgs e) =>
        NextActionsTextBox.Height = Math.Clamp(NextActionsTextBox.Height + e.VerticalChange, SmallestBoxHeight, TallestBoxHeight);

    private void NextActionsGrip_DragCompleted(object sender, DragCompletedEventArgs e) =>
        _viewModel.SaveNextActionsHeight(_cardToEdit?.Id, NextActionsTextBox.Height);

    private void RestoreBoxHeights()
    {
        if (_viewModel.NextActionsHeightFor(_cardToEdit?.Id) is { } nextActions)
            NextActionsTextBox.Height = Math.Clamp(nextActions, SmallestBoxHeight, TallestBoxHeight);
        if (_viewModel.TaskBoxHeightsFor(_cardToEdit?.Id) is not { } heights) return;
        NotesEditor.BoxHeight = Math.Clamp(heights.Notes, SmallestBoxHeight, TallestBoxHeight);
    }
}
