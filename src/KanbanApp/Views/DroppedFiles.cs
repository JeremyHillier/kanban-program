using System.IO;
using KanbanApp.Services;

namespace KanbanApp.Views;

// Files dropped on the board outside a card (MainWindow.FileDrop): the question asked first, and the name the new task
// starts with.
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

    // An email's subject without its RE: and FW: prefixes; any other file, or an email with no subject, gives its name
    // without the extension.
    public static string TaskName(string filePath, string displayName)
    {
        if (OutlookDragDropHelper.IsOutlookMessageFile(filePath) && OutlookDragDropHelper.ReadMsgSubject(filePath) is { } subject)
        {
            var name = WithoutReplyPrefixes(subject);
            if (name.Length > 0) return name;
        }
        return Path.GetFileNameWithoutExtension(displayName).Trim();
    }

    private static readonly string[] ReplyPrefixes = ["RE:", "FW:", "FWD:"];

    public static string WithoutReplyPrefixes(string subject)
    {
        var name = subject.Trim();
        while (ReplyPrefixes.FirstOrDefault(p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase)) is { } prefix)
        {
            name = name[prefix.Length..].TrimStart();
        }
        return name;
    }
}
