using System.Runtime.CompilerServices;
using KanbanApp.Services;
using KanbanApp.ViewModels;

namespace KanbanApp.Tests;

// The tests never write the real registry: the copy of the setting for the Outlook add-in goes nowhere unless a test
// catches it.
internal static class NoRegistryWrites
{
    [ModuleInitializer]
    internal static void Install() => OutlookButtonSettings.WriteMarkEmailsRead = _ => { };
}

// Settings, General tab: mark emails as read when Outlook's Add to Kanban button adds them (Services/OutlookButtonSettings).
[Collection(WpfCollection.Name)]
public sealed class OutlookButtonSettingsTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose()
    {
        NoRegistryWrites.Install();
        _temp.Dispose();
    }

    [Fact]
    public void TheChoice_IsOffAtFirst_KeptInTheTaskFile_AndCopiedForTheAddIn() => wpf.Run(() =>
    {
        var written = new List<bool>();
        OutlookButtonSettings.WriteMarkEmailsRead = written.Add;
        var path = _temp.File("board.db");
        var board = new MainViewModel(new DatabaseService(path));
        Assert.False(board.MarkOutlookEmailsRead);

        board.SetMarkOutlookEmailsRead(true);

        Assert.Equal([true], written);
        Assert.True(new MainViewModel(new DatabaseService(path)).MarkOutlookEmailsRead);
    });

    [Fact]
    public void CancelInSettings_PutsTheChoiceBack_ForTheAddInToo() => wpf.Run(() =>
    {
        var written = new List<bool>();
        OutlookButtonSettings.WriteMarkEmailsRead = written.Add;
        var board = new MainViewModel(new DatabaseService(_temp.File("board.db")));
        var opened = board.CaptureSettings();

        board.SetMarkOutlookEmailsRead(true);
        board.RestoreSettings(opened);

        Assert.False(board.MarkOutlookEmailsRead);
        Assert.False(written[^1]);
    });

    [Fact]
    public void ARegistryThatCannotBeWritten_IsNoReasonToFail()
    {
        OutlookButtonSettings.WriteMarkEmailsRead = _ => throw new UnauthorizedAccessException();
        OutlookButtonSettings.SetMarkEmailsRead(true);
    }
}
