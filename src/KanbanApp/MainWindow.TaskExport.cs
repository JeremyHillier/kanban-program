using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using Microsoft.Win32;

namespace KanbanApp;

// Exporting tasks to a .kanbanexport file for another task file or another PC (Services/TaskPackage). Reached from the
// Import Tasks button's right-click (the filtered view, or the selection), a task's and a selection's right-click, and
// a column's or block's heading (that column, or the filtered view). The file is read back by Import Tasks, or by
// double-clicking it.
public partial class MainWindow
{
    private void ImportTasks_PreviewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel || sender is not FrameworkElement target) return;
        e.Handled = true;

        var menu = new ContextMenu { PlacementTarget = target, Placement = PlacementMode.MousePoint };
        AddMenuItem(menu, "_Import Tasks...", OpenImportTasks);
        menu.Items.Add(new Separator());
        AddFilteredViewExport(menu, viewModel);
        var selected = viewModel.SelectedCards;
        AddMenuItem(menu, $"Export _Selected Tasks ({selected.Count})...", () => ExportTasks(selected, viewModel, "Selected tasks"),
            isEnabled: selected.Count > 0);
        menu.IsOpen = true;
    }

    private void AddFilteredViewExport(ContextMenu menu, MainViewModel viewModel)
    {
        var visible = viewModel.VisibleTasks();
        AddMenuItem(menu, $"Export _Filtered View ({visible.Count})...", () => ExportTasks(visible, viewModel, "Filtered view"), isEnabled: visible.Count > 0);
    }

    // The tasks a column, a block or a lane's column shows now, in its order.
    private void AddColumnExport(ContextMenu menu, ColumnViewModel shown, MainViewModel viewModel)
    {
        var tasks = shown.CardsView.Cast<CardViewModel>().ToList();
        menu.Items.Add(new Separator());
        AddMenuItem(menu, $"_Export {MenuText(shown.DisplayName)} ({tasks.Count})...", () => ExportTasks(tasks, viewModel, shown.DisplayName), isEnabled: tasks.Count > 0);
        AddFilteredViewExport(menu, viewModel);
    }

    // Asks where, then writes the file. what names the tasks in the suggested file name.
    private void ExportTasks(IReadOnlyList<CardViewModel> cards, MainViewModel viewModel, string what)
    {
        if (cards.Count == 0) return;

        var dialog = new SaveFileDialog
        {
            Title = "Export Tasks",
            Filter = $"Task Export (*{TaskPackage.Extension})|*{TaskPackage.Extension}",
            DefaultExt = TaskPackage.Extension,
            FileName = $"{OutlookEmailHelper.SanitizeFileName($"{viewModel.TaskFileName} - {what}")} {DateTime.Today:yyyy-MM-dd}{TaskPackage.Extension}"
        };
        if (!string.IsNullOrWhiteSpace(viewModel.DefaultExportPath) && Directory.Exists(viewModel.DefaultExportPath))
        {
            dialog.InitialDirectory = viewModel.DefaultExportPath;
        }
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            Mouse.OverrideCursor = Cursors.Wait;
            viewModel.ExportTasks(cards, dialog.FileName);
        }
        catch (Exception ex)
        {
            Mouse.OverrideCursor = null;
            Dialogs.Tell(this, "Export Not Saved", "The tasks could not be exported.\n\nCheck that the folder can be written to, then try again.", DialogTone.Error, ex.Message);
            return;
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }

        ShowStatusMessage($"{cards.Count} task{(cards.Count == 1 ? "" : "s")} exported to {Path.GetFileName(dialog.FileName)}. Open it, or use Import Tasks, in the other task file");
    }
}
