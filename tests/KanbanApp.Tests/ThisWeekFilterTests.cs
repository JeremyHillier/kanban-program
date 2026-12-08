using System.IO;
using KanbanApp.Services;
using KanbanApp.ViewModels;

namespace KanbanApp.Tests;

// The This Week button: the reports' week (to its last day, Monday or Sunday start from Settings), overdue included, and
// tasks starting this week. It replaced Within a Week, which a saved filter now opens as.
[Collection(WpfCollection.Name)]
public sealed class ThisWeekFilterTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private string BoardFile => _temp.File("board.db");

    private MainViewModel OpenBoard() => new(new DatabaseService(BoardFile));

    private static CardViewModel Add(MainViewModel board, string title, DateTime? due, DateTime? start = null) =>
        board.AddCard(title, board.Columns.First(), board.Projects.First(), "Normal", due, null, false, null, null, startDate: start);

    private static List<string> Showing(MainViewModel board) =>
        board.Columns.First().Cards.Where(c => c.IsVisible).Select(c => c.Title).Order().ToList();

    [Fact]
    public void ThisWeek_ShowsOverdue_DueByTheWeeksEnd_AndStartingThisWeek() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var today = DateTime.Today;
        var end = ReportService.EndOfWeek(today, DayOfWeek.Monday);
        Add(board, "Overdue", today.AddDays(-3));
        Add(board, "Due today", today);
        Add(board, "Due at the week's end", end);
        Add(board, "Due next week", end.AddDays(1));
        Add(board, "Starts at the week's end", end.AddDays(30), start: end);
        Add(board, "No due date", null);

        board.ShowDueFilterOnly(MainViewModel.ThisWeekFilter);

        Assert.Equal("This Week", board.DueFilter);
        Assert.Equal(["Due at the week's end", "Due today", "Overdue", "Starts at the week's end"], Showing(board));
    });

    [Fact]
    public void TheThisWeekCount_CountsWhatTheButtonShows_LeavingOutDone() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var today = DateTime.Today;
        var end = ReportService.EndOfWeek(today, DayOfWeek.Monday);
        Add(board, "Overdue", today.AddDays(-3));
        Add(board, "Due at the week's end", end);
        Add(board, "Due next week", end.AddDays(1));
        Add(board, "Starts at the week's end", end.AddDays(30), start: end);
        board.AddCard("Finished", board.DoneColumn!, board.Projects.First(), "Normal", today, null, false, null, null);

        Assert.Equal(3, board.DueThisWeekCount);

        board.ShowDueFilterOnly(MainViewModel.ThisWeekFilter);
        Assert.Equal(3, board.Columns.Where(c => c.Name != "Done").SelectMany(c => c.Cards).Count(c => c.IsVisible));
    });

    [Fact]
    public void AWeekStartingOnSunday_EndsOnSaturday() => wpf.Run(() =>
    {
        var board = OpenBoard();
        board.SetWeekStartsOnSunday(true);
        var end = ReportService.EndOfWeek(DateTime.Today, DayOfWeek.Sunday);
        Assert.Equal(DayOfWeek.Saturday, end.DayOfWeek);
        Add(board, "Due Saturday", end);
        Add(board, "Due the Sunday after", end.AddDays(1));

        board.ShowDueFilterOnly(MainViewModel.ThisWeekFilter);

        Assert.Equal(["Due Saturday"], Showing(board));
    });

    [Theory]
    [InlineData("Within a Week", "This Week")]
    [InlineData(null, "All")]
    [InlineData("Today", "Today")]
    [InlineData("This Week", "This Week")]
    public void ASavedDueFilter_IsReadBack_WithinAWeekAsThisWeek(string? saved, string expected) =>
        Assert.Equal(expected, MainViewModel.BoardDueFilter(saved));

    [Fact]
    public void LastSessionsWithinAWeek_OpensAsThisWeek() => wpf.Run(() =>
    {
        var file = new DatabaseService(BoardFile);
        file.SetFlag("RememberLastView", true); // the last session's filters come back only with this on
        file.SetSetting("LastDueFilter", "Within a Week");

        Assert.Equal("This Week", OpenBoard().DueFilter);
    });

    [Fact]
    public void TheButton_SaysThisWeek_AndReportsStillOfferBoth() => wpf.Run(() =>
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "KanbanApp.slnx"))) dir = dir.Parent;
        var xaml = File.ReadAllText(Path.Combine(dir!.FullName, "src", "KanbanApp", "MainWindow.xaml"));

        Assert.Contains("Tag=\"This Week\"", xaml);
        Assert.Contains("<TextBlock Text=\"This Week\"", xaml);
        Assert.DoesNotContain("Within a Week", xaml);

        var options = ReportService.ReportDueOptions(OpenBoard().DueFilterOptions);
        Assert.Contains("Within a Week", options);
        Assert.Single(options, o => o == "This Week");
    });
}
