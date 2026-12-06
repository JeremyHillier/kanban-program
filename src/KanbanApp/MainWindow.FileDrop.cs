using System.IO;
using System.Windows;
using System.Windows.Threading;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp;

// A file or Outlook item dropped anywhere on the main window except a card (a card takes it as its own attachment, see
// MainWindow.DragDrop) offers a new task with the file attached: asked first, then the New Task window, which can still
// be cancelled. The files are read while the drop is happening, since an Outlook item can only be read then. If the
// answer is no, the copies made for the task are removed again; if the New Task window is cancelled, it removes them,
// as it does any file it took in and did not save.
public partial class MainWindow
{
    // A file dragged over any part of the board that shows brings the whole board to the front, so the drop can land
    // where it is meant to. At most once every two seconds: the event comes again for every part the mouse crosses.
    private DateTime _lastDragRaise;

    private void Window_PreviewFileDragEnter(object sender, DragEventArgs e)
    {
        if (!OutlookDragDropHelper.HasDroppableFiles(e.Data) || IsActive || DateTime.Now - _lastDragRaise < TimeSpan.FromSeconds(2)) return;
        _lastDragRaise = DateTime.Now;
        BringToFront();
    }

    private void Window_PreviewFileDragOver(object sender, DragEventArgs e)
    {
        if (!TakesFileDrop(e)) return;
        e.Effects = DragDropEffects.Copy;
        e.Handled = true;
    }

    private void Window_PreviewFileDrop(object sender, DragEventArgs e)
    {
        if (!TakesFileDrop(e) || DataContext is not MainViewModel viewModel) return;
        e.Handled = true;

        if (OutlookDragDropHelper.ReadDroppedFiles(this, e.Data, viewModel.AttachmentsDir) is not { Count: > 0 } files) return;

        // Asked once the drop is over, so the program the file came from is not left waiting on the question.
        Dispatcher.BeginInvoke(new Action(() => OfferTaskForDroppedFiles(viewModel, files)), DispatcherPriority.Background);
    }

    // Files (not a card being dragged), and not over a card.
    private static bool TakesFileDrop(DragEventArgs e) =>
        OutlookDragDropHelper.HasDroppableFiles(e.Data) && !IsOverACard(e.OriginalSource);

    private static bool IsOverACard(object? source) => source switch
    {
        FrameworkElement { DataContext: CardViewModel } => true,
        FrameworkContentElement { DataContext: CardViewModel } => true,
        _ => false
    };

    private void OfferTaskForDroppedFiles(MainViewModel viewModel, List<(string FilePath, string DisplayName, bool WasSaved)> files)
    {
        BringToFront(); // the program the file came from may still be in front
        var question = DroppedFiles.Question(files.Select(f => f.DisplayName).ToList());
        if (Dialogs.Confirm(this, DialogMessage.Ask("Add a Task?", question, "Add Task")))
        {
            OpenAddTaskDialog(viewModel, null, droppedFiles: files);
            return;
        }

        foreach (var file in files.Where(f => f.WasSaved))
        {
            try { if (File.Exists(file.FilePath)) File.Delete(file.FilePath); } catch { /* best effort, as the task window does */ }
        }
    }
}
