using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace KanbanOutlookAddIn;

// The parts of the Add to Kanban button that need no Outlook: names, paths and rules. This file holds no Office or COM
// types, so the app's tests compile it too (tests/KanbanApp.Tests links it in) and can check it without Outlook.
internal static class AddInLogic
{
    // The start-up argument the app takes a hand-over file with (Services/AddTaskRequest.Argument in the app).
    public const string AddTaskArgument = "--add-task-from";

    // Put first on the command line when Ctrl was held: the task starts in the Waiting column (Services/AddTaskRequest in the app).
    public const string WaitingArgument = "--waiting";

    // An email and a meeting request (with its replies and cancellations) can be marked read; an appointment has no read state.
    public static bool HasReadState(int outlookClass) => outlookClass == 43 || (outlookClass >= 53 && outlookClass <= 57);

    // Beside each saved email that can be marked read, a small text file says which email it is: Outlook's own id for
    // the item on the first line and for its mailbox on the second. The app marks the email read with them once the
    // task is saved, if its Settings say so (Services/AddTaskRequest.EmailIdFile and Services/OutlookReadState in the app).
    public const string EmailIdExtension = ".id";

    public static string EmailIdFileFor(string msgPath) => msgPath + EmailIdExtension;

    public static string EmailIdText(string entryId, string? storeId) => entryId + "\n" + (storeId ?? string.Empty);

    // Outlook's ids are hexadecimal text. Anything else is not written, and the email is simply left as it is.
    public static bool IsOutlookId(string? id)
    {
        if (id == null || id.Length == 0 || id.Length > 4096) return false;
        foreach (var c in id)
        {
            if (!Uri.IsHexDigit(c)) return false;
        }
        return true;
    }

    public const string NotInstalledMessage = "Kanban Task Board is not installed, or has not been started since it was installed.";

    // Outlook's OlObjectClass values the button takes: an email, a meeting request (and the replies and cancellations
    // that arrive in the same way), and an appointment. Anything else in a selection is skipped.
    private static readonly int[] AcceptedClasses = { 43, 53, 54, 55, 56, 57, 26 };

    public static bool IsAcceptedItemClass(int outlookClass) => Array.IndexOf(AcceptedClasses, outlookClass) >= 0;

    // This build's own folder under %TEMP% where the copies are handed over (Services/AddTaskRequest.HandOverFolder in the app).
    public static string HandOverFolderName(bool isTest) => isTest ? "Kanban Task Board (Test) Outlook" : "Kanban Task Board Outlook";

    // The link type the app registers (Services/TaskLinks.Scheme), whose registration tells where the app is.
    public static string LinkSchemeFor(bool isTest) => isTest ? "kanbantask-test" : "kanbantask";

    // A folder made for one click, so two clicks never meet: the time, then a few random letters.
    public static string BatchFolderName(DateTime now, string unique) => now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + unique;

    // A hand-over folder the app never collected: older than a day, so the next click tidies it away.
    public static bool IsStale(DateTime createdUtc, DateTime nowUtc) => nowUtc - createdUtc > TimeSpan.FromHours(24);

    // How long the file name may be. A Windows path stops at 260 characters, so the longest subject has to leave room for
    // the folder, the ".msg" and a " (12)" that tells two emails with the same subject apart.
    public static int MaxNameLength(string folder) => Math.Max(16, Math.Min(80, 245 - folder.Length - 1 - 4 - 5));

    // A subject made safe to use as a file name: characters Windows does not allow become "_", runs of spaces become one,
    // no space or full stop at either end (Windows drops them), cut to maxLength, never one of Windows' reserved device names.
    // A subject with nothing usable in it becomes "Email".
    public static string SafeFileName(string? subject, int maxLength)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var text = new StringBuilder();
        var lastWasSpace = false;
        foreach (var c in subject ?? string.Empty)
        {
            if (char.IsWhiteSpace(c))
            {
                if (!lastWasSpace) text.Append(' ');
                lastWasSpace = true;
                continue;
            }

            lastWasSpace = false;
            text.Append(Array.IndexOf(invalid, c) >= 0 ? '_' : c);
        }

        var name = Tidy(text.ToString());
        if (name.Length > maxLength)
        {
            name = name.Substring(0, maxLength);
            if (name.Length > 0 && char.IsHighSurrogate(name[name.Length - 1])) name = name.Substring(0, name.Length - 1); // not half of an emoji
            name = Tidy(name);
        }

        if (name.Length == 0) name = "Email";
        return IsReservedDeviceName(name) ? "_" + name : name;
    }

    private static string Tidy(string name) => name.Trim(' ', '.');

    // CON.msg is as unusable as CON: Windows looks at the part before the first full stop.
    private static bool IsReservedDeviceName(string name)
    {
        var dot = name.IndexOf('.');
        var stem = (dot < 0 ? name : name.Substring(0, dot)).TrimEnd(' ').ToUpperInvariant();
        if (stem == "CON" || stem == "PRN" || stem == "AUX" || stem == "NUL") return true;
        return stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal)) && stem[3] >= '1' && stem[3] <= '9';
    }

    // "Quote.msg", then "Quote (2).msg", "Quote (3).msg" for emails with the same subject.
    public static string UniqueFileName(string baseName, string extension, Func<string, bool> alreadyUsed)
    {
        var candidate = baseName + extension;
        for (var number = 2; alreadyUsed(candidate); number++) candidate = baseName + " (" + number.ToString(CultureInfo.InvariantCulture) + ")" + extension;
        return candidate;
    }

    // The program's path from the command Windows runs for a task link: "C:\...\KanbanApp.exe" "%1", or the same
    // without quotes. Null when no .exe is named.
    public static string? ExePathFromCommand(string? command)
    {
        var text = (command ?? string.Empty).Trim();
        if (text.Length == 0) return null;

        string path;
        if (text[0] == '"')
        {
            var close = text.IndexOf('"', 1);
            if (close < 0) return null;
            path = text.Substring(1, close - 1);
        }
        else
        {
            var exe = text.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (exe < 0) return null;
            path = text.Substring(0, exe + 4);
        }

        path = path.Trim();
        return path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? path : null;
    }

    // One start for every email: the program takes any number of these, so it is started once rather than once per
    // email, and a second copy never races the first while it is still loading. A path never holds a quote, so quoting is all it needs.
    public static string BuildArguments(IEnumerable<string> paths, bool waiting = false) =>
        (waiting ? WaitingArgument + " " : string.Empty) + string.Join(" ", paths.Select(path => AddTaskArgument + " \"" + path + "\""));
}
