namespace KanbanApp.Services;

// The emails of Add to Kanban clicks that arrive within a moment of each other, gathered into one task
// (MainWindow.OutlookAddTask). The first click decides whether the task starts in Waiting: a Ctrl+click and a
// plain click that land together make one task, as the first one asked.
internal sealed class AddTaskGathering
{
    private readonly List<string> _paths = [];

    public bool Waiting { get; private set; }

    public void Add(string path, bool waiting)
    {
        if (_paths.Count == 0) Waiting = waiting;
        if (!_paths.Contains(path, StringComparer.OrdinalIgnoreCase)) _paths.Add(path);
    }

    // Everything gathered so far, and a fresh start for the next click.
    public (List<string> Paths, bool Waiting) Take()
    {
        var taken = (_paths.ToList(), Waiting);
        _paths.Clear();
        Waiting = false;
        return taken;
    }
}
