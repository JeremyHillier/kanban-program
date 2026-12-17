using System.Globalization;
using System.Reflection;

namespace KanbanApp.Services;

// The task file records the newest "file format" that has ever saved it, so an older copy of the
// app can tell it is looking at a file a newer copy has used - an old app doesn't know about newer
// fields (Start date, Waiting On, ...) and can lose them on the tasks it edits.
//
// CurrentFileFormat goes up by one whenever what is stored changes shape: a new table, a new
// column, or a new meaning for an old one. It is NOT the app version - most releases don't touch
// the file, and warning about those would only teach people to ignore the warning.
// FileFormatTests fails when the tables change without this number changing.
public partial class DatabaseService
{
    // 1: first stamped format (0.102.0). 2: CardPeople - a task can have several people (0.103.0).
    // 3: Cards.RecurrencesLeft - a recurring task can stop after a number of times (0.111.0).
    // 4: the priority list can be changed, so a task's priority can be a name older copies don't
    //    offer - they would put it back to Normal on any task they edit (0.119.0).
    // 5: Cards.ShareId - a task shared by email keeps one identity, so importing it again updates
    //    it (0.127.0). Older copies leave the ID alone, but would import a returned task as a second
    //    copy, so the file is only stamped 5 once a task in it has an ID (RaiseFileFormat).
    // 6: "Days of each month" repeating (0.137.0) - a new meaning for Cards.RecurrencePattern that
    //    older copies would repeat daily for ever, so the file is only stamped 6 once such a task is
    //    saved (DayRangeFileFormat). No table changed.
    // 7: a task's link can be a file or folder (0.138.0) - older copies refuse to save such a link, so
    //    the file is only stamped 7 once one is saved (PathLinkFileFormat). No table changed.
    // 8: SharedTasks - who sent a shared task, and what it looked like when last exchanged, so a returned
    //    copy can be told from a clash (0.139.0). A new table older copies ignore, stamped on first write.
    // 9: Goals.TargetDate (0.148.0) - older copies ignore the column but would lose it if they rewrote the
    //    list, so the file is only stamped 9 once a target date has been set (GoalTargetFileFormat).
    // 10: GoalMilestones (0.150.0) - a goal's dated milestones, in a table older copies ignore; stamped on the
    //     first milestone saved (GoalMilestoneFileFormat).
    // 11: Goals.StartDate (0.151.0) - older copies ignore the column; stamped when a start date is first set (GoalStartFileFormat).
    // 12: Projects.StartDate / TargetDate and ProjectMilestones (0.153.0) - stamped when one is first saved (ProjectPlanFileFormat).
    // 13: "Every 2 years" repeating (0.157.0) - a new meaning for Cards.RecurrencePattern that older copies
    //     would repeat daily for ever, so the file is only stamped 13 once such a task is saved
    //     (RecurrenceIntervalFileFormat). No table changed.
    // 14: CardRichNotes (0.158.0) - the formatting of a task's Notes beside the plain text; stamped when formatting is first saved (RichNotesFileFormat).
    // 16: Cards.Color (0.163.0) - a card's background colour; older copies ignore the column, so the file is stamped
    //     only when a colour is first set (CardColorFileFormat).
    // 15: Goals.CompletedDate (0.160.0) - older copies ignore the column and would offer a complete goal again; stamped when a goal is first marked complete (GoalCompleteFileFormat).
    // 18: CardHistory.Computer (0.166.0) - which PC made each change, for the task history. Older copies add rows without it
    //     and read the rest as before, so the file is never stamped 18 and no older copy warns.
    // 19: Cards.CustomValues and the CustomFields setting (0.171.0) - what a task holds in the custom fields the user defined. Older
    //     copies ignore the column and the setting, and would show none of it, so the file is only stamped 19 once a field is
    //     defined or a task holds a value (CustomFieldsFileFormat).
    // 20: Cards.NeedsReview (0.172.0) - a Quick Add task not yet reviewed. Older copies ignore the column and lose nothing, so the
    //     file is never stamped 20 and no older copy warns.
    // 21: Cards.SubTasksPickOne (0.174.0) - a task whose sub-tasks are choices, one of them picked. Older copies ignore the column and
    //     would show the choices as a checklist, so the file is only stamped 21 once a task is set to pick one (PickOneFileFormat).
    // 22: Cards.NextActions (0.186.0) - what to do next on a task. Older copies ignore the column and would not show it, so the file is
    //     only stamped 22 once a task has some (NextActionsFileFormat).
    // The newest format this copy of the app understands.
    public const int CurrentFileFormat = 22;

    public const int DayRangeFileFormat = 6;
    public const int PathLinkFileFormat = 7;
    public const int GoalTargetFileFormat = 9;
    public const int GoalMilestoneFileFormat = 10;
    public const int GoalStartFileFormat = 11;
    public const int ProjectPlanFileFormat = 12;
    public const int RichNotesFileFormat = 14;
    public const int GoalCompleteFileFormat = 15;
    public const int CardColorFileFormat = 16;
    public const int RelationshipFileFormat = 17;
    public const int CustomFieldsFileFormat = 19;
    public const int PickOneFileFormat = 21;
    public const int NextActionsFileFormat = 22;
    public const int RecurrenceIntervalFileFormat = 13;

    // What every file is raised to just by being opened. Formats 4 to 8 only matter once their
    // feature is used: a file whose priorities are still the standard four, and with no shared
    // task, is no different from a format 3 file. So 4 is stamped when the priority list is first
    // changed and 5 when a task first gets a share ID (RaiseFileFormat). That keeps older copies
    // from warning about files they can still handle perfectly well.
    public const int FormatStampedOnOpen = 3;

    private const string FileFormatKey = "FileFormat";
    private const string FileFormatAppVersionKey = "FileFormatAppVersion";
    private const string LastOpenedByVersionKey = "LastOpenedByVersion";
    // The file's own identity, made the first time it is opened: how the app tells a file moved or copied to
    // another computer (the same file) from a duplicate made as a separate board (a new one, see AssignNewFileId).
    public const string FileIdKey = "FileId";

    public string FileId => GetSetting(FileIdKey) ?? string.Empty;

    internal static string RunningAppVersion => Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "unknown";

    // The format the file claimed when this session opened it; 0 for a file from before the stamp.
    public int FileFormatAtOpen { get; private set; }

    // True when a newer copy of the app, one that stores things this copy doesn't know about, has
    // used this file.
    public bool IsFromNewerApp => FileFormatAtOpen > CurrentFileFormat;

    // The app version that raised the file to its format - what to tell the user to update to.
    public string? NewerAppVersion => IsFromNewerApp ? GetSetting(FileFormatAppVersionKey) : null;

    // The stamp only ever goes up: an older app opening a newer file must leave the higher number
    // in place, or the warning would show once and never again.
    private void StampFile()
    {
        FileFormatAtOpen = int.TryParse(GetSetting(FileFormatKey), NumberStyles.None, CultureInfo.InvariantCulture, out var stored) ? stored : 0;

        if (FileFormatAtOpen < FormatStampedOnOpen)
        {
            SetSetting(FileFormatKey, FormatStampedOnOpen.ToString(CultureInfo.InvariantCulture));
            SetSetting(FileFormatAppVersionKey, RunningAppVersion);
        }

        if (GetSetting(LastOpenedByVersionKey) != RunningAppVersion) SetSetting(LastOpenedByVersionKey, RunningAppVersion);
        if (string.IsNullOrEmpty(GetSetting(FileIdKey))) AssignNewFileId();
    }

    public void AssignNewFileId() => SetSetting(FileIdKey, Guid.NewGuid().ToString("N"));

    // For a format that only applies once a feature is used (see FormatStampedOnOpen): raises the
    // stamp to it, if it isn't there already. Like StampFile, it never lowers the stamp.
    public void RaiseFileFormat(int format)
    {
        var stored = int.TryParse(GetSetting(FileFormatKey), NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : 0;
        if (stored >= format) return;

        SetSetting(FileFormatKey, format.ToString(CultureInfo.InvariantCulture));
        SetSetting(FileFormatAppVersionKey, RunningAppVersion);
    }
}
