using System.IO;
using System.IO.Compression;
using KanbanApp.Models;
using KanbanApp.Services;
using KanbanApp.ViewModels;

namespace KanbanApp.Tests;

// Export Tasks writes a .kanbanexport package; Import Tasks (or a double-click) brings it into another task file whole:
// every field, formatted notes, colour, attached files and the links between the exported tasks.
[Collection(WpfCollection.Name)]
public sealed class TaskExportTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private static List<CardViewModel> Import(MainViewModel board, string packagePath, string workDir)
    {
        var package = TaskPackage.Open(packagePath, workDir);
        var rows = ImportService.ReadTasks(package.WorkbookPath, board.ActiveCustomFields);
        return board.ImportCards(rows, markForReview: false, afterImport: imported => board.ApplyPackage(package, imported));
    }

    [Fact]
    public void AnExport_ArrivesWhole_InAnotherTaskFile_AndAgainUpdatesRatherThanDuplicates() => wpf.Run(() =>
    {
        var source = new MainViewModel(new DatabaseService(_temp.File("source.db")));
        var todo = source.Columns.Single(c => c.Name == "To Do");
        var report = source.AddCard("Write report", todo, source.Projects.First(), "High", new DateTime(2026, 12, 20), null, false, null, null,
            notes: "Hello bold", color: "Blue");
        var figures = source.AddCard("Gather figures", todo, source.Projects.First(), "Normal", null, null, false, null, null);

        source.SaveRichNotes(report, [RichBlock.Of(new RichParagraph(NotesAlign.Left, [new RichRun("Hello "), new RichRun("bold", Bold: true)]))]);
        var attached = _temp.File("figures.txt");
        File.WriteAllText(attached, "1, 2, 3");
        source.AddAttachmentToCard(report, attached, "figures.txt");
        Assert.Equal(0, source.SetCardLinks(report, [new CardLink(report.Id, figures.Id, LinkKind.DependsOn)]));

        var package = _temp.File("out" + TaskPackage.Extension);
        source.ExportTasks([report, figures], package);
        Assert.True(TaskPackage.IsPackage(package));
        Assert.True(TaskFileType.IsOpenableFile(package));

        var target = new MainViewModel(new DatabaseService(_temp.File("target.db")));
        Import(target, package, _temp.File("work1"));

        var all = target.Columns.SelectMany(c => c.Cards).ToList();
        var copy = all.Single(c => c.Title == "Write report");
        var other = all.Single(c => c.Title == "Gather figures");
        Assert.Equal(report.ShareId, copy.ShareId);
        Assert.Equal("High", copy.Priority);
        Assert.Equal("Blue", copy.Color);
        Assert.NotNull(target.RichNotesOf(copy));
        var attachment = Assert.Single(copy.Attachments);
        Assert.Equal("figures.txt", attachment.DisplayName);
        Assert.Equal("1, 2, 3", File.ReadAllText(attachment.FilePath));
        Assert.StartsWith(Path.GetFullPath(target.AttachmentsDir), Path.GetFullPath(attachment.FilePath), StringComparison.OrdinalIgnoreCase);
        Assert.Contains(new CardLink(copy.Id, other.Id, LinkKind.DependsOn), target.Links);

        // The same export again: the same two tasks, one attachment each time, no second copy.
        Import(target, package, _temp.File("work2"));
        all = target.Columns.SelectMany(c => c.Cards).ToList();
        Assert.Equal(2, all.Count);
        Assert.Single(all.Single(c => c.Title == "Write report").Attachments);
    });

    [Fact]
    public void AnExport_OfTasksThatAreNotLinked_CarriesNoLinkToATaskLeftBehind() => wpf.Run(() =>
    {
        var source = new MainViewModel(new DatabaseService(_temp.File("source.db")));
        var todo = source.Columns.Single(c => c.Name == "To Do");
        var a = source.AddCard("A", todo, source.Projects.First(), "Normal", null, null, false, null, null);
        var b = source.AddCard("B", todo, source.Projects.First(), "Normal", null, null, false, null, null);
        source.SetCardLinks(a, [new CardLink(Math.Min(a.Id, b.Id), Math.Max(a.Id, b.Id), LinkKind.Related)]);

        var package = _temp.File("a" + TaskPackage.Extension);
        source.ExportTasks([a], package);

        var opened = TaskPackage.Open(package, _temp.File("work"));
        Assert.Single(opened.Manifest.Tasks);
        Assert.Empty(opened.Manifest.Links);
    });

    // A package from anyone: an entry whose name climbs out of the folder it is unpacked into is not written.
    [Fact]
    public void AnEntryNamedToClimbOut_IsNotUnpacked()
    {
        var package = _temp.File("bad" + TaskPackage.Extension);
        ImportService.SaveTasksFile(_temp.File("t.xlsx"), [new ImportedTaskRow { Title = "x" }]);
        using (var zip = ZipFile.Open(package, ZipArchiveMode.Create))
        {
            zip.CreateEntryFromFile(_temp.File("t.xlsx"), TaskPackage.WorkbookName);
            using var writer = new StreamWriter(zip.CreateEntry("attachments/../../escaped.txt").Open());
            writer.Write("no");
        }

        var work = _temp.File("work");
        var opened = TaskPackage.Open(package, work);

        Assert.False(File.Exists(Path.Combine(work, "escaped.txt")));
        Assert.False(File.Exists(_temp.File("escaped.txt")));
        Assert.Null(TaskPackage.LocalPath(opened, new PackagedAttachment { Path = "attachments/../../escaped.txt" }));
        Assert.Single(ImportService.ReadTasks(opened.WorkbookPath));
    }

    [Fact]
    public void ImportTasks_TakesAPackageDroppedOnIt() =>
        Assert.True(ImportDrop.IsExcelFile("C:\\x\\tasks" + TaskPackage.Extension));
}
