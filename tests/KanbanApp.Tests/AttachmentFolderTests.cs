using System.IO;
using System.IO.Compression;
using System.Windows;
using KanbanApp.Services;

namespace KanbanApp.Tests;

// A folder dropped on a task is copied in whole, as a file is, and everything that handles attachments
// (opening, moving, removing, saving a copy, emailing) works for it too.
[Collection(WpfCollection.Name)]
public sealed class AttachmentFolderTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private string Attachments => _temp.File("Attachments");

    private string MakeFolder(string name)
    {
        var folder = _temp.File(name);
        Directory.CreateDirectory(Path.Combine(folder, "Inner"));
        File.WriteAllText(Path.Combine(folder, "top.txt"), "top");
        File.WriteAllText(Path.Combine(folder, "Inner", "deep.txt"), "deep");
        return folder;
    }

    [Fact]
    public void ADroppedFolder_IsCopiedWithEverythingInIt()
    {
        var source = MakeFolder("Photos");

        var copy = OutlookDragDropHelper.CopyFileIntoAttachmentsDir(source, Attachments);

        Assert.Equal(Path.Combine(Attachments, "Photos"), copy);
        Assert.Equal("deep", File.ReadAllText(Path.Combine(copy, "Inner", "deep.txt")));
        Assert.True(File.Exists(Path.Combine(source, "top.txt")), "the original is left alone");
    }

    [Fact]
    public void TheSameFolderTwice_GetsANewName()
    {
        var source = MakeFolder("Photos");

        OutlookDragDropHelper.CopyFileIntoAttachmentsDir(source, Attachments);
        var second = OutlookDragDropHelper.CopyFileIntoAttachmentsDir(source, Attachments);

        Assert.Equal(Path.Combine(Attachments, "Photos (1)"), second);
    }

    [Fact]
    public void AFolderHoldingTheAttachmentsFolder_IsRefused_AndLeavesNothing()
    {
        var source = MakeFolder("Board");
        var attachments = Path.Combine(source, "Attachments");

        Assert.Throws<IOException>(() => OutlookDragDropHelper.CopyFileIntoAttachmentsDir(source, attachments));
        Assert.Empty(Directory.GetFileSystemEntries(attachments));
    }

    [Fact]
    public void AWholeDrive_IsRefused() =>
        Assert.Throws<IOException>(() => AttachmentPaths.FolderName(Path.GetPathRoot(Path.GetTempPath())!));

    [Fact]
    public void AFolderDraggedIn_ComesBackAsOneAttachment() => wpf.Run(() =>
    {
        var data = new DataObject(DataFormats.FileDrop, new[] { MakeFolder("Contracts") });

        var files = OutlookDragDropHelper.ExtractDroppedFiles(data, Attachments);

        var only = Assert.Single(files);
        Assert.Equal("Contracts", only.DisplayName);
        Assert.True(only.WasSaved);
        Assert.True(Directory.Exists(only.FilePath));
    });

    [Fact]
    public void Removing_TakesAWholeFolderAway()
    {
        var copy = OutlookDragDropHelper.CopyFileIntoAttachmentsDir(MakeFolder("Old"), Attachments);

        AttachmentPaths.Delete(copy);

        Assert.False(AttachmentPaths.Exists(copy));
    }

    [Fact]
    public void Inside_MeansStrictlyInside()
    {
        Assert.True(AttachmentPaths.IsInside(Path.Combine(Attachments, "Photos"), Attachments));
        Assert.False(AttachmentPaths.IsInside(Attachments, Attachments));
        Assert.False(AttachmentPaths.IsInside(Attachments + "2", Attachments));
    }

    [Fact]
    public void SavingACopy_OfAFolder_PicksAFreeName()
    {
        var copy = OutlookDragDropHelper.CopyFileIntoAttachmentsDir(MakeFolder("Plans"), Attachments);
        var target = _temp.File("Saved");
        Directory.CreateDirectory(target);

        var first = AttachmentFiles.SaveFolderCopy(copy, target);
        var second = AttachmentFiles.SaveFolderCopy(copy, target);

        Assert.Equal(Path.Combine(target, "Plans"), first);
        Assert.Equal(Path.Combine(target, "Plans (2)"), second);
        Assert.True(File.Exists(Path.Combine(second, "Inner", "deep.txt")));
    }

    [Fact]
    public void Sending_ZipsAFolder_KeepsAFile_AndLeavesOutWhatIsGone()
    {
        var folder = MakeFolder("Drawings");
        var file = _temp.File("letter.txt");
        File.WriteAllText(file, "hi");
        var zipRoot = _temp.File("Zips");

        var sent = AttachmentPaths.ForSending([file, folder, _temp.File("missing.txt")], zipRoot);

        Assert.Equal(2, sent.Count);
        Assert.Equal(file, sent[0]);
        Assert.Equal("Drawings.zip", Path.GetFileName(sent[1]));
        using var zip = ZipFile.OpenRead(sent[1]);
        Assert.Contains(zip.Entries, e => e.FullName.Replace(Path.DirectorySeparatorChar, '/') == "Drawings/Inner/deep.txt");
    }
}
