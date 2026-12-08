using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp.Tests;

// Waiting On sits under Category on the Main tab and shows for a task in Waiting, or one already waiting on something.
[Collection(WpfCollection.Name)]
public sealed class WaitingOnRowTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private MainViewModel OpenBoard()
    {
        DropFileForNewTaskTests.EnsureAppResources();
        return new(new DatabaseService(_temp.File("board.db")));
    }

    // The logical tree, which exists before the window is shown (the visual one does not).
    private static bool Inside(DependencyObject page, DependencyObject element)
    {
        for (var parent = LogicalTreeHelper.GetParent(element); parent is not null; parent = LogicalTreeHelper.GetParent(parent))
        {
            if (ReferenceEquals(parent, page)) return true;
        }
        return false;
    }

    [Fact]
    public void WaitingOn_IsOnTheMainPage_UnderCategory() => wpf.Run(() =>
    {
        var window = new AddTaskWindow(OpenBoard());

        Assert.True(Inside(window.FormScrollViewer, window.WaitingOnTextBox));
        Assert.False(Inside(window.SecondaryScrollViewer, window.WaitingOnTextBox));
        Assert.Equal(Grid.GetColumn(window.CategoryComboBox), Grid.GetColumn(window.WaitingOnRow));
        Assert.Equal(Grid.GetRow(window.CategoryComboBox) + 1, Grid.GetRow(window.WaitingOnRow));
    });

    [Fact]
    public void ANewTask_ShowsWaitingOn_OnlyWhileWaitingIsChosen() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var window = new AddTaskWindow(board);
        Assert.Equal(Visibility.Collapsed, window.WaitingOnRow.Visibility);

        window.CategoryComboBox.SelectedItem = board.WaitingColumn;
        Assert.Equal(Visibility.Visible, window.WaitingOnRow.Visibility);

        window.CategoryComboBox.SelectedItem = board.Columns.First();
        Assert.Equal(Visibility.Collapsed, window.WaitingOnRow.Visibility);
    });

    [Fact]
    public void ATaskAlreadyWaitingOnSomething_ShowsIt_InAnyCategory_AndClearingItDoesNotHideIt() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var toDo = board.Columns.First();
        var card = board.AddCard("Order parts", toDo, board.Projects.First(), "High", null, null, false, null, null);
        board.SetCardWaitingOn(card, "Sam's quote");

        var window = new AddTaskWindow(board, card, toDo);
        Assert.Equal(Visibility.Visible, window.WaitingOnRow.Visibility);
        Assert.Equal("Sam's quote", window.WaitingOnTextBox.Text);

        window.WaitingOnTextBox.Text = string.Empty;
        Assert.Equal(Visibility.Visible, window.WaitingOnRow.Visibility);
    });

    [Fact]
    public void AnEditedTaskInWaiting_ShowsIt_AndTheSimpleViewLeavesItOut() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var card = board.AddCard("Order parts", board.WaitingColumn!, board.Projects.First(), "High", null, null, false, null, null);

        var window = new AddTaskWindow(board, card, board.WaitingColumn!);
        Assert.Equal(Visibility.Visible, window.WaitingOnRow.Visibility);

        window.ViewModeButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert.Equal(Visibility.Collapsed, window.WaitingOnRow.Visibility);

        window.ViewModeButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert.Equal(Visibility.Visible, window.WaitingOnRow.Visibility);
    });
}
