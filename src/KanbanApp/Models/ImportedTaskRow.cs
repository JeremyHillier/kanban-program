namespace KanbanApp.Models;

// One task as an Excel row: the import template, a customer's own spreadsheet, or the one-task file
// attached to an email. Everything but Title is optional.
public class ImportedTaskRow
{
    public required string Title { get; init; }
    public string? Category { get; init; }
    public string? Priority { get; init; }
    public string? Project { get; init; }
    public string? Goal { get; init; }
    public DateTime? DueDate { get; init; }
    public string? DueTime { get; init; }            // "HH:mm", like the task stores it
    public DateTime? StartDate { get; init; }
    public string? WaitingOn { get; init; }
    public string? Who { get; init; }                // several people separated by semicolons; the first is the lead
    public string? RecurrencePattern { get; init; }  // one of RecurrencePatterns.All, or null for a one-off task
    public int? RecurrenceCount { get; init; }       // times it still happens counting this one; null = no end
    public string? Flags { get; init; }              // separated by semicolons
    public string? WebsiteUrl { get; init; }
    public string? Notes { get; init; }
    public string? NextActions { get; init; }        // null when the file has no such column, which leaves a task's own as they are
    public List<(string Title, bool IsDone)> SubTasks { get; init; } = [];
    public bool SubTasksPickOne { get; init; } // the sub-tasks are choices: in the cell, "( )" and "(x)" rather than "[x]"
    // The task's permanent ID when it came from the app (see CardItem.ShareId): importing a task
    // already on the board updates it instead of adding a second copy.
    public string? ShareId { get; init; }
    // Who sent it (their Your Details), so it can be sent back; only a task that arrives new records them.
    public string? SenderName { get; init; }
    public string? SenderEmail { get; init; }
    // The values in the custom fields, by the field's name (a file carries names, not slots): empty for a field the task holds nothing in.
    // Null when the file has no custom field columns, which is not the same as clearing them.
    public IReadOnlyDictionary<string, string>? CustomFields { get; init; }
}
