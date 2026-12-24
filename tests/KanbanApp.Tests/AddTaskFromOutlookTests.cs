using System.IO;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp.Tests;

// The Add to Kanban button in classic Outlook, app side (Services/AddTaskRequest, MainWindow.OutlookAddTask): which paths
// the app takes, how they are handed over, and that the hand-over copies never outlive their use. Tests use a hand-over
// folder of their own and never touch the real one.
[Collection(WpfCollection.Name)]
public sealed class AddTaskFromOutlookTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private string HandOver => _temp.File("Hand Over");

    // An email as Outlook would save it, in a folder made for one click.
    private string Email(string file, string? subject = null, string batch = "20261206-091533-ab12cd")
    {
        var folder = Path.Combine(HandOver, batch);
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, file);
        OutlookDragDropHelper.WriteMsgWithAttachments(path, [], subject: subject);
        return path;
    }

    [Fact]
    public void AMsgFile_InsideTheHandOverFolder_IsTaken()
    {
        var path = Email("Quote.msg");

        Assert.Equal(path, AddTaskRequest.Accept(path, HandOver));
        Assert.Equal(path, AddTaskRequest.Accept($"  \"{path}\" ", HandOver));
        Assert.NotNull(AddTaskRequest.Accept(path.Replace("Hand Over", "HAND OVER"), HandOver)); // the case of the folder never matters on Windows
    }

    [Fact]
    public void AnythingElse_IsIgnored()
    {
        var inside = Email("Quote.msg");
        var notMsg = Path.Combine(Path.GetDirectoryName(inside)!, "run.exe");
        File.WriteAllText(notMsg, "x");
        var outside = _temp.File("Elsewhere.msg");
        File.WriteAllText(outside, "x");
        var sneaky = Path.Combine(Path.GetDirectoryName(inside)!, "..", "..", "Elsewhere.msg"); // out of the folder by ..
        var sibling = Path.Combine(_temp.File("Hand Over Two"), "Quote.msg");                // a folder that merely starts with the same letters
        Directory.CreateDirectory(Path.GetDirectoryName(sibling)!);
        File.WriteAllText(sibling, "x");

        foreach (var text in new string?[] { null, "", "   ", notMsg, outside, sneaky, sibling, HandOver, Path.Combine(HandOver, "Missing.msg"), "kanbantask://task/x", "bad|path.msg", inside + ":stream.msg" })
        {
            Assert.Null(AddTaskRequest.Accept(text, HandOver));
        }
    }

    [Fact]
    public void ArgumentsAreRead_InOrder_EachPathOnce_AndOnlyTheAcceptableOnes()
    {
        var one = Email("One.msg");
        var two = Email("Two.msg");
        var outside = _temp.File("Elsewhere.msg");
        File.WriteAllText(outside, "x");

        var paths = AddTaskRequest.FromArguments(["--add-task-from", one, "--ADD-TASK-FROM", outside, "--add-task-from", two, "--add-task-from", one, "--add-task-from"], HandOver);

        Assert.Equal([one, two], paths);
        Assert.Empty(AddTaskRequest.FromArguments(["--add-task-from"], HandOver));
        Assert.Empty(AddTaskRequest.FromArguments([one], HandOver)); // a path without the argument is not a request
    }

    [Fact]
    public void WhatIsForwarded_IsRecognisedAsAnEmail_AndNothingElseIs()
    {
        var path = @"C:\Temp\Kanban Task Board Outlook\20261206-091533-ab12cd\Quote.msg";

        Assert.True(AddTaskRequest.TryReadMessage(AddTaskRequest.Message(path), out var read));
        Assert.Equal(path, read);

        Assert.False(AddTaskRequest.TryReadMessage(TaskLinks.Build(new string('a', 32), new string('b', 32)), out _));
        Assert.False(AddTaskRequest.TryReadMessage(path, out _));
        Assert.False(AddTaskRequest.TryReadMessage(null, out _));
        Assert.False(TaskLinks.IsLink(AddTaskRequest.Message(path)));
        Assert.False(TaskFileType.IsTaskFile(AddTaskRequest.Message(path)));
    }

    [Fact]
    public void AForwardedPath_FitsTheMessage()
    {
        // Windows paths stop at 260 characters; the message carries up to 1,024 bytes of UTF-16.
        var longest = AddTaskRequest.Message(new string('x', 260));
        var data = TaskLinkMessage.Allocate(longest, out var text);
        try
        {
            Assert.True(TaskLinkMessage.TryRead(data, out var read));
            Assert.Equal(longest, read);
        }
        finally
        {
            System.Runtime.InteropServices.Marshal.FreeHGlobal(text);
            System.Runtime.InteropServices.Marshal.FreeHGlobal(data);
        }
    }

    [Fact]
    public void TakingIn_CopiesToAttachments_AndRemovesTheHandOverCopies()
    {
        var one = Email("Quote.msg");
        var two = Email("Quote.msg", batch: "20261206-091534-ef34ab"); // the same file name in another click's folder
        var attachments = _temp.File("Attachments");

        var files = AddTaskRequest.TakeIn([one, two], attachments, HandOver, out var failed);

        Assert.Equal(0, failed);
        Assert.Equal(2, files.Count);
        Assert.All(files, f => Assert.True(f.WasSaved && File.Exists(f.FilePath) && f.FilePath.StartsWith(attachments)));
        Assert.Equal(2, files.Select(f => f.FilePath).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.False(File.Exists(one));
        Assert.False(File.Exists(two));
        Assert.Empty(Directory.GetDirectories(HandOver)); // the folders made for the clicks go too
        Assert.True(Directory.Exists(HandOver));
    }

    [Fact]
    public void TakingIn_LeavesAlone_WhateverIsNotAnAcceptableHandOver()
    {
        var outside = _temp.File("Elsewhere.msg");
        File.WriteAllText(outside, "mine");
        var good = Email("Good.msg");

        var files = AddTaskRequest.TakeIn([outside, good], _temp.File("Attachments"), HandOver, out var failed);

        Assert.Equal(1, failed);
        Assert.Single(files);
        Assert.True(File.Exists(outside)); // never deleted: it is not ours
    }

    [Fact]
    public void Discarding_RemovesTheCopies_ButOnlyOurs()
    {
        var mine = Email("Quote.msg");
        var outside = _temp.File("Elsewhere.msg");
        File.WriteAllText(outside, "x");

        AddTaskRequest.Discard([mine, outside], HandOver);

        Assert.False(File.Exists(mine));
        Assert.False(Directory.Exists(Path.GetDirectoryName(mine)));
        Assert.True(File.Exists(outside));
    }

    [Fact]
    public void SeveralEmails_MakeOneTask_NamedAfterTheFirst_AndCancellingRemovesTheCopies() => wpf.Run(() =>
    {
        DropFileForNewTaskTests.EnsureAppResources();
        var board = new MainViewModel(new DatabaseService(_temp.File("board.db")));
        var first = Email("Quote for the deck.msg", subject: "RE: Quote for the deck", batch: "b1");
        var second = Email("Invoice 42.msg", subject: "Invoice 42", batch: "b1");

        var files = AddTaskRequest.TakeIn([first, second], board.AttachmentsDir, HandOver, out _);
        var window = new AddTaskWindow(board);
        window.AttachDroppedFiles(files);

        Assert.Equal(2, window.AttachmentsPanel.Children.Count);
        Assert.Equal("Quote for the deck", window.DetailsTextBox.Text);
        Assert.All(files, f => Assert.True(File.Exists(f.FilePath)));

        window.Close(); // cancelled: the New Task window removes the copies it was given

        Assert.All(files, f => Assert.False(File.Exists(f.FilePath)));
    });

    [Fact]
    public void TheOpenCopy_TakesOnlyWhatIsForThisBuild()
    {
        var path = Email("One.msg");
        var link = TaskLinks.Build(new string('a', 32), new string('b', 32));
        var otherBuildsLink = (AppChannel.IsTest ? "kanbantask" : "kanbantask-test") + link[TaskLinks.Scheme.Length..];

        Assert.True(MainWindow.TakesFromOutside(AddTaskRequest.Message(path), HandOver));
        Assert.True(MainWindow.TakesFromOutside(AddTaskRequest.Message(path, waiting: true), HandOver));
        Assert.True(MainWindow.TakesFromOutside(link, HandOver));

        Assert.False(MainWindow.TakesFromOutside(AddTaskRequest.Message(path), _temp.File("The other build's hand-over")));
        Assert.False(MainWindow.TakesFromOutside(otherBuildsLink, HandOver));
        Assert.False(MainWindow.TakesFromOutside("nonsense", HandOver));
        Assert.False(MainWindow.TakesFromOutside(null, HandOver));
    }

    [Fact]
    public void ASecondCopy_SendsOnlyToACopyOfItsOwnBuild()
    {
        Assert.True(TaskLinkForwarder.IsSameBuild(AppChannel.DisplayName));
        Assert.True(TaskLinkForwarder.IsSameBuild(AppChannel.DisplayName + " - kanban"));
        Assert.False(TaskLinkForwarder.IsSameBuild(AppChannel.IsTest ? "Kanban Task Board - KANBAN" : "Kanban Task Board (Test) - kanban"));
        Assert.False(TaskLinkForwarder.IsSameBuild(null));
    }

    [Fact]
    public void TheWaitingMark_IsReadFromTheArguments_AndIsNeverTakenForAnEmail()
    {
        var path = Email("One.msg");

        Assert.True(AddTaskRequest.WaitingFromArguments(["--waiting", "--add-task-from", path]));
        Assert.True(AddTaskRequest.WaitingFromArguments(["--WAITING", "--add-task-from", path]));
        Assert.False(AddTaskRequest.WaitingFromArguments(["--add-task-from", path]));
        Assert.Equal([path], AddTaskRequest.FromArguments(["--waiting", "--add-task-from", path], HandOver));
    }

    [Fact]
    public void AForwardedPath_CarriesTheWaitingMark()
    {
        var path = Email("One.msg");

        Assert.True(AddTaskRequest.TryReadMessage(AddTaskRequest.Message(path, waiting: true), out var read, out var waiting));
        Assert.Equal(path, read);
        Assert.True(waiting);

        Assert.True(AddTaskRequest.TryReadMessage(AddTaskRequest.Message(path), out read, out waiting));
        Assert.Equal(path, read);
        Assert.False(waiting);

        Assert.False(TaskLinks.IsLink(AddTaskRequest.Message(path, waiting: true)));
        Assert.False(TaskFileType.IsTaskFile(AddTaskRequest.Message(path, waiting: true)));
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    public void TheFirstClick_DecidesWhetherTheTaskStartsInWaiting(bool first, bool second, bool expected)
    {
        var gathering = new AddTaskGathering();
        gathering.Add(@"C:\T\One.msg", first);
        gathering.Add(@"C:\T\Two.msg", second);
        gathering.Add(@"C:\T\one.msg", second); // the same file again is not added twice

        var (paths, waiting) = gathering.Take();

        Assert.Equal(expected, waiting);
        Assert.Equal([@"C:\T\One.msg", @"C:\T\Two.msg"], paths);
        Assert.False(gathering.Waiting); // the next click starts afresh
        Assert.Empty(gathering.Take().Paths);
    }

    [Fact]
    public void ACtrlClick_OpensNewTask_InWaiting_WithWaitingOnShowing_AndTheCursorInProject() => wpf.Run(() =>
    {
        DropFileForNewTaskTests.EnsureAppResources();
        var board = new MainViewModel(new DatabaseService(_temp.File("board.db")));
        Assert.NotNull(board.WaitingColumn);
        var files = AddTaskRequest.TakeIn([Email("Quote.msg", subject: "Quote")], board.AttachmentsDir, HandOver, out _);

        // What MainWindow.AddTaskFromOutlook does for a Ctrl+click (OpenAddTaskDialog).
        var window = new AddTaskWindow(board);
        window.PreselectColumn(board.WaitingColumn!);
        window.AttachDroppedFiles(files);
        window.FocusProjectField(showWaitingOn: true);
        window.Show();

        Assert.Same(board.WaitingColumn, window.CategoryComboBox.SelectedItem);
        Assert.True(window.WaitingOnTextBox.IsVisible);
        Assert.Same(window.ProjectComboBox, System.Windows.Input.FocusManager.GetFocusedElement(window));
        Assert.Equal("Quote", window.DetailsTextBox.Text);
        window.Close();
    });

    [Fact]
    public void APlainClick_OpensNewTask_WithTheCursorInProject() => wpf.Run(() =>
    {
        DropFileForNewTaskTests.EnsureAppResources();
        var board = new MainViewModel(new DatabaseService(_temp.File("board.db")));
        var files = AddTaskRequest.TakeIn([Email("Quote.msg", subject: "Quote")], board.AttachmentsDir, HandOver, out _);

        // What MainWindow.AddTaskFromOutlook does for a plain click, and a drop on the board (OpenAddTaskDialog).
        var window = new AddTaskWindow(board);
        window.AttachDroppedFiles(files);
        window.FocusProjectField();
        window.Show();

        Assert.Same(window.ProjectComboBox, System.Windows.Input.FocusManager.GetFocusedElement(window));
        Assert.Equal("Quote", window.DetailsTextBox.Text);
        window.Close();
    });
}
