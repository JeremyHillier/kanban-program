using System.Windows.Threading;
using KanbanApp.Services;
using KanbanApp.ViewModels;

namespace KanbanApp;

// The "Add to Kanban" button in classic Outlook (Services/AddTaskRequest): the emails it saved arrive here as paths,
// from this copy's own start-up or from a second copy that handed them over (MainWindow.TaskLinks.OpenFromOutside).
// Paths that arrive within a moment of each other are gathered into one task. The New Task window opens straight away,
// with the emails attached and the task named after the first: the button was clicked on purpose, so there is no
// question first (a drop asks, because a drop can be an accident), and the window can still be cancelled. The task
// already has its name, so the cursor starts in Project. Ctrl+click starts the task in the Waiting column, with Waiting
// On showing; a board without a Waiting column opens as usual. Once the task is saved the emails are marked read in
// Outlook, if Settings say so (Services/OutlookReadState): a cancelled or refused task leaves them unread.
public partial class MainWindow
{
    private readonly AddTaskGathering _outlookGathering = new();
    private DispatcherTimer? _outlookGatherTimer;

    // One more email to add. The task opens once no more have arrived for a moment.
    internal void QueueAddTaskFromOutlook(string? path, bool waiting = false)
    {
        if (AddTaskRequest.Accept(path) is not { } accepted) return;
        _outlookGathering.Add(accepted, waiting);

        _outlookGatherTimer ??= CreateGatherTimer();
        _outlookGatherTimer.Stop();
        _outlookGatherTimer.Start();
    }

    private DispatcherTimer CreateGatherTimer()
    {
        var timer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher) { Interval = AddTaskRequest.GatherTime };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            var (paths, waiting) = _outlookGathering.Take();
            AddTaskFromOutlook(paths, waiting);
        };
        return timer;
    }

    // Never while a task or another window is open: the new window would stack on top of that work. The copies are
    // deleted and the user clicks the button again, as for an emailed task file (OpenTaskFile).
    internal void AddTaskFromOutlook(IReadOnlyList<string> paths, bool waiting = false)
    {
        if (paths.Count == 0) return;
        if (DataContext is not MainViewModel viewModel)
        {
            AddTaskRequest.Discard(paths);
            return;
        }

        BringToFront();
        if (HasTaskWorkOpen() || !IsEnabled)
        {
            AddTaskRequest.Discard(paths);
            Dialogs.Tell(this, "Finish What You Are Doing First",
                "A new task could not be started from Outlook, because a task or another window is open here.\n\nSave or close it, then click Add to Kanban in Outlook again.", DialogTone.Info);
            return;
        }

        var emails = new List<OutlookEmailId>();
        var files = AddTaskRequest.TakeIn(paths, viewModel.AttachmentsDir, out var failed, emails);
        if (files.Count == 0)
        {
            Dialogs.Tell(this, "Could Not Add the Task",
                "The email could not be copied, so no task was started.\n\nCheck that the Attachments folder beside your task file can be written to, then try again.", DialogTone.Error);
            return;
        }
        if (failed > 0)
        {
            Dialogs.Tell(this, "Not Every Email Was Attached",
                $"{failed} of the {paths.Count} emails could not be copied.\n\nThe new task has the others. Add the rest to it yourself, or cancel the task and try again.", DialogTone.Warning);
        }

        var waitingColumn = waiting ? viewModel.WaitingColumn : null;
        var saved = OpenAddTaskDialog(viewModel, waitingColumn, droppedFiles: files, showWaitingOn: waitingColumn is not null);
        OutlookReadState.AfterTaskFromOutlook(saved, viewModel.MarkOutlookEmailsRead, emails);
    }
}
