using System.Collections.ObjectModel;
using KanbanApp.Models;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp.Tests;

// Importing without the review (for setting up many projects at once), and leaving a task out of an import with
// Delete on the review list.
[Collection(WpfCollection.Name)]
public sealed class ImportReviewTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private MainViewModel OpenBoard() => new(new DatabaseService(_temp.File("board.db")));

    private static List<CardViewModel> All(MainViewModel board) => board.Columns.SelectMany(c => c.Cards).ToList();

    [Fact]
    public void ReviewEachImport_IsOnAtFirst_AndRemembered() => wpf.Run(() =>
    {
        Assert.True(OpenBoard().ReviewImports);

        OpenBoard().ReviewImports = false;

        Assert.False(OpenBoard().ReviewImports);
    });

    [Fact]
    public void WithoutTheReview_EverythingIsImported_AndNothingIsLeftForReview() => wpf.Run(() =>
    {
        var board = OpenBoard();

        var added = board.ImportCards([new ImportedTaskRow { Title = "Kick-off", Project = "Alpha" }, new ImportedTaskRow { Title = "Budget", Project = "Beta" }],
            markForReview: false);

        Assert.Equal(2, added.Count);
        Assert.Equal(["Budget", "Kick-off"], All(board).Select(c => c.Title).Order());
        Assert.All(All(board), c => Assert.False(c.IsImported));
        Assert.Empty(board.GetImportedCards());
        Assert.Contains(board.Projects, p => p.Name == "Alpha");
    });

    [Fact]
    public void WithTheReview_TheTasksAreListedForReview_AsBefore() => wpf.Run(() =>
    {
        var board = OpenBoard();

        board.ImportCards([new ImportedTaskRow { Title = "Kick-off" }]);

        Assert.Equal(["Kick-off"], board.GetImportedCards().Select(c => c.Title));
    });

    [Fact]
    public void TheWindow_SaysWhatAnImportWithNoReviewDid()
    {
        Assert.Equal("12 new tasks added and 3 tasks updated from Projects.xlsx. Undo (Ctrl+Z) on the board takes the whole import back.",
            ImportTasksWindow.ImportedText(new ImportSummary(12, 3, 0, 0, 0), [@"C:\Setup\Projects.xlsx"]));
        Assert.Equal("1 new task added from 2 files. Undo (Ctrl+Z) on the board takes the whole import back.",
            ImportTasksWindow.ImportedText(new ImportSummary(1, 0, 0, 0, 0), [@"C:\a.xlsx", @"C:\b.xlsx"]));
        Assert.StartsWith("Nothing was added or changed from Projects.xlsx.\n\nThese were left as they are:",
            ImportTasksWindow.ImportedText(new ImportSummary(0, 0, 2, 0, 0), [@"C:\Setup\Projects.xlsx"]));
        Assert.EndsWith("Left out, not being Excel files: notes.txt.",
            ImportTasksWindow.ImportedText(new ImportSummary(1, 0, 0, 0, 0), [@"C:\a.xlsx"], ["notes.txt"]));
    }

    [Fact]
    public void DeleteOnTheReviewList_LeavesATaskOut_WhenSaved_AndKeepChangesYourMind() => wpf.Run(() =>
    {
        var board = OpenBoard();
        board.ImportCards([new ImportedTaskRow { Title = "Wanted" }, new ImportedTaskRow { Title = "Not wanted" }, new ImportedTaskRow { Title = "Undecided" }]);

        var window = new ImportedTasksWindow(board);
        var rows = (ObservableCollection<ImportedRowEditViewModel>)window.RowsList.ItemsSource;
        var notWanted = rows.Single(r => r.Title == "Not wanted");
        var undecided = rows.Single(r => r.Title == "Undecided");

        notWanted.IsDeleting = true;
        notWanted.Title = "";                         // a marked row is not checked for task details
        Assert.Equal("Keep", notWanted.DeleteLabel);
        undecided.IsDeleting = true;
        undecided.IsDeleting = false;                  // Keep
        Assert.Equal("Delete", undecided.DeleteLabel);

        Assert.Equal(1, window.SaveRows());

        Assert.Equal(["Undecided", "Wanted"], All(board).Select(c => c.Title).Order());
        Assert.Contains(board.GetDeletedCards(), d => d.Title == "Not wanted");
        Assert.Equal(["Wanted", "Undecided"], rows.Select(r => r.Title));
        window.Close();
    });

    [Fact]
    public void TheBoxOverTheImportedColumn_TicksOrClearsEveryRow_AndShowsAMix() => wpf.Run(() =>
    {
        var board = OpenBoard();
        board.ImportCards([new ImportedTaskRow { Title = "One" }, new ImportedTaskRow { Title = "Two" }, new ImportedTaskRow { Title = "Three" }]);
        var window = new ImportedTasksWindow(board);
        var rows = (ObservableCollection<ImportedRowEditViewModel>)window.RowsList.ItemsSource;
        Assert.True(window.AllImportedCheckBox.IsChecked);

        rows[0].IsImported = false;
        Assert.Null(window.AllImportedCheckBox.IsChecked);          // some ticked, some not

        window.ToggleAllImported();                                  // from a mix: all ticked
        Assert.All(rows, r => Assert.True(r.IsImported));
        Assert.True(window.AllImportedCheckBox.IsChecked);

        rows[2].IsDeleting = true;
        window.ToggleAllImported();                                  // all ticked: all cleared, but for the one marked Delete
        Assert.Equal([false, false, true], rows.Select(r => r.IsImported));
        Assert.False(window.AllImportedCheckBox.IsChecked);
        Assert.All(All(board), c => Assert.True(c.IsImported));      // nothing is written until it is saved

        Assert.Equal(1, window.SaveRows());
        Assert.Empty(rows);
        Assert.False(window.AllImportedCheckBox.IsEnabled);
        Assert.Empty(board.GetImportedCards());
        window.Close();
    });

    // Who on the review list takes several people, the first ticked the lead; nothing is written until it is saved.
    [Fact]
    public void WhoOnTheReviewList_TakesSeveralPeople_TheFirstTheLead() => wpf.Run(() =>
    {
        var board = OpenBoard();
        board.ImportCards([new ImportedTaskRow { Title = "Plan the launch", Who = "Sam Lee" }]);
        var priya = board.AddPerson("Priya Patel").Item!;
        var ola = board.AddPerson("Ola Berg").Item!;
        var sam = board.People.Single(p => p.Name == "Sam Lee");

        var window = new ImportedTasksWindow(board);
        var row = ((ObservableCollection<ImportedRowEditViewModel>)window.RowsList.ItemsSource).Single();
        Assert.Equal("Sam Lee", row.WhoText);
        Assert.Contains(priya, row.AvailablePeople);

        row.TogglePerson(priya.Id);
        row.TogglePerson(sam.Id);                       // the lead unticked: the next one leads
        row.TogglePerson(ola.Id);
        Assert.Equal("Priya Patel; Ola Berg", row.WhoText);
        Assert.Equal(["Sam Lee"], All(board).Single().People.Select(p => p.Name)); // not saved yet

        Assert.Equal(0, window.SaveRows());
        var card = All(board).Single();
        Assert.Equal(["Priya Patel", "Ola Berg"], card.People.Select(p => p.Name));
        Assert.Equal(priya.Id, card.WhoId);

        row.ClearPeople();
        Assert.Equal("Unassigned", row.WhoText);
        Assert.Equal(0, window.SaveRows());
        Assert.Empty(card.People);
        window.Close();
    });

    [Fact]
    public void AWhoCell_TakesSemicolonsOrANamePerLine_AndTheTemplateSaysSo()
    {
        Assert.Equal(["Sam Lee", "Priya Patel", "Ola Berg"], MainViewModel.SplitPeopleNames("Sam Lee; Priya Patel\nOla Berg\r\nsam lee"));
        Assert.Equal(["Lee, Sam"], MainViewModel.SplitPeopleNames("Lee, Sam"));

        using var temp = new TempFolder();
        var path = temp.File("template.xlsx");
        ImportService.SaveTemplate(path, ["To Do"], [], [], ["Sam Lee", "Priya Patel"]);
        using var workbook = new ClosedXML.Excel.XLWorkbook(path);
        var who = workbook.Worksheet("Tasks").DataValidations.Single(v => v.Ranges.Any(r => r.FirstColumn().ColumnNumber() == 7));
        Assert.Contains("semicolon", who.InputMessage);
        Assert.Contains("The first is the lead", who.InputMessage);
    }
}
