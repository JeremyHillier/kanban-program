using System.Windows;
using System.Windows.Interop;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp;

// A link to a task (Services/TaskLinks), clicked in an Outlook event or an email, arrives here: from
// the copy of the app Windows just started (if none was running) or, if the app is already open, from
// that second copy as a WM_COPYDATA message, after which the second copy exits. Either way the board
// shows the task - its filters cleared if they were hiding it - highlights it and opens it. A link to a
// task that has since been archived or deleted says so instead.
public partial class MainWindow
{
    private void InitializeTaskLinkReceiver()
    {
        SourceInitialized += (_, _) =>
        {
            var source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
            source?.AddHook(TaskLinkHook);
            Closed += (_, _) => source?.RemoveHook(TaskLinkHook);
        };
    }

    private IntPtr TaskLinkHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg != TaskLinkMessage.WmCopyData || !TaskLinkMessage.TryRead(lParam, out var text)) return IntPtr.Zero;
        if (!TakesFromOutside(text)) return IntPtr.Zero; // not taken: the sending copy tries the next open copy

        handled = true;

        // Not inside the message: the sender is waiting on it, and opening a window can take a while.
        Dispatcher.BeginInvoke(() => OpenFromOutside(text));
        return (IntPtr)1; // tells the sending copy the link was taken, so it can exit
    }

    // What this build takes from another copy: an email that the Add to Kanban button saved for this build, an emailed
    // task file, or a link for this build. Anything else is answered "not taken", so the sender tries the next open copy:
    // a Test and a Production copy can be open together.
    internal static bool TakesFromOutside(string? text) => TakesFromOutside(text, AddTaskRequest.HandOverFolder);

    internal static bool TakesFromOutside(string? text, string handOverFolder) =>
        AddTaskRequest.TryReadMessage(text, out var path, out _)
            ? AddTaskRequest.Accept(path, handOverFolder) is not null
            : TaskFileType.IsOpenableFile(text) || TaskLinks.IsLink(text);

    // What reaches the board from outside: a task link, the path of an emailed task file that was opened, or an email
    // that Outlook's Add to Kanban button saved (Services/AddTaskRequest).
    internal void OpenFromOutside(string? text)
    {
        if (AddTaskRequest.TryReadMessage(text, out var emailPath, out var waiting)) QueueAddTaskFromOutlook(emailPath, waiting);
        else if (TaskFileType.IsOpenableFile(text)) OpenTaskFile(text!.Trim().Trim('"'));
        else OpenTaskLink(text);
    }

    // An emailed task file: the same import as dropping its Excel twin on Import Tasks, so the question, the
    // clash prompts and the review screen all follow. Never while a task is open for editing - the import
    // screen would stack on top of that work.
    private void OpenTaskFile(string path)
    {
        if (DataContext is not MainViewModel viewModel) return;

        BringToFront();
        if (HasTaskWorkOpen() || !IsEnabled)
        {
            Dialogs.Tell(this, "Finish What You Are Doing First",
                "A task file was opened, but a task is open for editing, so it was not imported.\n\nSave or cancel that task, then open the file from the email again.", DialogTone.Info);
            return;
        }

        var dialog = new ImportTasksWindow(viewModel) { Owner = this };
        dialog.Loaded += (_, _) => dialog.Dispatcher.BeginInvoke(() => dialog.ImportTaskFile(path));
        dialog.ShowDialog();
    }

    // Shows the task a link names. Anything that is not a link for this build is ignored.
    internal void OpenTaskLink(string? link)
    {
        if (DataContext is not MainViewModel viewModel || !TaskLinks.TryParse(link, out var shareId, out var fileId)) return;

        BringToFront();

        // A link made in another task file - most often in a shared task sent back by someone else, whose copy of the
        // app linked to their own file. A shared task keeps its Task ID on every board, so this file's copy of it, if
        // there is one, is the task the link means.
        var fromAnotherFile = !string.Equals(fileId, viewModel.TaskFileId, StringComparison.OrdinalIgnoreCase);

        var found = viewModel.FindTask(shareId);
        if (found is null)
        {
            if (fromAnotherFile)
            {
                Dialogs.Tell(this, "Different Task File",
                    "That link is to a task in another task file, and this task file has no copy of it.\n\n" +
                    "To bring in a task someone has sent you, double-click the .kanbantask file attached to their email.\n\n" +
                    "If the task is in another of your task files, open that file and click the link again.", DialogTone.Warning);
            }
            else
            {
                Dialogs.Tell(this, "Task Not Found",
                    "That task is not in this task file.\n\nIt may have been deleted for good.", DialogTone.Warning);
            }
            return;
        }

        if (!found.IsOnBoard)
        {
            var what = found.IsDeleted ? "deleted" : "archived";
            var when = found.PutAwayAt is { } at ? $" on {at:MMM d, yyyy}" : string.Empty;
            Dialogs.Tell(this, found.IsDeleted ? "Task Deleted" : "Task Archived",
                $"\"{found.Title}\" was {what}{when}.\n\n" +
                (found.IsDeleted ? "Open Deleted Tasks to bring it back." : "Open Archived Tasks to bring it back."), DialogTone.Info);
            return;
        }

        var card = viewModel.FindSharedCard(shareId);
        if (card is null) return;

        // Filters that would hide it are cleared, so the task can be seen where it sits.
        if (!card.IsVisible) viewModel.ClearFilters();
        viewModel.ClearCardSelection();
        card.IsSelected = true;

        // The link only opens this board's copy: someone else's changes come in through the Excel file on their email.
        if (fromAnotherFile) ShowStatusMessage("Opened your copy of the task. To take in changes someone sent, open the .kanbantask file attached to their email");
        EditCard(card, viewModel);
    }

    // Up from the taskbar or behind other windows; a window the user minimised comes back as it was.
    private void BringToFront()
    {
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        Topmost = true; // the flip brings it to the front once without pinning it there
        Topmost = false;
        Focus();
    }
}
