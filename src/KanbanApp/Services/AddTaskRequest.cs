using System.IO;

namespace KanbanApp.Services;

// A task started from the "Add to Kanban" button in classic Outlook. The Outlook add-in saves a copy of each
// selected email in this build's hand-over folder (in the user's temp folder) and starts this app with
// "--add-task-from <path>" for them; if the app is already open, the second copy hands each path to it.
// A path is only ever taken when it is a .msg file that exists inside the hand-over folder. Anything else is
// ignored, as a malformed task link is, and nothing in it is ever run. The files are copied into the
// attachments folder and the hand-over copies are deleted straight away.
public static class AddTaskRequest
{
    public const string Argument = "--add-task-from";

    // Given as well when Ctrl was held on the button: the task starts in the Waiting column, with the cursor in Waiting On.
    public const string WaitingArgument = "--waiting";

    // Marks a forwarded path, so MainWindow.OpenFromOutside can tell it from a task link or a task file.
    private const string MessagePrefix = "add-task-from:";
    private const string WaitingMessagePrefix = "add-task-waiting:";

    // How long a second copy waits for the open copy to finish starting before it gives up.
    public static readonly TimeSpan WaitForOpenCopy = TimeSpan.FromSeconds(20);

    // Paths that arrive within this long of each other make one task.
    public static readonly TimeSpan GatherTime = TimeSpan.FromMilliseconds(700);

    // This build's own, so the Test and Production add-ins never hand each other files. The add-in builds the
    // same name (AddInLogic.HandOverFolderName); a test keeps the two in step.
    public static string HandOverFolder =>
        Path.Combine(Path.GetTempPath(), AppChannel.IsTest ? "Kanban Task Board (Test) Outlook" : "Kanban Task Board Outlook");

    // The full path when it is a .msg file that exists inside the hand-over folder; null for anything else.
    public static string? Accept(string? path) => Accept(path, HandOverFolder);

    internal static string? Accept(string? path, string handOverFolder)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        try
        {
            var full = Path.GetFullPath(path.Trim().Trim('"'));
            var root = Path.GetFullPath(handOverFolder).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
            var inside = full.StartsWith(root, StringComparison.OrdinalIgnoreCase);
            return inside && OutlookDragDropHelper.IsOutlookMessageFile(full) && File.Exists(full) ? full : null;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or System.Security.SecurityException)
        {
            return null;
        }
    }

    // The acceptable paths named by "--add-task-from" start-up arguments, in order, each once.
    public static List<string> FromArguments(IReadOnlyList<string> args) => FromArguments(args, HandOverFolder);

    internal static List<string> FromArguments(IReadOnlyList<string> args, string handOverFolder)
    {
        var paths = new List<string>();
        for (var i = 0; i + 1 < args.Count; i++)
        {
            if (!string.Equals(args[i], Argument, StringComparison.OrdinalIgnoreCase)) continue;
            i++;
            if (Accept(args[i], handOverFolder) is { } path && !paths.Contains(path, StringComparer.OrdinalIgnoreCase)) paths.Add(path);
        }
        return paths;
    }

    // True when the add-in asked for the task to start in Waiting.
    public static bool WaitingFromArguments(IReadOnlyList<string> args) =>
        args.Any(arg => string.Equals(arg, WaitingArgument, StringComparison.OrdinalIgnoreCase));

    // What a second copy sends the open one for each path, saying whether the task starts in Waiting.
    public static string Message(string path, bool waiting = false) => (waiting ? WaitingMessagePrefix : MessagePrefix) + path;

    // True when forwarded text is one of these (whatever the path after it turns out to be: it is checked again on arrival).
    public static bool TryReadMessage(string? text, out string path) => TryReadMessage(text, out path, out _);

    public static bool TryReadMessage(string? text, out string path, out bool waiting)
    {
        path = string.Empty;
        waiting = text is not null && text.StartsWith(WaitingMessagePrefix, StringComparison.Ordinal);
        var prefix = waiting ? WaitingMessagePrefix : MessagePrefix;
        if (text is null || !text.StartsWith(prefix, StringComparison.Ordinal)) return false;

        path = text[prefix.Length..];
        return true;
    }

    // Copies each hand-over file into the attachments folder and deletes the hand-over copy, whether or not the copy worked.
    // The result is shaped like a drop's, so the New Task window takes it the same way and, if it is cancelled, removes the
    // copies again. failed counts the paths that were not acceptable or could not be copied.
    public static List<(string FilePath, string DisplayName, bool WasSaved)> TakeIn(IEnumerable<string> paths, string attachmentsDir, out int failed)
        => TakeIn(paths, attachmentsDir, HandOverFolder, out failed);

    internal static List<(string FilePath, string DisplayName, bool WasSaved)> TakeIn(IEnumerable<string> paths, string attachmentsDir, string handOverFolder, out int failed)
    {
        var taken = new List<(string FilePath, string DisplayName, bool WasSaved)>();
        failed = 0;
        foreach (var path in paths)
        {
            if (Accept(path, handOverFolder) is not { } accepted)
            {
                failed++;
                continue;
            }

            try
            {
                var copy = OutlookDragDropHelper.CopyFileIntoAttachmentsDir(accepted, attachmentsDir);
                taken.Add((copy, Path.GetFileName(copy), true));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                failed++;
            }
            Remove(accepted, handOverFolder);
        }
        return taken;
    }

    // Deletes hand-over copies that will not be used (the task window could not open, or the copy could not be handed on).
    public static void Discard(IEnumerable<string> paths) => Discard(paths, HandOverFolder);

    internal static void Discard(IEnumerable<string> paths, string handOverFolder)
    {
        foreach (var path in paths)
        {
            if (Accept(path, handOverFolder) is { } accepted) Remove(accepted, handOverFolder);
        }
    }

    // The file, and the folder the add-in made for this click once nothing is left in it. Best effort, as the task window's own clean-up.
    private static void Remove(string path, string handOverFolder)
    {
        try
        {
            File.Delete(path);
            var folder = Path.GetDirectoryName(path);
            var isRoot = folder is not null && string.Equals(Path.GetFullPath(folder).TrimEnd('\\', '/'), Path.GetFullPath(handOverFolder).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
            if (folder is not null && !isRoot && Directory.GetFileSystemEntries(folder).Length == 0) Directory.Delete(folder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Left for the add-in's own tidy-up of old hand-over folders.
        }
    }
}
