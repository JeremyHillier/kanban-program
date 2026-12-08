using KanbanApp.Models;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp.Tests;

// A task that depends on a task still open can't be finished, whichever way it is tried; the board is told why.
[Collection(WpfCollection.Name)]
public sealed class BlockedDoneTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    // "Send invoice" depends on "Get sign-off", which is still open.
    private (MainViewModel Board, CardViewModel Waiting, CardViewModel Blocker, List<CardViewModel> Refused) Board()
    {
        var board = new MainViewModel(new DatabaseService(_temp.File("board.db")));
        var toDo = board.Columns.First();
        var waiting = board.AddCard("Send invoice", toDo, board.Projects.First(), "Normal", null, null, false, null, null);
        var blocker = board.AddCard("Get sign-off", toDo, board.Projects.First(), "Normal", null, null, false, null, null);
        board.SetCardLinks(waiting, [CardLinkRules.FromPerspective(waiting.Id, RelationType.DependsOn, blocker.Id)]);
        var refused = new List<CardViewModel>();
        board.DoneRefused += refused.Add;
        return (board, waiting, blocker, refused);
    }

    [Fact]
    public void ABlockedTask_IsRefusedDone_AndTheBoardIsToldWhy() => wpf.Run(() =>
    {
        var (board, waiting, _, refused) = Board();

        board.MoveCardCommand.Execute((waiting, board.DoneColumn!));

        Assert.Contains(waiting, board.Columns.First().Cards);
        Assert.Empty(board.DoneColumn!.Cards);
        Assert.Equal([waiting], refused);
        var message = board.DoneRefusedMessage(refused);
        Assert.Contains("\"Send invoice\" can't be marked Done yet", message);
        Assert.Contains("\"Get sign-off\"", message);
    });

    [Fact]
    public void OnceTheTaskItWaitsOnIsDone_ItCanBeFinished() => wpf.Run(() =>
    {
        var (board, waiting, blocker, refused) = Board();

        board.MoveCardCommand.Execute((blocker, board.DoneColumn!));
        board.MoveCardCommand.Execute((waiting, board.DoneColumn!));

        Assert.Contains(waiting, board.DoneColumn!.Cards);
        Assert.Empty(refused);
    });

    [Fact]
    public void AGroupMovedToDone_MovesTheOthers_AndReturnsOnlyThem() => wpf.Run(() =>
    {
        var (board, waiting, blocker, refused) = Board();
        var free = board.AddCard("File receipts", board.Columns.First(), board.Projects.First(), "Normal", null, null, false, null, null);

        var moved = board.MoveCards([waiting, free], board.DoneColumn!);

        Assert.Equal([free], moved);
        Assert.Contains(waiting, board.Columns.First().Cards);
        Assert.Equal([waiting], refused);
        _ = blocker;
    });

    [Fact]
    public void ABlockedRecurringTask_CreatesNoNextCopy() => wpf.Run(() =>
    {
        var board = new MainViewModel(new DatabaseService(_temp.File("board.db")));
        var toDo = board.Columns.First();
        var weekly = board.AddCard("Weekly report", toDo, board.Projects.First(), "Normal", DateTime.Today, null, true, "Weekly", null);
        var blocker = board.AddCard("Get figures", toDo, board.Projects.First(), "Normal", null, null, false, null, null);
        board.SetCardLinks(weekly, [CardLinkRules.FromPerspective(weekly.Id, RelationType.DependsOn, blocker.Id)]);

        board.MoveCardCommand.Execute((weekly, board.DoneColumn!));

        Assert.Equal(2, toDo.Cards.Count);
        Assert.True(weekly.HasNextOccurrence);
    });

    [Fact]
    public void TheMessageForSeveral_ListsEach() => wpf.Run(() =>
    {
        var (board, waiting, blocker, _) = Board();
        board.SetCardLinks(blocker, [CardLinkRules.FromPerspective(blocker.Id, RelationType.Blocks, waiting.Id),
            CardLinkRules.FromPerspective(blocker.Id, RelationType.DependsOn,
                board.AddCard("Call client", board.Columns.First(), board.Projects.First(), "Normal", null, null, false, null, null).Id)]);

        var message = board.DoneRefusedMessage([waiting, blocker]);

        Assert.StartsWith("2 tasks can't be marked Done yet", message);
        Assert.Contains("\"Get sign-off\" is waiting on \"Call client\"", message);
    });

    [Theory]
    [InlineData(new[] { "A" }, "\"A\"")]
    [InlineData(new[] { "A", "B" }, "\"A\" and \"B\"")]
    [InlineData(new[] { "A", "B", "C" }, "\"A\", \"B\" and \"C\"")]
    public void Titles_AreQuoted_AndJoined(string[] titles, string expected) =>
        Assert.Equal(expected, MainViewModel.QuoteTitles(titles));

    [Fact]
    public void TheTaskWindow_KnowsWhatItWaitsOn_FromItsOwnLinks() => wpf.Run(() =>
    {
        DropFileForNewTaskTests.EnsureAppResources();
        var (board, waiting, blocker, _) = Board();

        Assert.Equal(["Get sign-off"], new AddTaskWindow(board, waiting, board.Columns.First()).OpenTasksThisWaitsOn());
        Assert.Empty(new AddTaskWindow(board, blocker, board.Columns.First()).OpenTasksThisWaitsOn());
    });
}
