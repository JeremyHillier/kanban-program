namespace KanbanApp.Views;

// The question asked when files are dropped on the board outside a card (MainWindow.FileDrop).
public static class DroppedFiles
{
    private const int MostNamesListed = 8;

    public static string Question(IReadOnlyList<string> names)
    {
        var listed = string.Join("\n", names.Take(MostNamesListed));
        if (names.Count > MostNamesListed) listed += $"\nand {names.Count - MostNamesListed} more";

        var ask = names.Count == 1 ? "Add a new task with this file attached?" : $"Add a new task with these {names.Count} files attached?";
        return $"{ask}\n\n{listed}\n\nThe New Task window opens next. You can still cancel there.";
    }
}
