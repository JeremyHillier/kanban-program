using System.IO;
using ClosedXML.Excel;
using KanbanApp.Models;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;
using Microsoft.Data.Sqlite;

namespace KanbanApp.Tests;

// Next Actions: what to do next on a task, kept, searched, shared and carried over as the notes are.
[Collection(WpfCollection.Name)]
public sealed class NextActionsTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private MainViewModel OpenBoard(string name = "board.db") => new(new DatabaseService(_temp.File(name)));

    private static List<CardViewModel> All(MainViewModel board) => board.Columns.SelectMany(c => c.Cards).ToList();

    private static CardViewModel Add(MainViewModel board, string? next = "Ring Sam\nBook the room", bool recurring = false) =>
        board.AddCard("Plan the day", board.ToDoColumn!, board.Projects.First(), "Normal", recurring ? DateTime.Today : null, null, recurring, recurring ? "Daily" : null, null,
            notes: "Forty people", nextActions: next);

    private static void Edit(MainViewModel board, CardViewModel card, string? next) =>
        board.EditCard(card, card.Title, board.ToDoColumn!, board.Projects.First(), "Normal", null, null, false, null, null, null, null, card.Notes, null, false,
            null, null, null, null, null, nextActions: next);

    [Fact]
    public void TheyAreKept_AndOnlyATaskWithSome_RaisesTheFileFormat() => wpf.Run(() =>
    {
        Add(OpenBoard(), next: "  ");
        Assert.True(new DatabaseService(_temp.File("board.db")).FileFormatAtOpen < DatabaseService.NextActionsFileFormat);

        Add(OpenBoard());

        Assert.Equal([null, "Ring Sam\nBook the room"], All(OpenBoard()).Select(c => c.NextActions));
        Assert.Equal(DatabaseService.NextActionsFileFormat, new DatabaseService(_temp.File("board.db")).FileFormatAtOpen);
    });

    [Fact]
    public void AnEditThatDoesNotMentionThem_LeavesThem_EmptyClears_AndUndoBringsThemBack() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var card = Add(board);

        Edit(board, card, next: null);
        Assert.Equal("Ring Sam\nBook the room", card.NextActions);

        Edit(board, card, next: "");
        Assert.Null(card.NextActions);
        Assert.Null(All(OpenBoard()).Single().NextActions);

        board.Undo();
        Assert.Equal("Ring Sam\nBook the room", All(board).Single().NextActions);
    });

    [Fact]
    public void TheReviewListOfImportedTasks_KeepsThem() => wpf.Run(() =>
    {
        var board = OpenBoard();
        board.ImportCards([new ImportedTaskRow { Title = "Call back", NextActions = "Find the number" }]);

        var window = new ImportedTasksWindow(board);
        window.SaveRows();

        Assert.Equal("Find the number", All(OpenBoard()).Single().NextActions);
        window.Close();
    });

    [Fact]
    public void TheKeywordFilter_FindsThem() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var card = Add(board);
        var other = Add(board, next: null);

        board.KeywordFilter = "book the ROOM";

        Assert.True(card.IsVisible);
        Assert.False(other.IsVisible);
    });

    [Fact]
    public void ADuplicate_ATemplate_AndTheNextOccurrence_CarryThem() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var card = Add(board, recurring: true);

        Assert.Equal(card.NextActions, board.DuplicateCard(card)!.NextActions);
        Assert.Equal(card.NextActions, MainViewModel.TemplateFromCard(card).NextActions);

        board.SkipOccurrence(card);
        Assert.Equal(2, All(board).Count(c => c.NextActions == "Ring Sam\nBook the room")); // the duplicate, and the next one
    });

    [Fact]
    public void CopiedText_AndEmail_IncludeThem_AboveTheNotes() => wpf.Run(() =>
    {
        var card = Add(OpenBoard());

        Assert.Contains("\r\nNext actions:\r\nRing Sam\r\nBook the room\r\n\r\nNotes:\r\nForty people", CardTextFormatter.Format(card, "To Do"));
        Assert.Contains("Next actions:\r\nRing Sam", OutlookEmailHelper.BuildPlainTextBody(card, null));
    });

    [Fact]
    public void ATaskSentToAnotherBoard_TakesThem_AndClearingThemTravelsToo() => wpf.Run(() =>
    {
        var mine = OpenBoard("mine.db");
        var theirs = OpenBoard("theirs.db");
        var card = Add(mine);
        var path = _temp.File("task.xlsx");

        ImportService.SaveSingleTaskFile(path, OutlookEmailHelper.BuildImportRow(card, mine));
        theirs.ImportCards(ImportService.ReadTasks(path));
        Assert.Equal("Ring Sam\nBook the room", All(theirs).Single().NextActions);

        card.NextActions = null;
        ImportService.SaveSingleTaskFile(path, OutlookEmailHelper.BuildImportRow(card, mine));
        theirs.ImportCards(ImportService.ReadTasks(path));
        Assert.Null(All(theirs).Single().NextActions);
    });

    // A file from a copy of the app without the field has no such column: it must not wipe what the board has.
    [Fact]
    public void AFileWithNoSuchColumn_LeavesTheBoardsOwn_AndIsNoDifference() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var card = Add(board);
        var path = _temp.File("old.xlsx");
        ImportService.SaveSingleTaskFile(path, OutlookEmailHelper.BuildImportRow(card, board));
        using (var workbook = new XLWorkbook(path))
        {
            var sheet = workbook.Worksheets.First();
            sheet.Column(sheet.Row(1).CellsUsed().Single(c => c.GetString() == "Next Actions").Address.ColumnNumber).Delete();
            sheet.Cell(2, 1).Value = "Plan the day out";
            workbook.Save();
        }

        var row = Assert.Single(ImportService.ReadTasks(path));
        Assert.Null(row.NextActions);
        Assert.Equal(["Task"], ShareSync.Differences(OutlookEmailHelper.BuildImportRow(card, board), row).Select(d => d.Name));

        board.ImportCards([row]);
        Assert.Equal(("Plan the day out", "Ring Sam\nBook the room"), (card.Title, card.NextActions));
    });

    // Tasks exchanged before the field existed have fingerprints made without it.
    [Fact]
    public void ATaskWithNone_HasTheFingerprintItAlwaysHad()
    {
        Assert.Equal(ShareSync.Fingerprint(new ImportedTaskRow { Title = "A" }), ShareSync.Fingerprint(new ImportedTaskRow { Title = "A", NextActions = "" }));
        Assert.NotEqual(ShareSync.Fingerprint(new ImportedTaskRow { Title = "A" }), ShareSync.Fingerprint(new ImportedTaskRow { Title = "A", NextActions = "B" }));
    }

    [Fact]
    public void ACustomFieldOfTheSameName_KeepsItsOwnColumn()
    {
        var fields = new List<CustomFieldDef> { new() { Slot = 1, Name = "Next Actions", Type = CustomFieldType.Text, IsActive = true } };
        var path = _temp.File("both.xlsx");
        ImportService.SaveSingleTaskFile(path, new ImportedTaskRow { Title = "A", NextActions = "the box", CustomFields = new Dictionary<string, string> { ["Next Actions"] = "the field" } }, fields);

        var row = Assert.Single(ImportService.ReadTasks(path, fields));

        Assert.Equal(("the box", "the field"), (row.NextActions, row.CustomFields!["Next Actions"]));
    }

    // Settings, Large cards show, Next actions.
    [Fact]
    public void ALargeCard_ShowsTheFirstLines_AndFollowsAnEdit() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var card = Add(board);
        Assert.Equal("Next: Ring Sam\nBook the room", card.NextActionsDisplay);

        var changed = new List<string?>();
        card.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        Edit(board, card, "One\r\n\r\nTwo\r\nThree\r\nFour");
        Assert.Equal("Next: One\nTwo\nThree ...", card.NextActionsDisplay);
        Assert.Contains(nameof(CardViewModel.NextActionsDisplay), changed);

        Edit(board, card, string.Empty);
        Assert.Equal(string.Empty, card.NextActionsDisplay);

        Assert.True(board.CardParts.NextActions);
        board.SetCardPartShown(CardPart.NextActions, false);
        Assert.False(OpenBoard().CardParts.NextActions);
    });

    [Fact]
    public void TheHistory_SaysTheyChanged_AndKeepsTheOldOnes() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var card = Add(board);
        Edit(board, card, "Send the invitations");

        using var connection = new SqliteConnection($"Data Source={_temp.File("board.db")};Pooling=False");
        connection.Open();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT group_concat(Details, ' ') FROM CardHistory;";
        Assert.Contains("Next actions changed (was: \"Ring Sam Book the room\")", (string)cmd.ExecuteScalar()!);
    });

    [Fact]
    public void TheTaskWindow_ShowsThem_AndRemembersTheBoxsHeight() => wpf.Run(() =>
    {
        DropFileForNewTaskTests.EnsureAppResources();
        var board = OpenBoard();
        var card = Add(board);
        board.SaveNextActionsHeight(card.Id, 130.4);

        var window = new AddTaskWindow(board, card, board.ToDoColumn!);

        Assert.Equal("Ring Sam\nBook the room", window.NextActionsTextBox.Text.Replace("\r\n", "\n"));
        Assert.Equal(130, window.NextActionsTextBox.Height);
        Assert.Equal(54, new AddTaskWindow(board).NextActionsTextBox.Height);
        Assert.Null(board.TaskBoxHeightsFor(card.Id)); // a setting of its own: an older copy still reads the pair
    });
}

// Saving a custom filter over one already in the slot asks first, saying what would be lost.
public sealed class ReplaceCustomFilterTests
{
    [Fact]
    public void TheQuestion_NamesTheFilter_AndWhatItHolds_AndCancelIsTheSafeAnswer()
    {
        var question = ManageCustomFiltersWindow.ReplaceQuestion(3, new CustomFilter { Name = "Hot ones", Priority = ["High"], Who = ["Sam"] });

        Assert.True(question.IsDanger);
        Assert.False(question.EnterChoosesMain);
        Assert.Equal(("Replace It", "Cancel"), (question.Yes, question.No));
        Assert.StartsWith("Replace the filter saved on Alt+3, \"Hot ones\"?", question.Text);
        Assert.Contains("Priority: High", question.Text);
        Assert.Contains("Who: Sam", question.Text);
    }
}
