using KanbanApp.Services;
using KanbanApp.ViewModels;

namespace KanbanApp.Tests;

// The next copy of a recurring task starts in the column the task left, so a category the user chose carries on; To Do
// only when that column is not known, is Done, or is gone.
[Collection(WpfCollection.Name)]
public sealed class RecurrenceColumnTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private MainViewModel OpenBoard() => new(new DatabaseService(_temp.File("board.db")));

    private static ColumnViewModel Column(MainViewModel board, string name) => board.Columns.Single(c => c.Name == name || c.DisplayName == name);

    private static CardViewModel AddWeekly(MainViewModel board, string column) =>
        board.AddCard("Water plants", Column(board, column), board.Projects.First(), "Normal", new DateTime(2026, 9, 7), null,
            true, "Weekly", null);

    private static void Move(MainViewModel board, CardViewModel card, string column) =>
        board.MoveCardCommand.Execute((card, Column(board, column)));

    [Fact]
    public void ATaskMovedToOnHold_StartsItsNextCopyInOnHold() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var card = AddWeekly(board, "To Do");
        Move(board, card, "On Hold");

        Move(board, card, "Done");

        var next = Assert.Single(Column(board, "On Hold").Cards);
        Assert.Equal(new DateTime(2026, 9, 14), next.DueDate);
        Assert.Empty(Column(board, "To Do").Cards);
    });

    [Fact]
    public void ATaskInAColumnYouAdded_StartsItsNextCopyThere_AndKeepsDoingSo() => wpf.Run(() =>
    {
        var board = OpenBoard();
        Assert.Null(board.AddColumn("Admin"));
        var card = AddWeekly(board, "Admin");

        Move(board, card, "Done");
        var second = Assert.Single(Column(board, "Admin").Cards);
        Move(board, second, "Done");

        var third = Assert.Single(Column(board, "Admin").Cards);
        Assert.Equal(new DateTime(2026, 9, 21), third.DueDate);
        Assert.Empty(Column(board, "To Do").Cards);
    });

    [Fact]
    public void ATaskFinishedFromToDo_StillStartsItsNextCopyInToDo() => wpf.Run(() =>
    {
        var board = OpenBoard();
        Move(board, AddWeekly(board, "To Do"), "Done");

        Assert.Single(Column(board, "To Do").Cards);
    });

    [Fact]
    public void ASkippedTask_StartsItsNextCopyInTheColumnItWasIn() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var card = AddWeekly(board, "In Progress");

        board.DeleteCard(card, spawnNextOccurrence: true);

        var next = Assert.Single(Column(board, "In Progress").Cards);
        Assert.NotSame(card, next);
        Assert.Equal(new DateTime(2026, 9, 14), next.DueDate);
    });

    [Fact]
    public void Done_AnUnknownColumn_OrOneThatIsGone_FallBackToToDo() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var toDo = Column(board, "To Do");

        Assert.Same(toDo, board.NextOccurrenceColumn(Column(board, "Done")));
        Assert.Same(toDo, board.NextOccurrenceColumn(null));
        Assert.Same(toDo, board.NextOccurrenceColumn(new ColumnViewModel(new KanbanApp.Models.KanbanColumn { Id = 999, Name = "Gone" }, System.Windows.Media.Brushes.White)));
        Assert.Same(Column(board, "Waiting"), board.NextOccurrenceColumn(Column(board, "Waiting")));
    });
}
