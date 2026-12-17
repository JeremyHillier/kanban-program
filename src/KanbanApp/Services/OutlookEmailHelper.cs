using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using KanbanApp.Models;
using KanbanApp.ViewModels;

namespace KanbanApp.Services;

// Composes an email for a card. Classic desktop Outlook is driven through late-bound COM automation
// (no Office interop reference, so building the app doesn't need Outlook) and gets the full treatment:
// the user's own signature and the task's files attached. The new Outlook for Windows, other mail apps,
// and PCs without Outlook have no automation to drive, so they get a mailto: link opened in the default
// email app instead, with the files that can't be attached that way put in a folder to drag in.
// Either way a compose window opens for the user to review - nothing is ever sent automatically.
public static partial class OutlookEmailHelper
{
    // Mail apps and Windows itself cut off, or refuse to open, very long mailto: links.
    internal const int MaxMailtoLength = 2000;

    private static readonly string AttachmentFoldersRoot = Path.Combine(Path.GetTempPath(), "Kanban Task Board Email");

    private static bool _defaultMailAppNoticeShown;

    // recipientEmail is passed explicitly rather than always reading card.WhoEmail: the Add/Edit
    // Task dialog needs to email the currently-selected Who in its combo box, which can be a live,
    // not-yet-saved change that hasn't made it onto the CardViewModel yet.
    public static void ComposeCardEmail(Window owner, CardViewModel card, string recipientEmail, MainViewModel viewModel)
    {
        if (string.IsNullOrWhiteSpace(recipientEmail)) return;

        if (TryComposeInClassicOutlook(owner, card, recipientEmail, viewModel))
        {
            viewModel.RecordCardEmailed(card, recipientEmail, "in Outlook");
            return;
        }
        ComposeInDefaultMailApp(owner, card, recipientEmail.Trim(), viewModel);
    }

    // False only when Outlook couldn't open a compose window at all, so the caller can fall back. A
    // failure after the window is already showing is reported here instead - falling back at that
    // point would open a second, duplicate email.
    private static bool TryComposeInClassicOutlook(Window owner, CardViewModel card, string recipientEmail, MainViewModel viewModel)
    {
        if (OpenClassicOutlookEmail(recipientEmail, EmailSubject(card)) is not { } opened) return false;
        dynamic mailItem = opened;

        try
        {
            string outlookHtml = mailItem.HTMLBody ?? string.Empty;

            var content = BuildHtmlBody(card, StatusOf(card, viewModel), viewModel.TaskLinkFor(card));
            if (!HasVisibleContent(outlookHtml))
            {
                var fallbackSignature = BuildFallbackSignature(viewModel);
                if (fallbackSignature is not null) content += fallbackSignature;
            }

            mailItem.HTMLBody = InsertAfterBodyTag(outlookHtml, content);

            // A folder goes in as a .zip of it.
            foreach (var path in AttachmentPaths.ForSending(card.Attachments.Select(a => a.FilePath), AttachmentPaths.ZipRoot))
            {
                mailItem.Attachments.Add(path);
            }

            AttachImportFile(mailItem, card, viewModel);
        }
        catch (Exception ex)
        {
            Dialogs.Tell(owner, "Email This Task",
                "The email opened, but it could not be filled in completely.\n\nCheck it before sending, and add anything that is missing.",
                DialogTone.Warning, ex.Message);
        }

        return true;
    }

    private static void ComposeInDefaultMailApp(Window owner, CardViewModel card, string recipientEmail, MainViewModel viewModel)
    {
        var attachmentPaths = AttachmentPaths.ForSending(card.Attachments.Select(a => a.FilePath), AttachmentPaths.ZipRoot);

        // Once per run: after the first time the user knows why a folder opens alongside the email.
        if (!_defaultMailAppNoticeShown)
        {
            _defaultMailAppNoticeShown = true;
            var files = attachmentPaths.Count == 0
                ? "this task's Excel file"
                : $"this task's Excel file and its {attachmentPaths.Count} attachment{(attachmentPaths.Count == 1 ? "" : "s")}";
            Dialogs.Tell(owner, "Email This Task",
                "The email will open in your default email app.\n\n" +
                $"Classic Outlook is not available on this PC, so files cannot be attached for you. A folder with {files} opens too: drag them into the email.");
        }

        // Opened before the email so the compose window ends up in front of it.
        try
        {
            var folder = PrepareAttachmentFolder(AttachmentFoldersRoot, card.Title, BuildImportRow(card, viewModel), attachmentPaths, viewModel.ActiveCustomFields);
            Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
        }
        catch
        {
            // The folder is a convenience; the email itself can still go ahead without it.
        }

        var subject = EmailSubject(card);
        var body = BuildPlainTextBody(card, BuildPlainTextSignature(viewModel), StatusOf(card, viewModel), viewModel.TaskLinkFor(card));
        try
        {
            Process.Start(new ProcessStartInfo(BuildMailtoUri(recipientEmail, subject, body)) { UseShellExecute = true });
            viewModel.RecordCardEmailed(card, recipientEmail, "in your email app");
        }
        catch
        {
            try
            {
                Clipboard.SetText($"To: {recipientEmail}\r\nSubject: {subject}\r\n\r\n{body}");
                viewModel.RecordCardEmailed(card, recipientEmail, "copied to the clipboard");
            }
            catch
            {
                // Clipboard busy - the message below still tells them what happened.
            }

            Dialogs.Tell(owner, "Email This Task",
                "The email has been copied to the clipboard.\n\n" +
                $"No email app is set up to open email links on this PC. Paste it into a new message to {recipientEmail}.",
                DialogTone.Warning);
        }
    }

    // A plain email with files attached, for anything that isn't a task (the problem report). Same
    // rules as a task email: classic Outlook attaches the files; otherwise the default mail app opens
    // with the text and a folder holding the files opens alongside it to drag in.
    internal static void ComposeEmailWithFiles(Window? owner, string recipient, string subject, string body,
        IReadOnlyList<string> filePaths, string folderName, string dialogTitle)
    {
        if (TryComposePlainInClassicOutlook(owner, recipient, subject, body, filePaths, dialogTitle)) return;

        var existing = filePaths.Where(File.Exists).ToList();
        if (existing.Count > 0)
        {
            ShowMessage(owner,
                "The email will open in your default email app.\n\n" +
                "Classic Outlook is not available on this PC, so files cannot be attached for you. A folder with them opens too: drag them into the email.",
                dialogTitle, DialogTone.Info);
            try
            {
                var folder = Path.Combine(AttachmentFoldersRoot, SanitizeFileName(folderName));
                if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
                Directory.CreateDirectory(folder);
                foreach (var path in existing) File.Copy(path, Path.Combine(folder, Path.GetFileName(path)));
                Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
            }
            catch
            {
                // The folder is a convenience; the email itself can still go ahead without it.
            }
        }

        try
        {
            Process.Start(new ProcessStartInfo(BuildMailtoUri(recipient, subject, body)) { UseShellExecute = true });
        }
        catch
        {
            try
            {
                Clipboard.SetText($"To: {recipient}\r\nSubject: {subject}\r\n\r\n{body}");
            }
            catch
            {
                // Clipboard busy - the message below still tells them what happened.
            }

            ShowMessage(owner,
                "The email has been copied to the clipboard.\n\n" +
                $"No email app is set up to open email links on this PC. Paste it into a new message{(recipient.Length > 0 ? $" to {recipient}" : string.Empty)}.",
                dialogTitle, DialogTone.Warning);
        }
    }

    private static bool TryComposePlainInClassicOutlook(Window? owner, string recipient, string subject, string body,
        IReadOnlyList<string> filePaths, string dialogTitle)
    {
        if (OpenClassicOutlookEmail(recipient, subject) is not { } opened) return false;
        dynamic mailItem = opened;

        try
        {
            var html = "<div style=\"font-family: Segoe UI, sans-serif; font-size: 11pt;\">" +
                WebUtility.HtmlEncode(body).Replace("\r\n", "\n").Replace("\n", "<br/>") + "</div>";
            mailItem.HTMLBody = InsertAfterBodyTag((string)(mailItem.HTMLBody ?? string.Empty), html);

            foreach (var path in filePaths.Where(File.Exists))
            {
                mailItem.Attachments.Add(path);
            }
        }
        catch (Exception ex)
        {
            ShowMessage(owner, "The email opened, but it could not be filled in completely.\n\nCheck it before sending, and add anything that is missing.",
                dialogTitle, DialogTone.Warning, ex.Message);
        }

        return true;
    }

    // A new classic Outlook email, addressed and on screen, or null when classic Outlook cannot open one (the
    // new Outlook has no COM, or there is no Outlook), so the caller can fall back to the default mail app.
    private static object? OpenClassicOutlookEmail(string to, string subject)
    {
        try
        {
            var outlookType = Type.GetTypeFromProgID("Outlook.Application");
            if (outlookType is null) return null;

            // Outlook enforces single-instance at the OS level, so CreateInstance attaches to an
            // already-running instance rather than launching a duplicate.
            dynamic app = Activator.CreateInstance(outlookType)!;
            dynamic mailItem = app.CreateItem(0); // olMailItem
            mailItem.To = to;
            mailItem.Subject = subject;

            // Display before setting HTMLBody so Outlook inserts the user's own default "new message"
            // signature the way it would for a message composed by hand; reading HTMLBody back then
            // captures it, and our content goes in ahead of it rather than overwriting it.
            mailItem.Display(false);
            return mailItem;
        }
        catch
        {
            return null;
        }
    }

    private static void ShowMessage(Window? owner, string message, string title, DialogTone tone, string? detail = null) =>
        Dialogs.Tell(owner, title, message, tone, detail);

    // The column the task is in, as this board calls it.
    internal static string StatusOf(CardViewModel card, MainViewModel viewModel) =>
        viewModel.Columns.FirstOrDefault(c => c.Id == card.ColumnId)?.DisplayName ?? string.Empty;

    // The task, emailed back to whoever sent it here: the task as it is now, with its status, and the
    // Excel file that updates their copy. Nothing is sent until the user sends it.
    public static void SendBack(Window owner, CardViewModel card, MainViewModel viewModel)
    {
        if (viewModel.SenderOf(card) is not { } sender) return;

        if (ImportService.NormalizeEmail(sender.SenderEmail) is not { } address)
        {
            Dialogs.Tell(owner, "Send Back",
                $"{sender.SenderLabel} did not include an email address with this task.\n\nUse Email Task to send it to them by hand.", DialogTone.Info);
            return;
        }

        ComposeCardEmail(owner, card, address, viewModel);
    }

    internal static string EmailSubject(CardViewModel card) => $"Task: {card.Title}";

    // Several recipients arrive as "a@x.com; b@y.com" (how Outlook wants them). A mailto link
    // wants commas between them instead, each address escaped on its own.
    internal static string JoinRecipients(IEnumerable<string> emails) => string.Join("; ", emails);

    // A long body is shortened to fit, ending in an ellipsis, rather than the link failing to open.
    internal static string BuildMailtoUri(string recipient, string subject, string body)
    {
        var to = string.Join(",", recipient.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(address => Uri.EscapeDataString(address).Replace("%40", "@")));
        string Build(string text) => $"mailto:{to}?subject={Uri.EscapeDataString(subject)}&body={Uri.EscapeDataString(text)}";

        var uri = Build(body);
        var keep = body.Length;
        while (uri.Length > MaxMailtoLength && keep > 0)
        {
            keep = (int)(keep * 0.9);
            if (keep > 0 && char.IsHighSurrogate(body[keep - 1])) keep--;
            uri = Build(body[..keep].TrimEnd() + "\r\n…");
        }

        return uri;
    }

    // Recreated each time, so files from an earlier email of the same task never linger alongside.
    internal static string PrepareAttachmentFolder(string rootDir, string taskTitle, ImportedTaskRow importRow, IEnumerable<string> attachmentPaths, IReadOnlyList<CustomFieldDef>? customFields = null)
    {
        var folder = Path.Combine(rootDir, SanitizeFileName(taskTitle));
        if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        Directory.CreateDirectory(folder);

        ImportService.SaveSingleTaskFile(Path.Combine(folder, ImportFileName(taskTitle)), importRow, customFields);
        MakeTaskFile(Path.Combine(folder, ImportFileName(taskTitle)));

        foreach (var path in attachmentPaths.Where(File.Exists))
        {
            var destination = Path.Combine(folder, Path.GetFileName(path));
            for (var n = 2; File.Exists(destination); n++)
            {
                destination = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(path)} ({n}){Path.GetExtension(path)}");
            }
            File.Copy(path, destination);
        }

        return folder;
    }

    internal static string BuildPlainTextBody(CardViewModel card, string? signature, string? status = null, string? taskLink = null)
    {
        var sb = new StringBuilder();
        sb.Append(card.Title).Append("\r\n\r\n");
        // status: the column the task is in, as this board calls it - what a returned task tells the sender.
        if (!string.IsNullOrWhiteSpace(status)) sb.Append("Status: ").Append(status).Append("\r\n");
        AppendPlainTextDetails(sb, card);

        if (!string.IsNullOrWhiteSpace(taskLink)) sb.Append("\r\nOpen in Kanban Task Board: ").Append(taskLink).Append("\r\n");
        sb.Append("\r\nIf a .kanbantask file is attached, double-click it (or open Kanban Task Board and click Import Tasks) to add this task to your own board.\r\n");

        if (signature is not null) sb.Append("\r\n").Append(signature);
        return sb.ToString().TrimEnd();
    }

    // Everything about the task but its title, one line each - shared with the calendar appointment.
    internal static void AppendPlainTextDetails(StringBuilder sb, CardViewModel card)
    {
        CardTextFormatter.AppendProjectToDue(sb, card);
        if (HasGoal(card)) sb.Append("Goal: ").Append(card.GoalName).Append("\r\n");
        if (card.Flags.Count > 0) sb.Append("Flags: ").Append(string.Join(", ", card.Flags.Select(f => f.Name))).Append("\r\n");
        if (card.People.Count > 0) sb.Append("Assigned to: ").Append(card.WhoName).Append("\r\n");
        if (CardTextFormatter.RepeatsText(card) is { } repeats) sb.Append("Repeats: ").Append(repeats).Append("\r\n");
        if (!string.IsNullOrWhiteSpace(card.WebsiteUrl)) sb.Append("Link: ").Append(card.WebsiteUrl.Trim()).Append("\r\n");
        CardTextFormatter.AppendNotesAndSubTasks(sb, card);
    }

    private static string? BuildPlainTextSignature(MainViewModel viewModel)
    {
        var lines = new[] { viewModel.UserName, viewModel.UserTitle, viewModel.UserEmail, viewModel.UserPhone }
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToList();
        return lines.Count == 0 ? null : string.Join("\r\n", lines);
    }

    // Outlook still returns a full (if empty) HTML document even with no signature configured, so
    // "is there a signature" means "is there any rendered text inside <body>", not "is HTMLBody non-empty".
    private static bool HasVisibleContent(string html)
    {
        var bodyMatch = Regex.Match(html, "<body[^>]*>(.*)</body>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        var bodyInner = bodyMatch.Success ? bodyMatch.Groups[1].Value : html;
        return Regex.Replace(bodyInner, "<[^>]+>", "").Trim().Length > 0;
    }

    private static string InsertAfterBodyTag(string html, string contentHtml)
    {
        if (string.IsNullOrWhiteSpace(html)) return $"<html><body>{contentHtml}</body></html>";

        var bodyTagMatch = Regex.Match(html, "<body[^>]*>", RegexOptions.IgnoreCase);
        if (!bodyTagMatch.Success) return contentHtml + html;

        var insertAt = bodyTagMatch.Index + bodyTagMatch.Length;
        return html.Insert(insertAt, contentHtml);
    }

    // Attaches a one-row Excel file (same headers ImportService.ReadTasks looks for) so the
    // recipient can pull this task straight into their own board via Import Tasks, instead of
    // retyping it from the email body. Written to a temp file and deleted right after attaching -
    // Outlook copies attachment content into the message on Add, so the source no longer needs to
    // exist once that call returns.
    private static void AttachImportFile(dynamic mailItem, CardViewModel card, MainViewModel viewModel)
    {
        var tempPath = Path.Combine(Path.GetTempPath(), ImportFileName(card.Title));
        try
        {
            ImportService.SaveSingleTaskFile(tempPath, BuildImportRow(card, viewModel), viewModel.ActiveCustomFields);
            mailItem.Attachments.Add(tempPath);
            mailItem.Attachments.Add(MakeTaskFile(tempPath));
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
            if (File.Exists(TaskFileType.CompanionOf(tempPath))) File.Delete(TaskFileType.CompanionOf(tempPath));
        }
    }

    internal static ImportedTaskRow BuildImportRow(CardViewModel card, MainViewModel viewModel) => new()
    {
        Title = card.Title,
        // The column's own name (To Do, In Progress, On Hold, Waiting, Done), the same on every board
        // whatever it has been renamed to, so a task returned from another PC lands in the right column. A column
        // the user added has no name that means anything elsewhere, so it goes by its label: a board with a column
        // called that puts the task there, and any other puts it in its first column.
        Category = viewModel.Columns.FirstOrDefault(c => c.Id == card.ColumnId) is { } column ? (column.IsCustom ? column.DisplayName : column.Name) : null,
        Priority = card.Priority,
        Project = card.ProjectName,
        Goal = HasGoal(card) ? card.GoalName : null,
        DueDate = card.DueDate,
        StartDate = card.StartDate,
        WaitingOn = card.WaitingOn,
        Who = card.People.Count == 0 ? null : string.Join("; ", card.People.Select(p => p.Name)), // semicolons: how the import reads several people
        // Given the first time the task is shared, so a copy sent back updates this one.
        ShareId = viewModel.EnsureShareId(card),
        // Who it is from (Settings, Your Details), so the person receiving it can send it back.
        SenderName = string.IsNullOrWhiteSpace(viewModel.UserName) ? null : viewModel.UserName.Trim(),
        SenderEmail = ImportService.NormalizeEmail(viewModel.UserEmail),
        // The rest of the task, so the person who imports it gets all of it, repeating included.
        DueTime = card.DueDate is null ? null : card.DueTime,
        RecurrencePattern = card.IsRecurring ? card.RecurrencePattern : null,
        RecurrenceCount = card.IsRecurring ? card.RecurrencesLeft : null,
        Flags = card.Flags.Count == 0 ? null : string.Join("; ", card.Flags.Select(f => f.Name)),
        WebsiteUrl = card.WebsiteUrl,
        Notes = card.Notes,
        NextActions = card.NextActions ?? string.Empty, // never null: an export with none says so, and clears them on the other side
        SubTasks = card.SubTasks.Select(s => (s.Title, s.IsDone)).ToList(),
        SubTasksPickOne = card.SubTasksPickOne,
        // The fields the sender has on, by name: a board with a field of the same name takes the value.
        CustomFields = viewModel.ActiveCustomFields.ToDictionary(f => f.Name, f => card.CustomValues.GetValueOrDefault(f.Slot) ?? string.Empty)
    };

    private static string ImportFileName(string taskTitle) => $"KanbanTask_{SanitizeFileName(taskTitle)}.xlsx";

    // The emailed task file beside an Excel file: the same workbook under the name that opens this app when it is
    // double-clicked in the email. The Excel file stays too, for anyone without the app set up that way.
    internal static string MakeTaskFile(string xlsxPath)
    {
        var companion = TaskFileType.CompanionOf(xlsxPath);
        File.Copy(xlsxPath, companion, overwrite: true);
        return companion;
    }

    // Also used as a folder name, so it must never come back empty - Path.Combine(root, "") is root
    // itself, which PrepareAttachmentFolder would then delete.
    internal static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();
        if (cleaned.Length > 60) cleaned = cleaned[..60];
        cleaned = cleaned.TrimEnd('.', ' '); // Windows silently drops trailing dots and spaces from names
        return cleaned.Length == 0 ? "Task" : cleaned;
    }

    internal static bool HasGoal(CardViewModel card) => !string.IsNullOrWhiteSpace(card.GoalName) && card.GoalName != "No Goal";

    internal static string FormatStart(CardViewModel card) => card.StartDate!.Value.ToString("dd-MMM-yyyy");

    internal static string FormatDue(CardViewModel card) =>
        card.DueDateTime is { } dueAt ? dueAt.ToString("dd-MMM-yyyy h:mm tt") : card.DueDate!.Value.ToString("dd-MMM-yyyy");

    private static string? BuildFallbackSignature(MainViewModel viewModel)
    {
        var lines = new List<string>();
        if (!string.IsNullOrWhiteSpace(viewModel.UserName)) lines.Add($"<b>{WebUtility.HtmlEncode(viewModel.UserName)}</b>");
        if (!string.IsNullOrWhiteSpace(viewModel.UserTitle)) lines.Add(WebUtility.HtmlEncode(viewModel.UserTitle));
        if (!string.IsNullOrWhiteSpace(viewModel.UserEmail)) lines.Add(WebUtility.HtmlEncode(viewModel.UserEmail));
        if (!string.IsNullOrWhiteSpace(viewModel.UserPhone)) lines.Add(WebUtility.HtmlEncode(viewModel.UserPhone));

        if (lines.Count == 0) return null;

        return "<p style=\"margin-top:20px;font-family:'Segoe UI',sans-serif;font-size:11pt;color:#333;\">" +
            string.Join("<br/>", lines) + "</p>";
    }

    private static string BuildHtmlBody(CardViewModel card, string? status = null, string? taskLink = null)
    {
        var sb = new StringBuilder();
        sb.Append("<div style=\"font-family: Segoe UI, sans-serif; font-size: 11pt;\">");
        sb.Append($"<p style=\"font-size: 13pt;\"><b>{WebUtility.HtmlEncode(card.Title)}</b></p>");

        sb.Append("<table style=\"border-collapse: collapse;\">");
        if (!string.IsNullOrWhiteSpace(status)) AppendRow(sb, "Status", status);
        AppendRow(sb, "Project", card.ProjectName);
        AppendRow(sb, "Priority", card.Priority);
        if (card.IsWaiting) AppendRow(sb, "Waiting on", card.WaitingOn!);
        if (card.StartDate.HasValue) AppendRow(sb, "Start", FormatStart(card));
        if (card.DueDate.HasValue) AppendRow(sb, "Due", FormatDue(card));
        if (HasGoal(card)) AppendRow(sb, "Goal", card.GoalName);
        if (card.Flags.Count > 0) AppendRow(sb, "Flags", string.Join(", ", card.Flags.Select(f => f.Name)));
        if (card.People.Count > 0) AppendRow(sb, "Assigned to", card.WhoName);
        if (CardTextFormatter.RepeatsText(card) is { } repeats) AppendRow(sb, "Repeats", repeats);
        if (!string.IsNullOrWhiteSpace(card.WebsiteUrl)) AppendRow(sb, "Link", card.WebsiteUrl.Trim());
        sb.Append("</table>");

        if (!string.IsNullOrWhiteSpace(card.NextActions))
        {
            sb.Append("<p><b>Next actions</b><br/>" + WebUtility.HtmlEncode(card.NextActions).Replace("\n", "<br/>") + "</p>");
        }

        if (!string.IsNullOrWhiteSpace(card.Notes))
        {
            sb.Append("<p><b>Notes</b><br/>" + WebUtility.HtmlEncode(card.Notes).Replace("\n", "<br/>") + "</p>");
        }

        if (card.SubTasks.Count > 0)
        {
            sb.Append(card.SubTasksPickOne ? "<p><b>Sub-tasks (pick one)</b></p><ul style=\"margin-top: 0;\">" : "<p><b>Sub-tasks</b></p><ul style=\"margin-top: 0;\">");
            foreach (var subTask in card.SubTasks)
            {
                var mark = card.SubTasksPickOne ? subTask.IsDone ? "&#9673;" : "&#9675;" : subTask.IsDone ? "&#9745;" : "&#9744;";
                sb.Append($"<li>{mark} {WebUtility.HtmlEncode(subTask.Title)}</li>");
            }
            sb.Append("</ul>");
        }

        if (card.Attachments.Count > 0)
        {
            sb.Append($"<p style=\"color: #777;\">{card.Attachments.Count} attachment(s) included.</p>");
        }

        // Opens the task in the app, on the PC and task file it came from (anyone else is told it is another task file).
        if (!string.IsNullOrWhiteSpace(taskLink)) sb.Append($"<p><a href=\"{WebUtility.HtmlEncode(taskLink)}\">Open in Kanban Task Board</a></p>");

        sb.Append("<p style=\"color: #777;\">This task is also attached as an Excel file and a .kanbantask file - if you use Kanban Task Board, "
            + "double-click the .kanbantask file to add this task to your own board directly.</p>");

        sb.Append("</div>");
        return sb.ToString();
    }

    private static void AppendRow(StringBuilder sb, string label, string value)
    {
        sb.Append($"<tr><td style=\"padding: 2px 12px 2px 0; color: #555;\"><b>{WebUtility.HtmlEncode(label)}</b></td>" +
                  $"<td style=\"padding: 2px 0;\">{WebUtility.HtmlEncode(value)}</td></tr>");
    }
}
