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

    // An emailed task file, or an export package (TaskPackage): both open the import when double-clicked.
    public static bool IsOpenableFile(string? path) => IsTaskFile(path) || TaskPackage.IsPackage(path);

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

    internal static string CommandFor(string exePath) => ShellRegistration.CommandFor(exePath);

    // An export package (TaskPackage, .kanbanexport) is registered alongside, and opens the same import.
    private static string ExportProgId => AppChannel.IsTest ? "KanbanTaskBoard.Export.Test" : "KanbanTaskBoard.Export";

    // The export type is the newer of the two, so a PC that has only the task file type registered writes both again.
    internal static Func<string?> ReadCommand = () =>
        Registry.CurrentUser.OpenSubKey($@"Software\Classes\{ExportProgId}\shell\open\command")?.GetValue(null) as string;

    internal static Action<string, string> WriteRegistration = (exePath, command) =>
    {
        WriteType(Extension, ProgId, $"{AppChannel.DisplayName} task", exePath, command);
        WriteType(TaskPackage.Extension, ExportProgId, $"{AppChannel.DisplayName} export", exePath, command);
    };

    private static void WriteType(string extension, string progId, string description, string exePath, string command)
    {
        using (var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{extension}")) key.SetValue(null, progId);
        using (var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{progId}")) key.SetValue(null, description);
        using (var icon = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{progId}\DefaultIcon")) icon.SetValue(null, $"\"{exePath}\",0");
        using (var open = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{progId}\shell\open\command")) open.SetValue(null, command);
    }

    // Never throws: a file that does not open the app is not worth a crash.
    public static void Register()
    {
        try
        {
            ShellRegistration.RegisterIfChanged(ReadCommand, WriteRegistration);
        }
        catch
        {
            // Registry locked down by policy: the attachment can still be dropped on Import Tasks.
        }
    }

    // For the tests: a registry that is only a variable.
    internal static void UseInMemoryRegistry(out Func<string?> stored) =>
        ShellRegistration.InMemory(out ReadCommand, out WriteRegistration, out stored);
}
