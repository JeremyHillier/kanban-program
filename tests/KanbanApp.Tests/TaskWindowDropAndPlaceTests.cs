using System.IO;
using System.Reflection;
using System.Windows;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp.Tests;

// An email or file dropped on the task window is attached, even over the Task and Notes boxes, never pasted in as
// text; only a real file over the Link box becomes the link. The window opens where a task window was last left.
[Collection(WpfCollection.Name)]
public sealed class TaskWindowDropAndPlaceTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private MainViewModel OpenBoard()
    {
        DropFileForNewTaskTests.EnsureAppResources();
        return new(new DatabaseService(_temp.File("board.db")));
    }

    private static DataObject Email()
    {
        var data = new DataObject();
        data.SetData("FileGroupDescriptorW", new MemoryStream(new byte[4]));
        data.SetData(DataFormats.UnicodeText, "From: Someone\r\nSubject: Hello");
        return data;
    }

    private DataObject RealFile()
    {
        var path = _temp.File("report.txt");
        File.WriteAllText(path, "words");
        var data = new DataObject();
        data.SetData(DataFormats.FileDrop, new[] { path });
        return data;
    }

    // DragEventArgs has no public constructor; a drop is raised on an element as Windows would raise it.
    private static DragEventArgs Drop(IDataObject data, UIElement target, RoutedEvent routedEvent)
    {
        var constructor = typeof(DragEventArgs).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)
            .Single(c => c.GetParameters().Length == 5);
        var args = (DragEventArgs)constructor.Invoke([data, DragDropKeyStates.None, DragDropEffects.Copy | DragDropEffects.Link, target, new Point(5, 5)]);
        args.RoutedEvent = routedEvent;
        args.Source = target;
        return args;
    }

    [Fact]
    public void AnEmail_IsAnAttachment_EvenOverTheLinkBox()
    {
        Assert.True(AddTaskWindow.TakesAsAttachment(Email(), overLinkBox: false));
        Assert.True(AddTaskWindow.TakesAsAttachment(Email(), overLinkBox: true));
    }

    [Fact]
    public void ARealFile_IsTheLink_OnlyOverTheLinkBox()
    {
        Assert.True(AddTaskWindow.TakesAsAttachment(RealFile(), overLinkBox: false));
        Assert.False(AddTaskWindow.TakesAsAttachment(RealFile(), overLinkBox: true));
    }

    [Fact]
    public void PlainText_IsLeftToTheBoxes()
    {
        var text = new DataObject(DataFormats.UnicodeText, "just words");
        Assert.False(AddTaskWindow.TakesAsAttachment(text, overLinkBox: false));
    }

    [Fact]
    public void AFileDroppedOnTheTaskBox_IsAttached_NotPasted() => wpf.Run(() =>
    {
        var window = new AddTaskWindow(OpenBoard());
        window.DetailsTextBox.Text = "Call the bank";
        var before = window.AttachmentsPanel.Children.Count;

        var over = Drop(RealFile(), window.DetailsTextBox, DragDrop.PreviewDragOverEvent);
        window.DetailsTextBox.RaiseEvent(over);
        var drop = Drop(RealFile(), window.DetailsTextBox, DragDrop.PreviewDropEvent);
        window.DetailsTextBox.RaiseEvent(drop);

        Assert.True(over.Handled);
        Assert.Equal(DragDropEffects.Copy, over.Effects);
        Assert.True(drop.Handled);
        Assert.Equal("Call the bank", window.DetailsTextBox.Text);
        Assert.Equal(before + 1, window.AttachmentsPanel.Children.Count);
    });

    [Fact]
    public void AnEmailOverTheNotesBox_IsTakenByTheWindow() => wpf.Run(() =>
    {
        var window = new AddTaskWindow(OpenBoard());

        var over = Drop(Email(), window.NotesEditor.TextBox, DragDrop.PreviewDragOverEvent);
        window.NotesEditor.TextBox.RaiseEvent(over);

        Assert.True(over.Handled);
        Assert.Equal(DragDropEffects.Copy, over.Effects);
    });

    [Fact]
    public void ARealFileOverTheLinkBox_IsLeftForTheLink() => wpf.Run(() =>
    {
        var window = new AddTaskWindow(OpenBoard());
        var before = window.AttachmentsPanel.Children.Count;

        var drop = Drop(RealFile(), window.WebsiteUrlTextBox, DragDrop.PreviewDropEvent);
        window.WebsiteUrlTextBox.RaiseEvent(drop);

        Assert.EndsWith("report.txt", window.WebsiteUrlTextBox.Text);
        Assert.Equal(before, window.AttachmentsPanel.Children.Count);
    });

    [Fact]
    public void TheWindow_OpensWhereATaskWindowWasLastLeft() => wpf.Run(() =>
    {
        var board = OpenBoard();
        board.SaveWindowPlacement(AddTaskWindow.PlacementKey, 140, 90, 820, 600, maximized: false);

        var window = new AddTaskWindow(board);

        Assert.Equal(WindowStartupLocation.Manual, window.WindowStartupLocation);
        Assert.Equal(140, window.Left);
        Assert.Equal(90, window.Top);
    });

    [Fact]
    public void ClosingTheWindow_RemembersWhereItWas() => wpf.Run(() =>
    {
        var board = OpenBoard();
        var window = new AddTaskWindow(board) { WindowStartupLocation = WindowStartupLocation.Manual, Left = 120, Top = 70 };
        window.Show();
        window.Close();

        Assert.Equal((window.Left, window.Top), board.WindowPlacement(AddTaskWindow.PlacementKey) is { } p ? (p.Left, p.Top) : (-1, -1));
    });
}
