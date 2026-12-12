namespace KanbanApp.Services;

/// <summary>
/// What registering the task link type (TaskLinks) and the emailed task file type (TaskFileType) with
/// Windows have in common: the command Windows runs to open one, and writing the registration only when
/// the registry does not already hold this exe's command. Each caller keeps its own registry keys, its own
/// swappable read and write (so the tests never touch the real registry) and its own reason for ignoring
/// a failure.
/// </summary>
internal static class ShellRegistration
{
    /// <summary>What Windows runs for a link or a double-clicked file: this exe, with the link or path as its one argument.</summary>
    public static string CommandFor(string exePath) => $"\"{exePath}\" \"%1\"";

    /// <summary>
    /// Writes the registration when the stored command is not this exe's. Run each time the app starts, so a
    /// reinstall or a move to another folder puts it right by itself, while an unchanged one costs a single
    /// read. The match ignores case, as Windows paths do. May throw: the callers decide what a failure means.
    /// </summary>
    public static void RegisterIfChanged(Func<string?> readCommand, Action<string, string> writeRegistration)
    {
        var exe = Environment.ProcessPath;
        if (string.IsNullOrEmpty(exe)) return;

        var command = CommandFor(exe);
        if (string.Equals(readCommand(), command, StringComparison.OrdinalIgnoreCase)) return;
        writeRegistration(exe, command);
    }

    /// <summary>
    /// For the tests: a registry that is only a variable, empty at first. <paramref name="stored"/> reads it back,
    /// and keeps reading this variable even when the caller later swaps its read for another.
    /// </summary>
    public static void InMemory(out Func<string?> read, out Action<string, string> write, out Func<string?> stored)
    {
        string? command = null;
        read = () => command;
        write = (_, written) => command = written;
        stored = () => command;
    }
}
