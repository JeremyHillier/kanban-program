using System.Windows;
using System.Windows.Controls;

namespace KanbanApp.Views;

// Waiting On sits on the Main tab under Category. It shows when the chosen category is Waiting, or when the task already waits
// on something (a task in any column can), so words in it are never out of sight. Typing never hides it: only opening the
// window, choosing a category or switching view decides, so clearing the box does not pull it away mid-edit. The simple view
// leaves it out, as it leaves Category out; the box keeps its words and is still saved.
public partial class AddTaskWindow
{
    private void CategoryComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => RefreshWaitingOnRow();

    internal bool IsWaitingChosen =>
        _viewModel?.WaitingColumn is { } waiting && ReferenceEquals(CategoryComboBox.SelectedItem, waiting);

    private void RefreshWaitingOnRow()
    {
        if (WaitingOnRow is null || WaitingOnTextBox is null) return;
        var wanted = !_simplified && (IsWaitingChosen || !string.IsNullOrWhiteSpace(WaitingOnTextBox.Text));
        WaitingOnRow.Visibility = wanted ? Visibility.Visible : Visibility.Collapsed;
    }
}
