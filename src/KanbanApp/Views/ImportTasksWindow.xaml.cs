using System.IO;
using System.Windows;
using KanbanApp.Models;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using Microsoft.Win32;

namespace KanbanApp.Views;

// Import from Excel: pick a file, or drop one on the window - from a folder, or out of Outlook as
// the attachment itself or the whole email. With Review each import ticked the tasks found are listed
// for a yes before anything is imported, and the review screen follows; unticked, everything is
// imported at once and the window stays open for the next file.
public partial class ImportTasksWindow : Window
{
    private readonly MainViewModel _viewModel;

    // Where files taken out of a dropped email (or Outlook's virtual files) are written; gone once the window closes.
    private readonly string _workDir = Path.Combine(Path.GetTempPath(), "Kanban Task Board Import", Guid.NewGuid().ToString("N"));

    public static readonly DependencyProperty IsDragOverProperty =
        DependencyProperty.Register(nameof(IsDragOver), typeof(bool), typeof(ImportTasksWindow), new PropertyMetadata(false));

    public bool IsDragOver
    {
        get => (bool)GetValue(IsDragOverProperty);
        set => SetValue(IsDragOverProperty, value);
    }

    public ImportTasksWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
        Closed += (_, _) =>
        {
            try { if (Directory.Exists(_workDir)) Directory.Delete(_workDir, recursive: true); }
            catch (IOException) { /* a file still open somewhere; the temp folder is tidied another day */ }
            catch (UnauthorizedAccessException) { }
        };
    }

    private void DownloadTemplate_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Save Import Template",
            Filter = "Excel File (*.xlsx)|*.xlsx",
            FileName = "Task Import Template.xlsx"
        };
        if (!string.IsNullOrWhiteSpace(_viewModel.DefaultImportPath) && Directory.Exists(_viewModel.DefaultImportPath))
        {
            dialog.InitialDirectory = _viewModel.DefaultImportPath;
        }

        if (dialog.ShowDialog(this) != true) return;

        try
        {
            ImportService.SaveTemplate(dialog.FileName,
                _viewModel.Columns.Select(c => c.DisplayName),
                _viewModel.Projects.Select(p => p.Name),
                _viewModel.Goals.Select(g => g.Name),
                _viewModel.People.Select(p => p.Name),
                _viewModel.Priorities.Names, customFields: _viewModel.ActiveCustomFields);
            StatusText.Text = $"Template saved to:\n{dialog.FileName}";
        }
        catch (Exception ex)
        {
            Dialogs.Tell(this, "Template Not Saved", "The Excel template could not be saved.\n\nIf it is open in Excel, close it there and try again.", DialogTone.Error, ex.Message);
        }
    }

    private void ChooseFile_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Choose File to Import",
            // An Excel file, an emailed task file, or an export from another task file.
            Filter = $"Tasks (*.xlsx;*{TaskFileType.Extension};*{TaskPackage.Extension})|*.xlsx;*{TaskFileType.Extension};*{TaskPackage.Extension}" +
                $"|Task Export (*{TaskPackage.Extension})|*{TaskPackage.Extension}|Excel File (*.xlsx)|*.xlsx"
        };
        if (!string.IsNullOrWhiteSpace(_viewModel.DefaultImportPath) && Directory.Exists(_viewModel.DefaultImportPath))
        {
            dialog.InitialDirectory = _viewModel.DefaultImportPath;
        }

        if (dialog.ShowDialog(this) != true) return;

        ImportFiles([dialog.FileName]);
    }

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        var canDrop = OutlookDragDropHelper.HasDroppableFiles(e.Data);
        e.Effects = canDrop ? DragDropEffects.Copy : DragDropEffects.None;
        IsDragOver = canDrop;
        e.Handled = true;
    }

    private void Window_DragLeave(object sender, DragEventArgs e) => IsDragOver = false;

    private void Window_Drop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        IsDragOver = false;
        if (!OutlookDragDropHelper.HasDroppableFiles(e.Data)) return;

        List<string> dropped;
        try
        {
            dropped = OutlookDragDropHelper.ExtractDroppedFiles(e.Data, _workDir).Select(f => f.FilePath).ToList();
        }
        catch (Exception ex)
        {
            Dialogs.Tell(this, "Could Not Read the Drop", "What was dropped could not be read, so nothing was imported.", DialogTone.Error, ex.Message);
            return;
        }

        var found = ImportDrop.FindExcelFiles(dropped, _workDir);
        if (found.ExcelFiles.Count == 0)
        {
            Dialogs.Tell(this, "No Tasks to Import", "Nothing dropped was an Excel file, a task file or a task export, so nothing was imported.\n\n" +
                "Drop the file itself, or an email that has one attached.", detail: string.Join("\n", found.Ignored));
            return;
        }

        ImportFiles(found.ExcelFiles, found.Ignored);
    }

    // An emailed task file that was double-clicked: imported exactly as if it had been dropped here.
    internal void ImportTaskFile(string path) => ImportFiles([path]);

    // Reads the files, asks, imports, and opens the review screen. ignored names anything dropped
    // alongside that was not an Excel file, so the user knows it was left out.
    private void ImportFiles(IReadOnlyList<string> paths, IReadOnlyList<string>? ignored = null)
    {
        var files = new List<(string File, List<ImportedTaskRow> Rows)>();
        var packages = new List<(OpenedPackage Package, HashSet<ImportedTaskRow> Rows)>();
        foreach (var path in paths)
        {
            try
            {
                // An export package is unpacked into the window's work folder: its workbook is read like any other,
                // and the rest (formatting, colour, attached files, links) is applied once the tasks are in.
                if (TaskPackage.IsPackagePath(path))
                {
                    var package = TaskPackage.Open(path, _workDir);
                    var packageRows = ImportService.ReadTasks(package.WorkbookPath, _viewModel.ActiveCustomFields);
                    packages.Add((package, packageRows.ToHashSet(ReferenceEqualityComparer.Instance as IEqualityComparer<ImportedTaskRow>)));
                    files.Add((path, packageRows));
                    continue;
                }

                // An emailed task file is read through a copy named .xlsx; the copy goes with the window's work folder.
                var readable = path.EndsWith(TaskFileType.Extension, StringComparison.OrdinalIgnoreCase) ? TaskFileType.CopyAsWorkbook(path, _workDir) : path;
                files.Add((path, ImportService.ReadTasks(readable, _viewModel.ActiveCustomFields)));
            }
            catch (Exception ex)
            {
                Dialogs.Tell(this, "Import Failed", $"{Path.GetFileName(path)} could not be read, so nothing was imported.\n\nIf it is open in Excel, close it there and try again.", DialogTone.Error, ex.Message);
                return;
            }
        }

        var rows = files.SelectMany(f => f.Rows).ToList();
        if (rows.Count == 0)
        {
            Dialogs.Tell(this, "Nothing to Import",
                $"No tasks were found in {(files.Count == 1 ? "that file" : "those files")}.\n\nIt needs a heading row with a \"Title\" column, and at least one task below it. Download Template gives a file laid out the right way.");
            return;
        }

        var review = _viewModel.ReviewImports;
        if (review)
        {
            var text = ImportDrop.DescribeForConfirm(files, row => _viewModel.FindSharedCard(row.ShareId) is not null);
            if (ignored is { Count: > 0 }) text += $"\n\nLeft out, not being Excel files: {string.Join(", ", ignored)}.";
            if (!Dialogs.Confirm(this, DialogMessage.Ask("Import Tasks", text, "Import"))) return;
        }

        // A task changed in two places still asks, unticked too: answering for the user could lose their edits.
        var changed = _viewModel.ImportCards(rows, AskAboutConflict, markForReview: review, afterImport: imported =>
        {
            foreach (var (package, packageRows) in packages)
            {
                _viewModel.ApplyPackage(package, imported.Where(i => packageRows.Contains(i.Row)).ToList());
            }
        });
        var summary = _viewModel.LastImport;
        if (!review)
        {
            StatusText.Text = ImportedText(summary, paths, ignored);
            return;
        }

        if (changed.Count == 0)
        {
            Dialogs.Tell(this, "Nothing to Change", ImportSummaryText(summary) ?? "No tasks were added or changed.");
            return;
        }

        Close();
        if (ImportSummaryText(summary) is { } skipped) Dialogs.Tell(Owner, "Import Tasks", skipped);

        var reviewWindow = new ImportedTasksWindow(_viewModel) { Owner = Owner };
        reviewWindow.ShowDialog();
    }

    // A task changed both on the board and in the file: the user decides. Esc is Keep Mine, so nothing
    // is lost to a stray key.
    private ConflictChoice AskAboutConflict(ImportConflict conflict)
    {
        var choice = Dialogs.Show(this, new DialogMessage("Changed in Two Places", conflict.Describe())
        {
            Tone = DialogTone.Warning,
            Yes = "Use Theirs",
            No = "Keep Both",
            Cancel = "Keep Mine"
        });
        return choice switch
        {
            DialogChoice.Yes => ConflictChoice.UseTheirs,
            DialogChoice.No => ConflictChoice.KeepBoth,
            _ => ConflictChoice.KeepMine
        };
    }

    // What an import with no review did, shown in the window so the next file can follow straight on.
    internal static string ImportedText(ImportSummary summary, IReadOnlyList<string> paths, IReadOnlyList<string>? ignored = null)
    {
        static string Count(int n, string one, string many) => $"{n} {(n == 1 ? one : many)}";
        var parts = new List<string>();
        if (summary.Added > 0) parts.Add(Count(summary.Added, "new task", "new tasks") + " added");
        if (summary.Updated > 0) parts.Add(Count(summary.Updated, "task", "tasks") + " updated");
        if (summary.KeptBoth > 0) parts.Add(Count(summary.KeptBoth, "copy", "copies") + " kept beside yours");

        var from = paths.Count == 1 ? Path.GetFileName(paths[0]) : $"{paths.Count} files";
        var done = parts.Count switch
        {
            0 => $"Nothing was added or changed from {from}.",
            1 => $"{parts[0]} from {from}.",
            _ => $"{string.Join(", ", parts.Take(parts.Count - 1))} and {parts[^1]} from {from}."
        };
        if (parts.Count > 0) done += " Undo (Ctrl+Z) on the board takes the whole import back.";
        done = char.ToUpperInvariant(done[0]) + done[1..];

        if (ImportSummaryText(summary) is { } left) done += "\n\n" + left;
        if (ignored is { Count: > 0 }) done += $"\n\nLeft out, not being Excel files: {string.Join(", ", ignored)}.";
        return done;
    }

    // What was left alone, in words; null when nothing was.
    internal static string? ImportSummaryText(ImportSummary summary)
    {
        var lines = new List<string>();
        if (summary.Unchanged > 0) lines.Add($"• {summary.Unchanged} task{(summary.Unchanged == 1 ? " was" : "s were")} already up to date, so nothing changed.");
        if (summary.KeptMine > 0) lines.Add($"• {summary.KeptMine} task{(summary.KeptMine == 1 ? "" : "s")} kept as yours.");
        return lines.Count == 0 ? null : "These were left as they are:\n\n" + string.Join("\n", lines);
    }
}
