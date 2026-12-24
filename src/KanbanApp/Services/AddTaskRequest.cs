using System.IO;

namespace KanbanApp.Services;

// A task started from the "Add to Kanban" button in classic Outlook. The Outlook add-in saves a copy of each
// selected email in this build's hand-over folder (in the user's temp folder) and starts this app with
// "--add-task-from <path>" for them; if the app is already open, the second copy hands each path to it.
// A path is only ever taken when it is a .msg file that exists inside the hand-over folder. Anything else is
// ignored, as a malformed task link is, and nothing in it is ever run. The files are copied into the
// attachments folder and the hand-over copies are deleted straight away.
//
// Beside an email that can be marked read, the add-in leaves a small text file with Outlook's ids for it
// (EmailIdFile). They are read here, checked to be ids and nothing else, and used once the task is saved to mark
// the email read, if Settings say so (Services/OutlookReadState).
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

    // The file the add-in leaves beside a saved email to say which email it is (AddInLogic.EmailIdFileFor in the add-in).
    internal const string EmailIdExtension = ".id";

    internal static string EmailIdFile(string msgPath) => msgPath + EmailIdExtension;

    // Which email a hand-over file is a copy of, from the file beside it; null when there is none, or it does not hold
    // Outlook ids (hexadecimal text) and nothing else.
    internal static OutlookEmailId? ReadEmailId(string msgPath)
    {
        try
        {
            var file = new FileInfo(EmailIdFile(msgPath));
            if (!file.Exists || file.Length > 16384) return null;

            var lines = File.ReadAllLines(file.FullName);
            var entryId = lines.Length > 0 ? lines[0].Trim() : string.Empty;
            var storeId = lines.Length > 1 ? lines[1].Trim() : string.Empty;
            if (!OutlookEmailId.IsId(entryId) || (storeId.Length > 0 && !OutlookEmailId.IsId(storeId))) return null;
            return new OutlookEmailId(entryId, storeId.Length > 0 ? storeId : null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or System.Security.SecurityException)
        {
            return null;
        }
    }

    // Copies each hand-over file into the attachments folder and deletes the hand-over copy, whether or not the copy worked.
    // The result is shaped like a drop's, so the New Task window takes it the same way and, if it is cancelled, removes the
    // copies again. failed counts the paths that were not acceptable or could not be copied. emailIds, when given, takes
    // which emails the copied files are, for marking them read once the task is saved.
    public static List<(string FilePath, string DisplayName, bool WasSaved)> TakeIn(IEnumerable<string> paths, string attachmentsDir, out int failed, List<OutlookEmailId>? emailIds = null)
        => TakeIn(paths, attachmentsDir, HandOverFolder, out failed, emailIds);

    internal static List<(string FilePath, string DisplayName, bool WasSaved)> TakeIn(IEnumerable<string> paths, string attachmentsDir, string handOverFolder, out int failed, List<OutlookEmailId>? emailIds = null)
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
                if (emailIds is not null && ReadEmailId(accepted) is { } emailId) emailIds.Add(emailId);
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

    // The file, the note of which email it is, and the folder the add-in made for this click once nothing is left in it.
    // Best effort, as the task window's own clean-up.
    private static void Remove(string path, string handOverFolder)
    {
        try
        {
            File.Delete(path);
            File.Delete(EmailIdFile(path));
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
