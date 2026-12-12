using System.Windows.Controls;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp.Tests;

// A move button on the cards for each column the user added, switched on and off in Settings > Card buttons like the
// standard ones; Skip for a repeating task; and a plain click that picks one card for the Delete key.
[Collection(WpfCollection.Name)]
public sealed class AddedColumnButtonsTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private MainViewModel OpenBoard() => new(new DatabaseService(_temp.File("board.db")));

    private static ColumnViewModel Column(MainViewModel board, string name) => board.Columns.Single(c => c.DisplayName == name);

    [Fact]
    public void AnAddedColumn_GetsAMoveButton_WithALetterOfItsOwn_AfterTheStandardOnes() => wpf.Run(() =>
    {
        var board = OpenBoard();
        Assert.Equal(0, board.AddedMoveButtonCount);

        Assert.Null(board.AddColumn("Review"));
        Assert.Null(board.AddColumn("Testing"));

        Assert.Equal(["T", "P", "H", "W", "R", "E"], board.Columns.Where(c => c.Name != "Done").Select(c => c.QuickLetter));
        Assert.Equal(2, board.AddedMoveButtonCount);
        Assert.Same(Column(board, "Review"), board.AddedMoveButtons[0].Column);
        Assert.Same(Column(board, "Testing"), board.AddedMoveButtons[1].Column);
        Assert.True(board.AddedMoveButtons[0].IsShown);
        Assert.NotNull(board.AddedMoveButtons[0].Brush);
        Assert.Null(board.AddedMoveButtons[2].Column);
        Assert.False(board.AddedMoveButtons[2].IsShown);
        Assert.Equal("Move to Review", board.AddedMoveButtons[0].Column!.MoveToolTip);
    });

    [Fact]
    public void EachAddedButton_CanBeSwitchedOff_AndTheChoiceIsKeptInTheTaskFile() => wpf.Run(() =>
    {
        var board = OpenBoard();
        Assert.Null(board.AddColumn("Review"));
        Assert.Null(board.AddColumn("Testing"));
        var review = Column(board, "Review");

        board.SetMoveButtonShown(review, false);

        Assert.False(board.AddedMoveButtons[0].IsShown);
        Assert.True(board.AddedMoveButtons[1].IsShown);
        Assert.Equal(1, board.AddedMoveButtonCount);
        Assert.Contains(CardPartsShown.MovePrefix + review.Name, board.HiddenCardParts);

        var reopened = OpenBoard();
        Assert.False(reopened.AddedMoveButtons[0].IsShown);
        Assert.True(reopened.AddedMoveButtons[1].IsShown);
    });

    [Fact]
    public void TheFootRow_StaysWhileAnAddedButtonShows_EvenWithTheStandardOnesOff() => wpf.Run(() =>
    {
        var board = OpenBoard();
        Assert.Null(board.AddColumn("Review"));

        board.SetHiddenCardParts(string.Join(",", CardPartsShown.FootParts));
        Assert.True(board.ShowCardFootButtons);

        board.SetMoveButtonShown(Column(board, "Review"), false);
        Assert.False(board.ShowCardFootButtons);
    });

    [Fact]
    public void RemovingAColumn_MovesTheOthersButtonsUp() => wpf.Run(() =>
    {
        var board = OpenBoard();
        Assert.Null(board.AddColumn("Review"));
        Assert.Null(board.AddColumn("Testing"));

        board.RemoveColumn(Column(board, "Review"));

        Assert.Same(Column(board, "Testing"), board.AddedMoveButtons[0].Column);
        Assert.Equal("T", Column(board, "To Do").QuickLetter);
        Assert.Equal(1, board.AddedMoveButtonCount);
    });

    [Fact]
    public void HiddenMoves_SaveAndLoad_AlongsideTheOtherParts() 
    {
        var parts = CardPartsShown.Parse(" Goal , MoveTo:Custom 7, MoveTo: ,NoSuchPart");

        Assert.False(parts.ShowsMoveTo("Custom 7"));
        Assert.True(parts.ShowsMoveTo("Custom 8"));
        Assert.Equal("Goal,MoveTo:Custom 7", parts.Serialize());
        Assert.Equal("Goal", parts.WithMoveTo("Custom 7", true).Serialize());
        Assert.Equal("Goal,EmailButton,MoveTo:Custom 7", parts.With(CardPart.EmailButton, false).Serialize());
    }

    [Fact]
    public void Settings_ListsTheButtonsTopToBottom_InTwoColumns_MovesFirst() => wpf.Run(() =>
    {
        DropFileForNewTaskTests.EnsureAppResources();
        var board = OpenBoard();
        Assert.Null(board.AddColumn("Review"));
        var window = new SettingsWindow(board);

        var boxes = window.CardButtonsGrid.Children.OfType<CheckBox>().ToList();
        Assert.Equal(["Move to To Do", "Move to In Progress", "Move to On Hold", "Move to Waiting", "Move to Review",
            "Mark Done", "Delete", "Flag button", "Email button", "Calendar button"], boxes.Select(b => b.Content));
        Assert.Equal([0, 0, 0, 0, 0, 1, 1, 1, 1, 1], boxes.Select(Grid.GetColumn));
        Assert.Equal([0, 1, 2, 3, 4, 0, 1, 2, 3, 4], boxes.Select(Grid.GetRow));

        boxes[4].IsChecked = false;
        Assert.False(board.AddedMoveButtons[0].IsShown);
        // Not closed: after a change, Close asks about unsaved changes in a modal prompt, which would wait forever.
    });

    [Fact]
    public void Skip_DropsThisOne_PutsTheNextOneInTheSameColumn_AndUndoesAsOneStep() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var onHold = Column(board, "On Hold");
        var card = board.AddCard("Water plants", onHold, board.Projects.First(), "Normal", new DateTime(2026, 9, 7), null, true, "Weekly", null);
        var id = card.Id;

        board.SkipOccurrence(card);

        var next = Assert.Single(onHold.Cards);
        Assert.NotEqual(id, next.Id);
        Assert.Equal(new DateTime(2026, 9, 14), next.DueDate);
        Assert.StartsWith("Skip", board.UndoDescription);

        board.Undo();
        Assert.Equal(id, Assert.Single(onHold.Cards).Id);
    });

    [Fact]
    public void Skip_DoesNothing_ToATaskThatDoesNotRepeat() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var toDo = Column(board, "To Do");
        var card = board.AddCard("Once", toDo, board.Projects.First(), "Normal", null, null, false, null, null);

        board.SkipOccurrence(card);

        Assert.Same(card, Assert.Single(toDo.Cards));
    });

    [Fact]
    public void APlainClick_PicksJustThatCard_AndTheCountShowsFromTwo() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var toDo = Column(board, "To Do");
        var a = board.AddCard("A", toDo, board.Projects.First(), "Normal", null, null, false, null, null);
        var b = board.AddCard("B", toDo, board.Projects.First(), "Normal", null, null, false, null, null);
        board.ToggleCardSelection(a);
        board.ToggleCardSelection(b);
        Assert.True(board.ShowSelectedCount);

        board.SelectOnlyCard(a);

        Assert.True(a.IsSelected);
        Assert.False(b.IsSelected);
        Assert.Equal(1, board.SelectedCardCount);
        Assert.False(board.ShowSelectedCount);
    });
}
