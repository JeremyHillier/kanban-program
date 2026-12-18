using System.Text.RegularExpressions;

namespace KanbanApp.Models;

// A task's title is one line. Tasks written before that rule may still hold line breaks: they are shown on one line, and
// kept as they are unless the words themselves are changed.
public static partial class TaskTitle
{
    [GeneratedRegex(@"\s*[\r\n]+\s*")]
    private static partial Regex LineBreaks();

    // Line breaks, and the spaces around them, become one space.
    public static string OneLine(string? text) => LineBreaks().Replace(text ?? string.Empty, " ").Trim();

    // What to save: an older title with line breaks stays as it was when only its line breaks would change.
    public static string Keep(string typed, string? existing) =>
        existing is not null && OneLine(existing) == typed ? existing : typed;
}
