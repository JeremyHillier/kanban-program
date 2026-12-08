using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using KanbanApp.Converters;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp.Tests;

// Hiding columns (right-click a column's name): what leaves the board, what stays a column, and what the file keeps.
[Collection(WpfCollection.Name)]
public sealed class HiddenColumnTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private MainViewModel OpenBoard() => new(new DatabaseService(_temp.File("board.db")));

    private static List<string> Shown(MainViewModel board) => [.. board.ShownColumns.Cast<ColumnViewModel>().Select(c => c.DisplayName)];

    private static List<string> Blocks(MainViewModel board) => [.. board.BlockColumns.Cast<ColumnViewModel>().Select(c => c.DisplayName)];

    private static CardViewModel AddTo(MainViewModel board, string title, ColumnViewModel column) =>
        board.AddCard(title, column, null, "Normal", null, null, false, null, null);

    [Fact]
    public void AHiddenColumn_LeavesTheBoardAndTheBlocks_ButKeepsItsTasks() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var waiting = board.WaitingColumn!;
        var task = AddTo(board, "Call back", waiting);

        board.HideColumn(waiting);

        Assert.Equal(["To Do", "In Progress", "On Hold", "Done"], Shown(board));
        Assert.Equal(["To Do", "In Progress", "On Hold"], Blocks(board));
        Assert.Equal(3, board.BlockCount);
        Assert.Equal([0], board.BlockCrossRows);
        Assert.Equal(5, board.Columns.Count);          // still a column
        Assert.Contains(task, waiting.Cards);
        Assert.Equal([waiting], board.HiddenColumns);
    });

    [Fact]
    public void TheColumnsLeft_ShareTheRoom() => wpf.Run(() =>
    {
        var board = OpenBoard();
        board.SetBoardWidth(2001);
        Assert.Equal(388, board.EffectiveColumnWidth);  // 2000 / 5 - 12

        board.HideColumn(board.OnHoldColumn!);
        Assert.Equal(488, board.EffectiveColumnWidth);  // 2000 / 4 - 12
    });

    [Fact]
    public void WhichColumnsAreHidden_IsKeptInTheFile_AndShowingThemBringsThemBack() => wpf.Run(() =>
    {
        var board = OpenBoard();
        board.HideColumn(board.OnHoldColumn!);
        board.HideColumn(board.DoneColumn!);

        var reopened = OpenBoard();
        Assert.Equal(["To Do", "In Progress", "Waiting"], Shown(reopened));
        Assert.False(reopened.IsDoneShownInBlocks);
        Assert.Equal(0, reopened.BlocksDoneSlotWidth);   // the blocks take Done's strip

        reopened.ShowColumn(reopened.OnHoldColumn!);
        Assert.Equal(["To Do", "In Progress", "On Hold", "Waiting"], Shown(reopened));

        reopened.ShowAllColumns();
        Assert.Equal(5, Shown(reopened).Count);
        Assert.True(reopened.IsDoneShownInBlocks);
        Assert.Equal(5, Shown(OpenBoard()).Count);
    });

    [Fact]
    public void TheLastColumnShowing_CannotBeHidden() => wpf.Run(() =>
    {
        var board = OpenBoard();
        foreach (var column in board.Columns.ToList()) board.HideColumn(column);

        Assert.Equal(["Done"], Shown(board));
        Assert.False(board.CanHideColumn(board.DoneColumn!));
    });

    [Fact]
    public void AFileWithEveryColumnHidden_ShowsThemAll() => wpf.Run(() =>
    {
        var db = new DatabaseService(_temp.File("board.db"));
        var board = new MainViewModel(db);
        db.SetSetting("HiddenColumns", string.Join(",", board.Columns.Select(c => c.Id)));

        Assert.Equal(5, Shown(OpenBoard()).Count);
        Assert.Equal([3, 7], MainViewModel.ParseColumnIds(" 3, x,,7 ").Order());
        Assert.Empty(MainViewModel.ParseColumnIds(null));
    });

    [Fact]
    public void TasksInAHiddenColumn_AreNeverPicked() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var seen = AddTo(board, "Seen", board.ToDoColumn!);
        var unseen = AddTo(board, "Unseen", board.WaitingColumn!);
        unseen.IsSelected = true;

        board.HideColumn(board.WaitingColumn!);
        Assert.False(unseen.IsSelected);

        board.SelectAllVisible();
        Assert.Equal([seen], board.SelectedCards);
        Assert.False(unseen.IsSelected);
    });

    [Fact]
    public void TasksCanStillBeMovedToAHiddenColumn() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var task = AddTo(board, "Later", board.ToDoColumn!);
        board.HideColumn(board.OnHoldColumn!);

        board.MoveCards([task], board.OnHoldColumn!);

        Assert.Contains(task, board.OnHoldColumn!.Cards);
    });

    [Fact]
    public void ARemovedHiddenColumn_IsForgotten_SoAColumnAddedLaterShows() => wpf.Run(() =>
    {
        var board = OpenBoard();
        Assert.Null(board.AddColumn("Review"));
        var review = board.Columns.Single(c => c.DisplayName == "Review");
        board.HideColumn(review);
        Assert.Equal(4, board.BlockCount);

        board.RemoveColumn(review);
        Assert.Null(board.AddColumn("Check"));

        Assert.Contains("Check", Shown(board));
        Assert.Contains("Check", Shown(OpenBoard()));
    });

    [Fact]
    public void Swimlanes_LeaveAHiddenColumnOut() => wpf.Run(() =>
    {
        var board = OpenBoard();
        board.SetSwimlaneMode(SwimlaneMode.Project);
        board.HideColumn(board.InProgressColumn!);

        Assert.NotEmpty(board.Lanes);
        Assert.All(board.Lanes, lane => Assert.Equal(["To Do", "On Hold", "Waiting", "Done"], lane.Columns.Select(c => c.DisplayName)));
    });
}

// The crosses between rows of blocks when added columns make more than two rows: where the lines between rows are, where
// each cross sits, what dragging one moves, and what the file keeps.
public sealed class BlockRowRulesTests
{
    private static void Near(double[] expected, IReadOnlyList<double> actual)
    {
        Assert.Equal(expected.Length, actual.Count);
        for (var i = 0; i < expected.Length; i++) Assert.Equal(expected[i], actual[i], 9);
    }

    [Fact]
    public void EachLine_IsWhereItsShareSays_OrSharesOutTheRoomBelowTheOneAbove()
    {
        Assert.Equal([320, 560], BoardBlocks.Boundaries(3, 800, [0.4, 0.7]));
        Assert.Equal([400, 600], BoardBlocks.Boundaries(3, 800, [0.5]));          // as before: the rows below the first even
        Assert.Equal([200, 500, 650], BoardBlocks.Boundaries(4, 800, [0.25, 0.625]));
        Assert.Equal([320, 240, 240], BoardBlocks.RowHeights(3, 800, [0.4, 0.7]));
    }

    [Fact]
    public void EveryRow_KeepsItsMinimum_AndTooLittleRoomMakesThemEven()
    {
        Assert.Equal([120, 240], BoardBlocks.Boundaries(3, 800, [0.01, 0.02]));
        Assert.Equal([560, 680], BoardBlocks.Boundaries(3, 800, [0.99, 0.99]));
        Assert.Equal([100, 200], BoardBlocks.Boundaries(3, 300, [0.9, 0.95]));     // under three minimums: even
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(2, 1)]   // one under two blocks side by side, for the width
    [InlineData(4, 1)]
    [InlineData(5, 2)]
    [InlineData(6, 2)]
    [InlineData(9, 4)]
    public void ThereIsACross_OnEachLineBetweenRows(int blocks, int crosses) =>
        Assert.Equal(crosses, BoardBlocks.CrossCount(blocks));

    [Fact]
    public void EachCross_SitsOnItsOwnLine()
    {
        Assert.Equal(new Point(480, 300), BoardBlocks.CrossLocation(0, 6, 1000, 800, 0.5, [0.4, 0.7]));   // 320 - 6 - 14
        Assert.Equal(new Point(480, 540), BoardBlocks.CrossLocation(1, 6, 1000, 800, 0.5, [0.4, 0.7]));   // 560 - 6 - 14
        Assert.Equal(new Point(480, 780), BoardBlocks.CrossLocation(0, 2, 1000, 800, 0.5, [0.5]));        // under two blocks

        var converter = new BlockCrossPlacementConverter();
        Assert.Equal(new Thickness(480, 540, 0, 0),
            converter.Convert([1000.0, 800.0, 0.5, new[] { 0.4, 0.7 }, 6, 1], typeof(Thickness), null!, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void DraggingALowerCross_MovesOnlyItsLine_BetweenTheLinesBesideIt()
    {
        (double, IReadOnlyList<double>) atStart = (0.5, [0.4, 0.7]);

        var (x, splits) = BoardBlocks.DragCross(1, atStart, new Vector(0, -80), false, 1000, 800, 6);
        Assert.Equal(0.5, x);
        Near([0.4, 0.6], splits);

        (_, splits) = BoardBlocks.DragCross(1, atStart, new Vector(0, -500), false, 1000, 800, 6);
        Near([0.4, 440.0 / 800], splits);     // a row's minimum below the line above
        (_, splits) = BoardBlocks.DragCross(1, atStart, new Vector(0, 500), false, 1000, 800, 6);
        Near([0.4, 680.0 / 800], splits);     // a row's minimum above the bottom

        (x, splits) = BoardBlocks.DragCross(1, atStart, new Vector(100, -30), true, 1000, 800, 6);
        Assert.Equal(0.6, x, 9);               // Shift: across only, for every row
        Near([0.4, 0.7], splits);
    }

    [Fact]
    public void DraggingTheTopCross_LeavesTheRowsBelowWhereTheyAre()
    {
        var (_, splits) = BoardBlocks.DragCross(0, (0.5, [0.5]), new Vector(0, -100), false, 1000, 800, 6);
        Near([0.375, 0.75], splits);         // the second line was at 600, sharing out the rest, and stays there
    }

    [Fact]
    public void SharesForRowsNotOnTheBoard_AreKept()
    {
        var (_, splits) = BoardBlocks.DragCross(0, (0.5, [0.4, 0.7, 0.85]), new Vector(0, 40), false, 1000, 800, 4);
        Near([0.45, 0.7, 0.85], splits);
    }

    [Theory]
    [InlineData(null, new double[0])]
    [InlineData("0.6;0.8", new[] { 0.6, 0.8 })]
    [InlineData("0.6;abc;0.8", new[] { 0.6 })]
    [InlineData("0.6;0.99", new[] { 0.6 })]
    public void SavedLowerLines_AreReadBack_UpToTheFirstThatIsNotAShare(string? text, double[] expected) =>
        Assert.Equal(expected, MainViewModel.ParseLowerSplits(text));
}

[Collection(WpfCollection.Name)]
public sealed class BlockRowLayoutTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private MainViewModel OpenBoard() => new(new DatabaseService(_temp.File("board.db")));

    [Fact]
    public void ThePanel_PutsEachRowBetweenItsLines() => wpf.Run(() =>
    {
        var panel = new BlockGridPanel { SplitX = 0.5, RowSplits = [0.4, 0.7] };
        for (var i = 0; i < 6; i++) panel.Children.Add(new Border());
        panel.Measure(new Size(1000, 800));
        panel.Arrange(new Rect(0, 0, 1000, 800));

        Assert.Equal(new Rect(0, 320, 500, 240), LayoutInformation.GetLayoutSlot(panel.Children[2] as FrameworkElement));
        Assert.Equal(new Rect(500, 560, 500, 240), LayoutInformation.GetLayoutSlot(panel.Children[5] as FrameworkElement));
    });

    [Fact]
    public void TheLinesBelowTheFirst_AreKeptInTheFileToo_AndADoubleClickPutsThemBack() => wpf.Run(() =>
    {
        var board = OpenBoard();
        board.BlocksRowSplits = [0.4, 0.7];
        Assert.Equal(0.4, board.BlocksSplitY);
        Assert.Equal([0.5], OpenBoard().BlocksRowSplits.ToArray());    // not until the drag ends

        board.SaveBlocksSplit();
        Assert.Equal([0.4, 0.7], OpenBoard().BlocksRowSplits.ToArray());

        board.ResetBlocksSplit();
        Assert.Equal([0.5], OpenBoard().BlocksRowSplits.ToArray());
    });

    [Fact]
    public void AddingColumns_AddsACrossForEachNewRow() => wpf.Run(() =>
    {
        var board = OpenBoard();
        Assert.Equal([0], board.BlockCrossRows);
        Assert.Null(board.AddColumn("Review"));
        Assert.Null(board.AddColumn("Check"));

        Assert.Equal(6, board.BlockCount);
        Assert.Equal([0, 1], board.BlockCrossRows);
    });
}
