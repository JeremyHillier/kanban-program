using System.IO;
using System.Windows;
using System.Windows.Controls;
using KanbanApp.Models;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp.Tests;

// The task window's layout of 0.186.0: the Task box on one line, Mark Done above Cancel, the colour behind the window, the
// sub-tasks in two columns and the Secondary tab's order. Also the one-line rule where titles come in from Excel.
public sealed class TaskTitleTests
{
    [Theory]
    [InlineData("Call Sam", "Call Sam")]
    [InlineData("Call Sam\r\nabout the room", "Call Sam about the room")]
    [InlineData("  Call Sam \n\n  about\rthe room \n", "Call Sam about the room")]
    [InlineData(null, "")]
    public void OneLine_TurnsLineBreaksIntoOneSpace(string? title, string expected) => Assert.Equal(expected, TaskTitle.OneLine(title));

    [Fact]
    public void AnOlderTitle_IsKept_UnlessItsWordsChange()
    {
        Assert.Equal("Call Sam\nabout the room", TaskTitle.Keep("Call Sam about the room", "Call Sam\nabout the room"));
        Assert.Equal("Call Sam about the hall", TaskTitle.Keep("Call Sam about the hall", "Call Sam\nabout the room"));
        Assert.Equal("New task", TaskTitle.Keep("New task", null));
    }

    [Fact]
    public void TheTemplate_AsksForOneLine_AndAnImportedTitle_IsMadeOneLine()
    {
        using var temp = new TempFolder();
        var path = temp.File("tasks.xlsx");
        ImportService.SaveTasksFile(path, [new ImportedTaskRow { Title = "Book the hall\nfor Friday" }]);
        Assert.Equal("Book the hall for Friday", Assert.Single(ImportService.ReadTasks(path)).Title);

        var template = temp.File("template.xlsx");
        ImportService.SaveTemplate(template, ["To Do"], [], [], []);
        using var workbook = new ClosedXML.Excel.XLWorkbook(template);
        Assert.Contains("on one line (up to 255 characters)", workbook.Worksheet("Tasks").Cell(1, 1).GetString());
        Assert.NotEmpty(workbook.Worksheet("Tasks").DataValidations.Where(v => v.Ranges.Any(r => r.FirstColumn().ColumnNumber() == 1)));
    }
}

[Collection(WpfCollection.Name)]
public sealed class TaskWindowLayoutTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private static string Xaml()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "KanbanApp.slnx"))) dir = dir.Parent;
        return File.ReadAllText(Path.Combine(dir!.FullName, "src", "KanbanApp", "Views", "AddTaskWindow.xaml"));
    }

    [Fact]
    public void TheTaskBox_IsOneLine_AndShowsAnOlderTitleOnOneLine() => wpf.Run(() =>
    {
        DropFileForNewTaskTests.EnsureAppResources();
        var board = new MainViewModel(new DatabaseService(_temp.File("board.db")));
        var card = board.AddCard("Order parts\nfrom the supplier", board.ToDoColumn!, board.Projects.First(), "Normal", null, null, false, null, null);

        var window = new AddTaskWindow(board, card, board.ToDoColumn!);
        Assert.False(window.DetailsTextBox.AcceptsReturn);
        Assert.Equal(TextWrapping.NoWrap, window.DetailsTextBox.TextWrapping);
        Assert.Equal(255, window.DetailsTextBox.MaxLength);
        Assert.Equal("Order parts from the supplier", window.DetailsTextBox.Text);
        Assert.DoesNotContain("TaskGrip", Xaml());
    });

    [Fact]
    public void MarkDone_SitsAboveCancel_AsWide() => wpf.Run(() =>
    {
        DropFileForNewTaskTests.EnsureAppResources();
        var board = new MainViewModel(new DatabaseService(_temp.File("board.db")));
        var card = board.AddCard("Order parts", board.ToDoColumn!, board.Projects.First(), "Normal", null, null, false, null, null);
        var window = new AddTaskWindow(board, card, board.ToDoColumn!);

        Assert.Equal(Visibility.Visible, window.MarkDoneButton.Visibility);
        Assert.Equal(0, Grid.GetRow(window.MarkDoneButton));
        Assert.Equal(1, Grid.GetColumn(window.MarkDoneButton));
        Assert.Equal(HorizontalAlignment.Right, window.MarkDoneButton.HorizontalAlignment);
        Assert.Equal(96, window.MarkDoneButton.Width);
        Assert.Equal(1, Grid.GetColumnSpan(window.TaskActionsPanel)); // the task's own actions never run under it
    });

    [Fact]
    public void TheWindow_ShowsTheTasksColour_AndFollowsAnotherPick() => wpf.Run(() =>
    {
        DropFileForNewTaskTests.EnsureAppResources();
        var board = new MainViewModel(new DatabaseService(_temp.File("board.db")));
        var card = board.AddCard("Order parts", board.ToDoColumn!, board.Projects.First(), "Normal", null, null, false, null, null);
        var plain = new AddTaskWindow(board, card, board.ToDoColumn!);
        Assert.Same(plain.FindResource("WindowBackgroundBrush"), plain.Background);

        var colour = CardColors.All.First().Key;
        board.SetCardColor(card, colour);
        var window = new AddTaskWindow(board, card, board.ToDoColumn!);
        Assert.Same(window.FindResource(CardColors.ResourceKey(colour)), window.Background);

        window.ColourPanel.Children.OfType<System.Windows.Controls.RadioButton>().First(b => b.Tag is null).IsChecked = true; // None
        Assert.Same(window.FindResource("WindowBackgroundBrush"), window.Background);
        Assert.Null(window.SelectedColor);
    });

    [Fact]
    public void SubTasks_AreInTwoColumns_AndTheSecondaryTab_RunsInTheAskedOrder()
    {
        var xaml = Xaml();
        Assert.Contains("<UniformGrid x:Name=\"SubTasksPanel\" Columns=\"2\"", xaml);

        string[] order = ["ColourPanel", "FlagsPanel", "WebsiteUrlTextBox", "RelatedPanel", "SubTasksPanel", "CustomFieldsSection", "AttachmentsPanel"];
        var at = order.Select(name => xaml.IndexOf($"x:Name=\"{name}\"", StringComparison.Ordinal)).ToList();
        Assert.All(at, i => Assert.True(i > 0));
        Assert.Equal(at.Order(), at);
    }
}
