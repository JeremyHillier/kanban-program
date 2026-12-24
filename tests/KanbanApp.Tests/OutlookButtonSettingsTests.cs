using System.IO;
using System.Runtime.CompilerServices;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanOutlookAddIn;

namespace KanbanApp.Tests;

// The tests never talk to the real Outlook: marking emails read goes nowhere unless a test catches it.
internal static class NoOutlookCalls
{
    [ModuleInitializer]
    internal static void Install() => OutlookReadState.Mark = _ => { };
}

// Settings, General tab: mark emails as read once a task started by Outlook's Add to Kanban button is saved
// (Services/OutlookReadState, and the id file the add-in leaves beside each email: Services/AddTaskRequest).
[Collection(WpfCollection.Name)]
public sealed class OutlookButtonSettingsTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose()
    {
        NoOutlookCalls.Install();
        _temp.Dispose();
    }

    private static readonly OutlookEmailId Email = new("00000000AB12", "0000000038A1BB");

    [Fact]
    public void TheChoice_IsOffAtFirst_AndKeptInTheTaskFile() => wpf.Run(() =>
    {
        var path = _temp.File("board.db");
        var board = new MainViewModel(new DatabaseService(path));
        Assert.False(board.MarkOutlookEmailsRead);

        board.SetMarkOutlookEmailsRead(true);

        Assert.True(new MainViewModel(new DatabaseService(path)).MarkOutlookEmailsRead);
    });

    [Fact]
    public void CancelInSettings_PutsTheChoiceBack() => wpf.Run(() =>
    {
        var board = new MainViewModel(new DatabaseService(_temp.File("board.db")));
        var opened = board.CaptureSettings();

        board.SetMarkOutlookEmailsRead(true);
        board.RestoreSettings(opened);

        Assert.False(board.MarkOutlookEmailsRead);
    });

    [Theory]
    [InlineData(true, true, true)]    // saved, and Settings ask for it
    [InlineData(false, true, false)]  // cancelled: the email stays unread
    [InlineData(true, false, false)]  // Settings do not ask for it
    public void EmailsAreMarkedRead_OnlyOnceTheTaskIsSaved_AndOnlyWhenSettingsAsk(bool saved, bool wanted, bool marked)
    {
        var asked = new List<OutlookEmailId>();
        OutlookReadState.Mark = asked.AddRange;

        OutlookReadState.AfterTaskFromOutlook(saved, wanted, [Email]);

        Assert.Equal(marked ? [Email] : [], asked);
    }

    [Fact]
    public void WithNoEmailToMark_OutlookIsNotAsked()
    {
        var calls = 0;
        OutlookReadState.Mark = _ => calls++;

        OutlookReadState.AfterTaskFromOutlook(taskSaved: true, markWanted: true, []);

        Assert.Equal(0, calls);
    }

    // An email as the add-in hands it over: the saved copy, and beside it the file that says which email it is.
    private string HandOver => _temp.File("Hand Over");

    private string SavedEmail(string file, string? idText)
    {
        var folder = Path.Combine(HandOver, "20261224-091533-ab12cd");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, file);
        OutlookDragDropHelper.WriteMsgWithAttachments(path, [], subject: "Quote");
        if (idText is not null) File.WriteAllText(AddInLogic.EmailIdFileFor(path), idText);
        return path;
    }

    [Fact]
    public void TheAddInsIdFile_IsReadByTheApp_AndGoesWithTheHandOverCopy()
    {
        var withBoth = SavedEmail("One.msg", AddInLogic.EmailIdText("00000000AB12", "0000000038A1BB"));
        var defaultMailbox = SavedEmail("Two.msg", AddInLogic.EmailIdText("00000000CD34", null));
        var appointment = SavedEmail("Three.msg", null); // no read state: the add-in leaves no id file
        Assert.Equal(AddInLogic.EmailIdFileFor(withBoth), AddTaskRequest.EmailIdFile(withBoth));

        var emails = new List<OutlookEmailId>();
        var files = AddTaskRequest.TakeIn([withBoth, defaultMailbox, appointment], _temp.File("Attachments"), HandOver, out var failed, emails);

        Assert.Equal(3, files.Count);
        Assert.Equal(0, failed);
        Assert.Equal([new OutlookEmailId("00000000AB12", "0000000038A1BB"), new OutlookEmailId("00000000CD34", null)], emails);
        Assert.False(Directory.Exists(Path.GetDirectoryName(withBoth))); // the copies, the id files and the folder are gone
    }

    [Theory]
    [InlineData("")]
    [InlineData("not an id")]
    [InlineData("00AB\n..\\..\\elsewhere")]
    [InlineData("00AB; DROP")]
    public void AnIdFile_ThatHoldsAnythingButIds_IsIgnored(string text)
    {
        var path = SavedEmail("One.msg", text);

        Assert.Null(AddTaskRequest.ReadEmailId(path));
        Assert.False(AddInLogic.IsOutlookId(text));
    }

    [Fact]
    public void ADiscardedHandOver_TakesItsIdFileWithIt()
    {
        var path = SavedEmail("One.msg", AddInLogic.EmailIdText("00000000AB12", null));

        AddTaskRequest.Discard([path], HandOver);

        Assert.False(File.Exists(AddInLogic.EmailIdFileFor(path)));
        Assert.False(Directory.Exists(Path.GetDirectoryName(path)));
    }

    [Fact]
    public void TheAddInAndTheApp_AgreeOnWhatAnIdIs()
    {
        foreach (var id in new string?[] { "00000000AB12cd", "", null, "xyz", new string('A', 4096), new string('A', 4097) })
        {
            Assert.Equal(AddInLogic.IsOutlookId(id), OutlookEmailId.IsId(id));
        }
    }
}
