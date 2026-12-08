using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using KanbanApp.Services;
using KanbanApp.ViewModels;

namespace KanbanApp.Views;

// Add to, reword and prune the answers suggested for Waiting On. A column shows how many tasks
// on the board say each one now, since renaming rewords those tasks and deleting can clear them.
// Several can be picked and deleted together; Rename works on one.
public partial class ManageWaitingOnWindow : Window
{
    private readonly MainViewModel _viewModel;

    public ManageWaitingOnWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        AccessKeys.Bind(this);
        _viewModel = viewModel;
        Reload();
    }

    private void Reload(string? select = null)
    {
        var entries = _viewModel.WaitingOnEntries;
        EntryList.ItemsSource = entries;
        EmptyText.Visibility = entries.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EntryList.SelectedItem = select is null ? null : entries.FirstOrDefault(e => string.Equals(e.Text, select.Trim(), StringComparison.OrdinalIgnoreCase));
        if (EntryList.SelectedItem is not null) EntryList.ScrollIntoView(EntryList.SelectedItem);
    }

    private List<MainViewModel.WaitingOnEntry> Chosen() => EntryList.SelectedItems.OfType<MainViewModel.WaitingOnEntry>().ToList();

    // Several answers can be deleted at once; renaming takes exactly one.
    private void EntryList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var count = EntryList.SelectedItems.Count;
        DeleteButton.IsEnabled = count > 0;
        RenameButton.IsEnabled = count == 1;
    }

    private void EntryList_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete) Delete_Click(sender, e);
        else if (e.Key == Key.F2) Rename_Click(sender, e);
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new PromptWindow("Add to Waiting On List", "Who or what might a task be waiting on?") { Owner = this };
        if (dialog.ShowDialog() != true) return;

        if (!_viewModel.AddWaitingOnSuggestion(dialog.Value))
        {
            Dialogs.Tell(this, "Waiting On List", $"\"{dialog.Value}\" is already on the list.");
        }

        Reload(dialog.Value);
    }

    private void Rename_Click(object sender, RoutedEventArgs e)
    {
        if (Chosen() is not [var entry]) return;

        var dialog = new PromptWindow("Rename", entry.TaskCount == 0 ? "New wording" : $"New wording (also changes {TaskWord(entry.TaskCount)})", entry.Text, "Save and Close") { Owner = this };
        if (dialog.ShowDialog() != true || string.IsNullOrWhiteSpace(dialog.Value)) return;

        _viewModel.RenameWaitingOnSuggestion(entry.Text, dialog.Value);
        Reload(dialog.Value);
    }

    // Answers no task says go at once. When tasks still say any of them, one question covers them all.
    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        var chosen = Chosen();
        if (chosen.Count == 0) return;

        var texts = chosen.Select(entry => entry.Text).ToList();
        var tasks = chosen.Sum(entry => entry.TaskCount);
        if (tasks == 0)
        {
            _viewModel.DeleteWaitingOnSuggestions(texts, clearFromTasks: false);
            Reload();
            return;
        }

        var one = tasks == 1;
        var what = chosen.Count == 1 ? $"\"{chosen[0].Text}\"" : $"these {chosen.Count} answers";
        var it = chosen.Count == 1 ? "it" : "them";
        var answer = Dialogs.Show(this, new DialogMessage("Delete from Waiting On List",
            $"{Capitalised(TaskWord(tasks))} {(one ? "is" : "are")} still waiting on {what}. Clear {it} from {(one ? "that task" : "those tasks")} too?\n\n" +
            $"• Clear From {(one ? "Task" : "Tasks")}: {it} {(chosen.Count == 1 ? "leaves" : "leave")} the list and the {(one ? "task" : "tasks")}. Undo brings {it} back on the {(one ? "task" : "tasks")}.\n" +
            $"• Leave {(one ? "the Task" : "the Tasks")}: the {(one ? "task keeps" : "tasks keep")} {it}, so {(chosen.Count == 1 ? "it stays" : "an answer stays")} on this list for as long as a task says it.")
        {
            Tone = DialogTone.Question,
            Yes = one ? "Clear From Task" : "Clear From Tasks",
            No = one ? "Leave the Task" : "Leave the Tasks",
            Cancel = "Cancel",
        });
        if (answer == DialogChoice.Cancel) return;

        _viewModel.DeleteWaitingOnSuggestions(texts, clearFromTasks: answer == DialogChoice.Yes);
        Reload();
    }

    private static string TaskWord(int count) => count == 1 ? "1 task" : $"{count} tasks";

    private static string Capitalised(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
}
