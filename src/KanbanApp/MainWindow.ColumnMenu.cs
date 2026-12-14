using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using KanbanApp.ViewModels;

namespace KanbanApp;

// Right-click a column's name - on the plain board, a block or a column in a lane - to hide that column, or to show one
// hidden before (MainViewModel.HiddenColumns.cs). Every hidden column is listed on every column's menu, so any name that
// shows brings the others back.
public partial class MainWindow
{
    private void ColumnHeader_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: ColumnViewModel shown } target || DataContext is not MainViewModel viewModel) return;

        var column = RealColumn(shown);
        var menu = new ContextMenu { PlacementTarget = target, Placement = PlacementMode.MousePoint };
        AddMenuItem(menu, $"_Hide {MenuText(column.DisplayName)}", () => HideColumn(viewModel, column), isEnabled: viewModel.CanHideColumn(column));

        var hidden = viewModel.HiddenColumns;
        AddColumnExport(menu, shown, viewModel);

        if (hidden.Count > 0)
        {
            menu.Items.Add(new Separator());
            foreach (var other in hidden) AddMenuItem(menu, $"Show {MenuText(other.DisplayName)}", () => viewModel.ShowColumn(other));
            if (hidden.Count > 1) AddMenuItem(menu, "Show _All Columns", viewModel.ShowAllColumns);
        }

        menu.IsOpen = true;
        e.Handled = true;
    }

    private void HideColumn(MainViewModel viewModel, ColumnViewModel column)
    {
        viewModel.HideColumn(column);
        if (column.IsHidden) ShowStatus($"{column.DisplayName} is hidden, with its tasks kept. Right-click any column's name to show it again.");
    }
}
