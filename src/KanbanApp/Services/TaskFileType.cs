using System.IO;
using Microsoft.Win32;

namespace KanbanApp.Services;

// The task file that travels with an emailed task: the same Excel workbook as the .xlsx beside it, under
// a name of its own so that double-clicking it in the email starts this app (or the open copy) and runs
// the ordinary import, with its confirmation, clash questions and review screen. Nothing is ever imported
// silently, and the file is only read as a workbook - it is never run.
//
// Registered for the signed-in user (no administrator rights) each time the app starts, like task links.
public static class TaskFileType
{
    // The Test build has its own, so the two never open each other's files.
    public static string Extension => AppChannel.IsTest ? ".kanbantask-test" : ".kanbantask";

    private static string ProgId => AppChannel.IsTest ? "KanbanTaskBoard.Task.Test" : "KanbanTaskBoard.Task";

    // Whether a start-up argument or a forwarded path is one of this build's task files that exists.
    public static bool IsTaskFile(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        var cleaned = path.Trim().Trim('"');
        return cleaned.EndsWith(Extension, StringComparison.OrdinalIgnoreCase) && File.Exists(cleaned);
    }

    // The task file that goes with an Excel file: the same folder and name, this extension.
    public static string CompanionOf(string xlsxPath) => Path.ChangeExtension(xlsxPath, Extension);

    // Reads the workbook through a copy with the .xlsx name, because the file may sit in Outlook's own
    // temporary folder, and the reader looks at the extension. The caller deletes the copy.
    public static string CopyAsWorkbook(string taskFilePath, string folder)
    {
        Directory.CreateDirectory(folder);
        var copy = Path.Combine(folder, Path.GetFileNameWithoutExtension(taskFilePath.Trim('"')) + ".xlsx");
        File.Copy(taskFilePath.Trim('"'), copy, overwrite: true);
        return copy;
    }

    // --- Registering the file type with Windows ---------------------------------------------------

    internal static string CommandFor(string exePath) => $"\"{exePath}\" \"%1\"";

    internal static Func<string?> ReadCommand = () =>
        Registry.CurrentUser.OpenSubKey($@"Software\Classes\{ProgId}\shell\open\command")?.GetValue(null) as string;

    internal static Action<string, string> WriteRegistration = (exePath, command) =>
    {
        using (var extension = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{Extension}")) extension.SetValue(null, ProgId);
        using (var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ProgId}")) key.SetValue(null, $"{AppChannel.DisplayName} task");
        using (var icon = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ProgId}\DefaultIcon")) icon.SetValue(null, $"\"{exePath}\",0");
        using (var open = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ProgId}\shell\open\command")) open.SetValue(null, command);
    };

    // Never throws: a file that does not open the app is not worth a crash.
    public static void Register()
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe)) return;

            var command = CommandFor(exe);
            if (string.Equals(ReadCommand(), command, StringComparison.OrdinalIgnoreCase)) return;
            WriteRegistration(exe, command);
        }
        catch
        {
            // Registry locked down by policy: the attachment can still be dropped on Import Tasks.
        }
    }

    // For the tests: a registry that is only a variable.
    internal static void UseInMemoryRegistry(out Func<string?> stored)
    {
        string? command = null;
        ReadCommand = () => command;
        WriteRegistration = (_, written) => command = written;
        stored = () => command;
    }
}
