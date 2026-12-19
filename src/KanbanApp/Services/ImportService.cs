using System.Globalization;
using ClosedXML.Excel;
using KanbanApp.Models;

namespace KanbanApp.Services;

public static class ImportService
{
    // The template's and the emailed task file's columns, in order. Reading goes by heading, not
    // position, so files made before a column was added still import, and older copies of the app
    // reading a newer file simply ignore the columns they don't know.
    private static readonly string[] Headers =
        ["Title", "Category", "Priority", "Project", "Goal", "Due Date", "Who", "Start Date", "Waiting On",
         "Due Time", "Repeats", "Repeat Times", "Flags", "Website", "Notes", "Sub-tasks", "Task ID", "Shared By", "Shared By Email", "Next Actions"];

    private static int Col(string header) => Array.IndexOf(Headers, header) + 1;

    // priorities is the task file's own list; left out, the standard four.
    public static void SaveTemplate(string filePath, IEnumerable<string> categories, IEnumerable<string> projects, IEnumerable<string> goals, IEnumerable<string> people,
        IEnumerable<string>? priorities = null, IReadOnlyList<CustomFieldDef>? customFields = null)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Tasks");

        sheet.Range(1, 1, 1, Headers.Length + (customFields?.Count ?? 0)).Merge();
        sheet.Cell(1, 1).Value = "One task per row below. Category, Priority and Repeats must be chosen from their dropdown. "
            + "Project, Goal, and Who offer a dropdown of existing values, but you can type a new one instead. For more than one person, type the names in the Who cell with a semicolon between them (Sam Lee; Priya Patel) - the first is the lead. Flags work the same way. "
            + "Due Date and Start Date (optional, the earliest the task can be worked on): enter as MM/DD/YYYY (year optional, defaults to this year) — shown as DD-MMM-YYYY. Due Time like 2:30 PM. "
            + "Repeat Times: how many times the task happens in all, counting this one (blank keeps repeating). Sub-tasks: one per line, starting [x] for one already done. Task ID, Shared By and Shared By Email are filled in by the app - leave them blank. Only Title is required, on one line (up to 255 characters).";
        sheet.Cell(1, 1).Style.Font.Italic = true;
        sheet.Cell(1, 1).Style.Font.FontColor = XLColor.FromArgb(0x88, 0x88, 0x88);
        sheet.Cell(1, 1).Style.Alignment.WrapText = true;
        sheet.Row(1).Height = 60;

        WriteHeaderRow(sheet, row: 2, customFields);

        var widths = new Dictionary<string, double>
        {
            ["Title"] = 40, ["Category"] = 16, ["Priority"] = 12, ["Project"] = 20, ["Goal"] = 20, ["Due Date"] = 14,
            ["Who"] = 24, ["Start Date"] = 14, ["Waiting On"] = 24, ["Due Time"] = 11, ["Repeats"] = 14, ["Repeat Times"] = 13,
            ["Flags"] = 18, ["Website"] = 30, ["Next Actions"] = 34, ["Notes"] = 40, ["Sub-tasks"] = 34, ["Task ID"] = 12, ["Shared By"] = 18, ["Shared By Email"] = 26
        };
        foreach (var (header, width) in widths) sheet.Column(Col(header)).Width = width;
        for (var i = 0; i < (customFields?.Count ?? 0); i++)
        {
            var column = Headers.Length + 1 + i;
            sheet.Column(column).Width = 18;
            if (customFields![i].Type == CustomFieldType.Date) sheet.Range(3, column, 500, column).Style.DateFormat.Format = "dd-mmm-yyyy";
        }

        const int maxDataRow = 500;
        foreach (var dateHeader in new[] { "Due Date", "Start Date" })
        {
            sheet.Range(3, Col(dateHeader), maxDataRow, Col(dateHeader)).Style.DateFormat.Format = "dd-mmm-yyyy";
            sheet.Range(3, Col(dateHeader), maxDataRow, Col(dateHeader)).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        }
        // Text, so "2:30 PM" stays as typed rather than becoming an Excel time - both read back the same.
        sheet.Range(3, Col("Due Time"), maxDataRow, Col("Due Time")).Style.NumberFormat.Format = "@";
        foreach (var wrapped in new[] { "Next Actions", "Notes", "Sub-tasks" })
        {
            sheet.Range(3, Col(wrapped), maxDataRow, Col(wrapped)).Style.Alignment.WrapText = true;
        }

        // A title is one line of up to 255 characters, as on the task screen. A line break in one becomes a space on import.
        var titleRule = sheet.Range(3, Col("Title"), maxDataRow, Col("Title")).CreateDataValidation();
        titleRule.TextLength.EqualOrLessThan(255);
        titleRule.ErrorTitle = "Title too long";
        titleRule.ErrorMessage = "A task's title can be up to 255 characters. Put the rest in Next Actions or Notes.";

        var listsSheet = workbook.AddWorksheet("ValidationLists");
        listsSheet.Visibility = XLWorksheetVisibility.VeryHidden;

        AddValidationList(sheet, listsSheet, column: Col("Category"), dataColumn: 1, maxDataRow, categories, restrict: true);
        AddValidationList(sheet, listsSheet, column: Col("Priority"), dataColumn: 2, maxDataRow, priorities ?? ViewModels.PriorityList.Fallback.Names, restrict: true);
        AddValidationList(sheet, listsSheet, column: Col("Project"), dataColumn: 3, maxDataRow, projects, restrict: false);
        AddValidationList(sheet, listsSheet, column: Col("Goal"), dataColumn: 4, maxDataRow, goals, restrict: false);
        AddValidationList(sheet, listsSheet, column: Col("Who"), dataColumn: 5, maxDataRow, people, restrict: false,
            message: ("One or more people", "Pick a person from the list. For more than one, type the names with a semicolon between them: Sam Lee; Priya Patel. The first is the lead."));
        AddValidationList(sheet, listsSheet, column: Col("Repeats"), dataColumn: 6, maxDataRow, RecurrencePatterns.All, restrict: true);

        sheet.SheetView.FreezeRows(2);

        workbook.SaveAs(filePath);
    }

    private static void WriteHeaderRow(IXLWorksheet sheet, int row, IReadOnlyList<CustomFieldDef>? customFields = null)
    {
        // The built-in headings, then one column for each custom field that is on, headed by its name.
        var headings = Headers.Concat((customFields ?? []).Select(f => f.Name)).ToArray();
        for (var i = 0; i < headings.Length; i++)
        {
            var cell = sheet.Cell(row, i + 1);
            cell.Value = headings[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromArgb(0xE3, 0xE8, 0xEF);
        }
    }

    private static void AddValidationList(IXLWorksheet sheet, IXLWorksheet listsSheet, int column, int dataColumn, int maxDataRow,
        IEnumerable<string> values, bool restrict, (string Title, string Text)? message = null)
    {
        var list = values.Where(v => !string.IsNullOrWhiteSpace(v)).Distinct().ToList();
        if (list.Count == 0) return;

        for (var i = 0; i < list.Count; i++)
        {
            listsSheet.Cell(i + 1, dataColumn).Value = list[i];
        }

        var listRange = listsSheet.Range(1, dataColumn, list.Count, dataColumn);
        var validation = sheet.Range(3, column, maxDataRow, column).CreateDataValidation();
        validation.List(listRange);

        if (!restrict)
        {
            // Still shows the dropdown for convenience, but a typed value that isn't on the list is accepted silently.
            validation.ShowErrorMessage = false;
            validation.ShowInputMessage = true;
            validation.InputTitle = message?.Title ?? "Existing or new";
            validation.InputMessage = message?.Text ?? "Pick from the list, or type a new value.";
        }
    }

    // The import template without its instructions banner or drop-down lists, holding real tasks: what
    // goes with an emailed task (or a group of them) so the recipient can pull them into their own
    // board through Import Tasks. Just the headings ReadTasks looks for and a row per task (the
    // recipient's Category/Project/Goal/Who lists won't match the sender's anyway).
    public static void SaveSingleTaskFile(string filePath, ImportedTaskRow row, IReadOnlyList<CustomFieldDef>? customFields = null) => SaveTasksFile(filePath, [row], customFields);

    public static void SaveTasksFile(string filePath, IReadOnlyList<ImportedTaskRow> rows, IReadOnlyList<CustomFieldDef>? customFields = null)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Tasks");
        WriteHeaderRow(sheet, row: 1, customFields);
        for (var i = 0; i < rows.Count; i++) WriteTaskRow(sheet, i + 2, rows[i], customFields);

        sheet.Columns().AdjustToContents();
        foreach (var wrapped in new[] { "Next Actions", "Notes", "Sub-tasks" })
        {
            // A long note would otherwise make one column as wide as the whole note.
            if (sheet.Column(Col(wrapped)).Width > 50) sheet.Column(Col(wrapped)).Width = 50;
            for (var i = 0; i < rows.Count; i++) sheet.Cell(i + 2, Col(wrapped)).Style.Alignment.WrapText = true;
        }

        workbook.SaveAs(filePath);
    }

    private static void WriteTaskRow(IXLWorksheet sheet, int line, ImportedTaskRow row, IReadOnlyList<CustomFieldDef>? customFields = null)
    {
        void Text(string header, string? value) => sheet.Cell(line, Col(header)).Value = value ?? string.Empty;
        void Date(string header, DateTime? value)
        {
            if (value is null) return;
            sheet.Cell(line, Col(header)).Value = value.Value;
            sheet.Cell(line, Col(header)).Style.DateFormat.Format = "dd-mmm-yyyy";
        }

        Text("Title", row.Title);
        Text("Category", row.Category);
        Text("Priority", row.Priority);
        Text("Project", row.Project);
        Text("Goal", row.Goal);
        Date("Due Date", row.DueDate);
        Text("Who", row.Who);
        Date("Start Date", row.StartDate);
        Text("Waiting On", row.WaitingOn);
        Text("Due Time", FormatTime(row.DueTime));
        Text("Repeats", row.RecurrencePattern);
        if (row.RecurrencePattern is not null && row.RecurrenceCount is { } count) sheet.Cell(line, Col("Repeat Times")).Value = count;
        Text("Flags", row.Flags);
        Text("Website", row.WebsiteUrl);
        Text("Next Actions", row.NextActions);
        Text("Notes", row.Notes);
        Text("Sub-tasks", FormatSubTasks(row.SubTasks, row.SubTasksPickOne));
        Text("Task ID", row.ShareId);
        Text("Shared By", row.SenderName);
        Text("Shared By Email", row.SenderEmail);

        // The custom fields, each in its own column, as the kind of value it holds (a number, a date) so Excel can use it.
        for (var i = 0; i < (customFields?.Count ?? 0); i++)
        {
            var stored = row.CustomFields?.GetValueOrDefault(customFields![i].Name);
            if (string.IsNullOrEmpty(stored)) continue;

            var cell = sheet.Cell(line, Headers.Length + 1 + i);
            if (customFields[i].Type == CustomFieldType.Number && double.TryParse(stored, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)) cell.Value = number;
            else if (customFields[i].Type == CustomFieldType.Date && DateTime.TryParseExact(stored, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            {
                cell.Value = day;
                cell.Style.DateFormat.Format = "dd-mmm-yyyy";
            }
            else cell.Value = stored;
        }
    }

    // "14:30" -> "2:30 PM", the same in every language Windows runs in, so any copy reads it back.
    private static string FormatTime(string? stored) =>
        TimeSpan.TryParse(stored, CultureInfo.InvariantCulture, out var time) ? DateTime.Today.Add(time).ToString("h:mm tt", CultureInfo.InvariantCulture) : string.Empty;

    // One sub-task per line; a done one starts "[x] ". Choices (pick one) each start "( ) ", and the picked one "(x) ".
    internal static string FormatSubTasks(IEnumerable<(string Title, bool IsDone)> subTasks, bool pickOne = false) =>
        string.Join("\n", subTasks.Where(s => !string.IsNullOrWhiteSpace(s.Title))
            .Select(s => (pickOne ? (s.IsDone ? "(x) " : "( ) ") : s.IsDone ? "[x] " : "") + s.Title.Trim()));

    // The marks a choice starts with in the cell: "( )" for one not picked, "(x)" (or "(•)") for the one picked.
    private static bool IsChoiceMark(string line, out bool picked)
    {
        picked = false;
        if (line.Length < 3 || line[0] != '(' || line[2] != ')') return false;
        picked = line[1] is 'x' or 'X' or '•' or '●' or '✓' or '✔';
        return picked || line[1] == ' ';
    }

    // True when the cell holds choices (pick one) rather than a checklist: any line starts "( )" or "(x)".
    internal static bool IsPickOne(string? cell) =>
        (cell ?? string.Empty).Replace("\r\n", "\n").Split('\n').Any(raw => IsChoiceMark(raw.Trim(), out _));

    // The reverse, forgiving of how a person would type it: blank lines skipped, "[ ]", "[x]", "[X]"
    // or "[✓]" at the start of a line, and "- " or "• " bullets.
    internal static List<(string Title, bool IsDone)> ParseSubTasks(string? cell)
    {
        var result = new List<(string, bool)>();
        foreach (var raw in (cell ?? string.Empty).Replace("\r\n", "\n").Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith("- ") || line.StartsWith("• ")) line = line[2..].TrimStart();

            var done = false;
            if (line.Length >= 3 && line[0] == '[' && line[2] == ']')
            {
                done = line[1] is 'x' or 'X' or '✓' or '✔';
                line = line[3..].TrimStart();
            }
            else if (IsChoiceMark(line, out var picked))
            {
                done = picked;
                line = line[3..].TrimStart();
            }
            if (line.Length > 0) result.Add((line, done));
        }
        return result;
    }

    // The headings each field answers to, so a customer's own spreadsheet imports without being
    // reshaped to match the template. Matched whole-cell, ignoring case and surrounding spaces.
    private static readonly string[] TitleHeadings = ["Title", "Task", "Task Details"];
    private static readonly string[] CategoryHeadings = ["Category", "Column", "Status"];
    private static readonly string[] PriorityHeadings = ["Priority"];
    private static readonly string[] ProjectHeadings = ["Project"];
    private static readonly string[] GoalHeadings = ["Goal"];
    private static readonly string[] DueDateHeadings = ["Due Date", "Due"];
    private static readonly string[] WhoHeadings = ["Who", "Assigned To", "Assignee"];
    private static readonly string[] StartDateHeadings = ["Start Date", "Start", "Not Before"];
    private static readonly string[] WaitingOnHeadings = ["Waiting On", "Waiting For", "Blocked By"];
    private static readonly string[] DueTimeHeadings = ["Due Time", "Time"];
    private static readonly string[] RepeatsHeadings = ["Repeats", "Recurring", "Recurrence", "Repeat"];
    private static readonly string[] RepeatTimesHeadings = ["Repeat Times", "Times", "Occurrences"];
    private static readonly string[] FlagsHeadings = ["Flags", "Flag", "Tags"];
    private static readonly string[] WebsiteHeadings = ["Website", "Link", "URL", "Path", "File", "Folder"];
    private static readonly string[] NextActionsHeadings = ["Next Actions", "Next Action"];
    private static readonly string[] NotesHeadings = ["Notes", "Note", "Description"];
    private static readonly string[] SubTasksHeadings = ["Sub-tasks", "Subtasks", "Sub Tasks", "Checklist"];
    private static readonly string[] TaskIdHeadings = ["Task ID"];
    private static readonly string[] SharedByHeadings = ["Shared By"];
    private static readonly string[] SharedByEmailHeadings = ["Shared By Email"];

    private static readonly string[][] OtherHeadings =
        [CategoryHeadings, PriorityHeadings, ProjectHeadings, GoalHeadings, DueDateHeadings, WhoHeadings, StartDateHeadings, WaitingOnHeadings,
         DueTimeHeadings, RepeatsHeadings, RepeatTimesHeadings, FlagsHeadings, WebsiteHeadings, NextActionsHeadings, NotesHeadings, SubTasksHeadings, TaskIdHeadings, SharedByHeadings, SharedByEmailHeadings];

    // Every heading a built-in field answers to. A custom field can't take one of these names, or its Excel column would be read as
    // the built-in field's.
    internal static bool IsBuiltInHeading(string name)
    {
        var heading = name.Trim();
        return Headers.Contains(heading, StringComparer.OrdinalIgnoreCase)
            || TitleHeadings.Contains(heading, StringComparer.OrdinalIgnoreCase)
            || OtherHeadings.Any(h => h.Contains(heading, StringComparer.OrdinalIgnoreCase));
    }

    private static bool IsHeading(IXLCell cell, string[] headings) =>
        headings.Contains(cell.GetString().Trim(), StringComparer.OrdinalIgnoreCase);

    // The header row is wherever the title heading is - any column, any row, under any banner or
    // blank rows. A row that has a title heading AND at least one other known heading wins, so a
    // stray cell that just says "Task" above the real headings (a sheet title, say) isn't mistaken
    // for them. If no row has two, the first row with a title heading alone is used, which is what a
    // plain one-column list of tasks looks like.
    private static IXLRow? FindHeaderRow(IXLWorksheet sheet)
    {
        IXLRow? titleOnly = null;
        foreach (var row in sheet.RowsUsed())
        {
            var cells = row.CellsUsed().ToList();
            if (!cells.Any(c => IsHeading(c, TitleHeadings))) continue;
            if (cells.Any(c => OtherHeadings.Any(h => IsHeading(c, h)))) return row;
            titleOnly ??= row;
        }
        return titleOnly;
    }

    // customFields are this board's custom fields that are on: a column headed by one's name is read into the row.
    public static List<ImportedTaskRow> ReadTasks(string filePath, IReadOnlyList<CustomFieldDef>? customFields = null)
    {
        using var workbook = new XLWorkbook(filePath);
        var sheet = workbook.Worksheets.First();

        var headerRow = FindHeaderRow(sheet);
        if (headerRow is null) return [];

        // First column wins if a heading appears twice.
        var columnIndexByHeader = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var lastColumnByHeader = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var cell in headerRow.CellsUsed())
        {
            var header = cell.GetString().Trim();
            if (string.IsNullOrEmpty(header)) continue;
            columnIndexByHeader.TryAdd(header, cell.Address.ColumnNumber);
            lastColumnByHeader[header] = cell.Address.ColumnNumber;
        }

        int? ColumnFor(string[] names)
        {
            foreach (var name in names)
            {
                if (columnIndexByHeader.TryGetValue(name, out var index)) return index;
            }
            return null;
        }

        var titleCol = ColumnFor(TitleHeadings);
        if (titleCol is null) return [];
        var categoryCol = ColumnFor(CategoryHeadings);
        var priorityCol = ColumnFor(PriorityHeadings);
        var projectCol = ColumnFor(ProjectHeadings);
        var goalCol = ColumnFor(GoalHeadings);
        var dueDateCol = ColumnFor(DueDateHeadings);
        var whoCol = ColumnFor(WhoHeadings);
        var startDateCol = ColumnFor(StartDateHeadings);
        var waitingOnCol = ColumnFor(WaitingOnHeadings);
        var dueTimeCol = ColumnFor(DueTimeHeadings);
        var repeatsCol = ColumnFor(RepeatsHeadings);
        var repeatTimesCol = ColumnFor(RepeatTimesHeadings);
        var flagsCol = ColumnFor(FlagsHeadings);
        var websiteCol = ColumnFor(WebsiteHeadings);
        var nextActionsCol = ColumnFor(NextActionsHeadings);
        var notesCol = ColumnFor(NotesHeadings);
        var subTasksCol = ColumnFor(SubTasksHeadings);
        var taskIdCol = ColumnFor(TaskIdHeadings);
        var sharedByCol = ColumnFor(SharedByHeadings);
        var sharedByEmailCol = ColumnFor(SharedByEmailHeadings);
        // A custom field's column is the last with its name: the app writes them after its own. That matters to a board that
        // made a field called Next Actions before the app had one; a file with that one column alone is the custom field's.
        var customColumns = (customFields ?? []).Select(f => (Field: f, Column: lastColumnByHeader.TryGetValue(f.Name, out var last) ? last : (int?)null))
            .Where(c => c.Column is not null).ToList();
        if (customColumns.Any(c => c.Column == nextActionsCol)) nextActionsCol = null;

        var results = new List<ImportedTaskRow>();
        foreach (var row in sheet.RowsUsed().Where(r => r.RowNumber() > headerRow.RowNumber()))
        {
            var title = TaskTitle.OneLine(row.Cell(titleCol.Value).GetString()); // a title is one line
            if (string.IsNullOrWhiteSpace(title)) continue;

            string? Text(int? col) => col is null ? null : row.Cell(col.Value).GetString().Trim();
            string? TextOrNull(int? col) => Text(col) is { Length: > 0 } text ? text : null;

            var pattern = RecurrencePatterns.Find(Text(repeatsCol));
            results.Add(new ImportedTaskRow
            {
                Title = title,
                Category = Text(categoryCol),
                Priority = Text(priorityCol),
                Project = Text(projectCol),
                Goal = Text(goalCol),
                DueDate = dueDateCol is not null ? ReadDate(row.Cell(dueDateCol.Value)) : null,
                DueTime = dueTimeCol is not null ? ReadTime(row.Cell(dueTimeCol.Value)) : null,
                StartDate = startDateCol is not null ? ReadDate(row.Cell(startDateCol.Value)) : null,
                WaitingOn = Text(waitingOnCol),
                Who = Text(whoCol),
                RecurrencePattern = pattern,
                RecurrenceCount = pattern is not null && repeatTimesCol is not null ? ReadCount(row.Cell(repeatTimesCol.Value)) : null,
                Flags = TextOrNull(flagsCol),
                WebsiteUrl = TextOrNull(websiteCol),
                Notes = notesCol is null ? null : row.Cell(notesCol.Value).GetString() is { } notes && notes.Trim().Length > 0 ? notes.Trim() : null,
                NextActions = Text(nextActionsCol),
                SubTasks = subTasksCol is null ? [] : ParseSubTasks(row.Cell(subTasksCol.Value).GetString()),
                SubTasksPickOne = subTasksCol is not null && IsPickOne(row.Cell(subTasksCol.Value).GetString()),
                ShareId = NormalizeShareId(Text(taskIdCol)),
                SenderName = TextOrNull(sharedByCol),
                SenderEmail = NormalizeEmail(TextOrNull(sharedByEmailCol)),
                CustomFields = customColumns.Count == 0 ? null : customColumns.ToDictionary(c => c.Field.Name, c => ReadCustomValue(row.Cell(c.Column!.Value), c.Field.Type))
            });
        }

        return results;
    }

    // A custom field's cell as the stored value: a date as yyyy-MM-dd, a number with a full stop, nothing for a cell that is empty
    // or does not hold a value of the field's type.
    private static string ReadCustomValue(IXLCell cell, CustomFieldType type)
    {
        var text = type switch
        {
            CustomFieldType.Date => ReadDate(cell)?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty,
            CustomFieldType.Number => cell.TryGetValue(out double number) ? number.ToString("0.############", CultureInfo.InvariantCulture) : cell.GetString().Trim(),
            _ => cell.GetString().Trim()
        };
        return CustomFieldRules.TryNormalise(type, text, out var stored) ? stored ?? string.Empty : string.Empty;
    }

    // A real Excel date, or text that reads as one (US order, as the template shows it).
    private static DateTime? ReadDate(IXLCell cell)
    {
        if (cell.TryGetValue(out DateTime parsedDate)) return parsedDate;
        return DateTime.TryParse(cell.GetString().Trim(), CultureInfo.GetCultureInfo("en-US"), DateTimeStyles.None, out var parsedText) ? parsedText : null;
    }

    // As "HH:mm". Text like "2:30 PM" or "14:30", or a time Excel has turned into one of its own.
    // A cell holding a whole date (midnight) is not a time.
    private static string? ReadTime(IXLCell cell)
    {
        if (cell.DataType == XLDataType.TimeSpan && cell.TryGetValue(out TimeSpan span)) return $"{span.Hours:00}:{span.Minutes:00}";
        if (cell.DataType == XLDataType.DateTime && cell.TryGetValue(out DateTime when) && when.TimeOfDay != TimeSpan.Zero)
        {
            return $"{when.Hour:00}:{when.Minute:00}";
        }
        if (cell.DataType == XLDataType.Number && cell.TryGetValue(out double fraction) && fraction is > 0 and < 1)
        {
            var minutes = (int)Math.Round(fraction * 24 * 60);
            return $"{minutes / 60 % 24:00}:{minutes % 60:00}";
        }
        return DueTimeParser.Parse(cell.GetString(), preferPm: null);
    }

    // A task ID the app wrote (a GUID), in one standard spelling; anything else is ignored, so a
    // typed-in value can never point the import at the wrong task.
    // One plain address, or null: a file can come from anyone, and this is what a reply will be addressed to.
    internal static string? NormalizeEmail(string? text)
    {
        var address = text?.Trim();
        if (string.IsNullOrEmpty(address) || address.Length > 200 || address.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || c is ';' or ',' or '<' or '>' or '"')) return null;
        var at = address.IndexOf('@');
        return at > 0 && at == address.LastIndexOf('@') && at < address.Length - 1 && address[(at + 1)..].Contains('.') ? address : null;
    }

    internal static string? NormalizeShareId(string? text) =>
        Guid.TryParse(text?.Trim(), out var id) && id != Guid.Empty ? id.ToString("N") : null;

    // A whole number of 1 or more; anything else means "no end".
    private static int? ReadCount(IXLCell cell)
    {
        if (cell.TryGetValue(out double number) && number >= 1 && number == Math.Floor(number)) return (int)Math.Min(number, 999);
        return int.TryParse(cell.GetString().Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) && parsed >= 1 ? Math.Min(parsed, 999) : null;
    }
}
