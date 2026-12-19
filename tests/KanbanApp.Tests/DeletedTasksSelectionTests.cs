using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;
using KanbanApp.Models;

namespace KanbanApp.Tests;

// Deleted Tasks: several tasks selected at once, then brought back or erased together, after one question.
[Collection(WpfCollection.Name)]
public sealed class DeletedTasksSelectionTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private MainViewModel BoardWithDeleted(params string[] titles)
    {
        var board = new MainViewModel(new DatabaseService(_temp.File("board.db")));
        foreach (var title in titles)
            board.DeleteCard(board.AddCard(title, board.ToDoColumn!, board.Projects.First(), "Normal", null, null, false, null, null));
        return board;
    }

    [Fact]
    public void SelectAll_ThenPermanentlyDelete_ErasesEveryTask() => wpf.Run(() =>
    {
        var board = BoardWithDeleted("One", "Two", "Three");
        var window = new DeletedTasksWindow(board, board.GetDeletedCards());
        Assert.False(window.PermanentlyDeleteButton.IsEnabled);         // nothing selected yet
        Assert.False(window.ReactivateButton.IsEnabled);

        window.DeletedList.SelectAll();
        Assert.True(window.PermanentlyDeleteButton.IsEnabled);
        Assert.Equal("3 of 3 selected", window.SelectedCountText.Text);

        window.PermanentlyDelete([.. window.DeletedList.SelectedItems.Cast<DeletedCardInfo>()]);
        Assert.Empty(board.GetDeletedCards());
        Assert.Equal(System.Windows.Visibility.Visible, window.EmptyStateText.Visibility);
        Assert.False(window.SelectAllButton.IsEnabled);
        window.Close();
    });

    [Fact]
    public void SeveralSelected_ComeBackTogether_AndTheRestStay() => wpf.Run(() =>
    {
        var board = BoardWithDeleted("One", "Two", "Three");
        var window = new DeletedTasksWindow(board, board.GetDeletedCards());
        Assert.Equal(System.Windows.Controls.SelectionMode.Extended, window.DeletedList.SelectionMode);
        var items = window.DeletedList.Items.Cast<DeletedCardInfo>().ToList();
        window.DeletedList.SelectedItems.Add(items.Single(i => i.Title == "One"));
        window.DeletedList.SelectedItems.Add(items.Single(i => i.Title == "Three"));
        Assert.Equal("2 of 3 selected", window.SelectedCountText.Text);

        window.Reactivate([.. window.DeletedList.SelectedItems.Cast<DeletedCardInfo>()]);
        Assert.Equal(["Two"], board.GetDeletedCards().Select(d => d.Title));
        Assert.Equal(["One", "Three"], board.ToDoColumn!.Cards.Select(c => c.Title).Order());
        window.Close();
    });

    [Fact]
    public void TheQuestion_NamesOneTask_OrCountsSeveral()
    {
        Assert.StartsWith("Permanently delete \"Plan\"?", RecoverableTaskPrompts.PermanentDeleteMessage(["Plan"]).ToString());

        var many = RecoverableTaskPrompts.PermanentDeleteMessage([.. Enumerable.Range(1, 10).Select(i => $"Task {i}")]).ToString();
        Assert.StartsWith("Permanently delete these 10 tasks?", many);
        Assert.Contains("Task 8", many);
        Assert.DoesNotContain("Task 9", many);
        Assert.Contains("...and 2 more", many);
        Assert.Contains("cannot be undone", many);
    }

    [Fact]
    public void ArchivedTasks_SelectSeveral_ThenReactivateOrErase() => wpf.Run(() =>
    {
        var board = new MainViewModel(new DatabaseService(_temp.File("archive.db")));
        foreach (var title in new[] { "One", "Two", "Three" })
            board.MoveCardCommand.Execute((board.AddCard(title, board.ToDoColumn!, board.Projects.First(), "Normal", null, null, false, null, null), board.DoneColumn!));
        board.ArchiveDoneTasks();
        var window = new ArchivedTasksWindow(board, board.GetArchivedCards());
        Assert.Equal(System.Windows.Controls.SelectionMode.Extended, window.ArchivedList.SelectionMode);
        Assert.False(window.PermanentlyDeleteButton.IsEnabled);

        var items = window.ArchivedList.Items.Cast<ArchivedCardInfo>().ToList();
        window.ArchivedList.SelectedItems.Add(items.Single(i => i.Title == "Two"));
        Assert.Equal("1 of 3 selected", window.SelectedCountText.Text);
        window.Reactivate([.. window.ArchivedList.SelectedItems.Cast<ArchivedCardInfo>()]);
        Assert.Equal(["Two"], board.ToDoColumn!.Cards.Select(c => c.Title));

        window.ArchivedList.SelectAll();
        Assert.Equal("2 of 2 selected", window.SelectedCountText.Text);
        window.PermanentlyDelete([.. window.ArchivedList.SelectedItems.Cast<ArchivedCardInfo>()]);
        Assert.Empty(board.GetArchivedCards());
        Assert.False(window.SelectAllButton.IsEnabled);
        window.Close();
    });
}
