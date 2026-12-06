using System.IO;
using System.Windows;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp.Tests;

// Files dropped on the board outside a card: the question names them, and the New Task window takes them as
// attachments, in the full view where attachments are, with the Main tab in front for the task itself.
[Collection(WpfCollection.Name)]
public sealed class DropFileForNewTaskTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private MainViewModel OpenBoard()
    {
        EnsureAppResources();
        return new(new DatabaseService(_temp.File("board.db")));
    }

    // The tests' application has none of App.xaml's styles, which a window needs: give it the same ones
    // (the inside of Application.Resources, read from the source file).
    internal static void EnsureAppResources()
    {
        if (Application.Current.Resources.Contains("HoverTextBoxStyle")) return;

        // pack://application:,,, addresses resolve against the application's assembly, which here is the test host.
        typeof(Application).GetField("_resourceAssembly", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .SetValue(null, typeof(MainViewModel).Assembly);

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "src", "KanbanApp", "App.xaml"))) dir = dir.Parent;
        var source = File.ReadAllText(Path.Combine(dir!.FullName, "src", "KanbanApp", "App.xaml"));
        var from = source.IndexOf("<Application.Resources>", StringComparison.Ordinal) + "<Application.Resources>".Length;
        var inside = source[from..source.IndexOf("</Application.Resources>", StringComparison.Ordinal)];
        var assembly = typeof(MainViewModel).Assembly.GetName().Name;
        var text = "<ResourceDictionary xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" "
            + $"xmlns:local=\"clr-namespace:KanbanApp;assembly={assembly}\" xmlns:views=\"clr-namespace:KanbanApp.Views;assembly={assembly}\">{inside}</ResourceDictionary>";
        var dictionary = (ResourceDictionary)System.Windows.Markup.XamlReader.Parse(text);
        Application.Current.Resources.MergedDictionaries.Add(dictionary);
    }

    [Fact]
    public void OneFile_IsNamedInTheQuestion()
    {
        var question = DroppedFiles.Question(["Quote from Acme.msg"]);

        Assert.StartsWith("Add a new task with this file attached?", question);
        Assert.Contains("Quote from Acme.msg", question);
        Assert.Contains("You can still cancel there.", question);
    }

    [Fact]
    public void SeveralFiles_AreCounted_AndALongListIsCut()
    {
        var names = Enumerable.Range(1, 11).Select(i => $"scan {i}.pdf").ToList();

        var question = DroppedFiles.Question(names);

        Assert.StartsWith("Add a new task with these 11 files attached?", question);
        Assert.Contains("scan 8.pdf", question);
        Assert.DoesNotContain("scan 9.pdf", question);
        Assert.Contains("and 3 more", question);
    }

    [Fact]
    public void AnEmail_GivesItsSubject_AndAnyOtherFileItsName()
    {
        var email = _temp.File("Quote for the deck.msg");
        OutlookDragDropHelper.WriteMsgWithAttachments(email, [], subject: "RE: Quote for the deck: v2");
        var noSubject = _temp.File("Lunch.msg");
        OutlookDragDropHelper.WriteMsgWithAttachments(noSubject, []);

        Assert.Equal("RE: Quote for the deck: v2", OutlookDragDropHelper.ReadMsgSubject(email));
        Assert.Null(OutlookDragDropHelper.ReadMsgSubject(noSubject));
        Assert.Equal("Quote for the deck: v2", DroppedFiles.TaskName(email, "Quote for the deck.msg"));
        Assert.Equal("Lunch", DroppedFiles.TaskName(noSubject, "Lunch.msg"));
        Assert.Equal("drawing", DroppedFiles.TaskName(_temp.File("drawing.pdf"), "drawing.pdf"));
    }

    [Theory]
    [InlineData("RE: FW: Quote for the deck", "Quote for the deck")]
    [InlineData("Fwd:  re: Invoice 42", "Invoice 42")]
    [InlineData("Read me first", "Read me first")]
    [InlineData("  Return the parts ", "Return the parts")]
    public void ReplyAndForwardPrefixes_AreTakenOff(string subject, string expected)
    {
        Assert.Equal(expected, DroppedFiles.WithoutReplyPrefixes(subject));
    }

    [Fact]
    public void TheNewTaskWindow_AttachesTheFiles_InTheFullView() => wpf.Run(() =>
    {
        var board = OpenBoard();
        board.SetSimplifiedTaskWindow(true);
        var first = _temp.File("Quote from Acme.msg");
        var second = _temp.File("drawing.pdf");
        File.WriteAllText(first, "email");
        File.WriteAllText(second, "pdf");
        var window = new AddTaskWindow(board);

        window.AttachDroppedFiles([(first, "Quote from Acme.msg", true), (second, "drawing.pdf", true)]);

        Assert.Equal(2, window.AttachmentsPanel.Children.Count);
        Assert.Equal("Quote from Acme", window.DetailsTextBox.Text); // not a real email, so its name
        Assert.Equal("Simple View", window.ViewModeButton.Content); // switched to the full view, which lists attachments
        Assert.Same(window.MainTab, window.TaskTabs.SelectedItem);
    });
}
