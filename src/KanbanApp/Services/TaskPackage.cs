using System.IO;
using System.IO.Compression;
using System.Text.Json;
using KanbanApp.Models;

namespace KanbanApp.Services;

// An export of tasks to take to another task file or another PC: one .kanbanexport file, a zip holding
//   tasks.xlsx           the same workbook an emailed task carries (ImportService), so every field travels the
//                        way it already does, Task ID included - importing it again updates the same tasks;
//   kanban-export.json   what the workbook cannot hold: formatted notes, colour, the links between the exported
//                        tasks, and where each task's attached files are in the zip;
//   attachments/<n>/...  the attached files and folders themselves.
// Reading one never runs anything: the workbook is read as data, the formatting goes through RichNotes'
// own checks, and attached files are only copied into the Attachments folder. Entry names that would land
// outside the folder they are unpacked into are refused.
public static class TaskPackage
{
    public const string ManifestName = "kanban-export.json";
    public const string WorkbookName = "tasks.xlsx";
    private const string AttachmentsPrefix = "attachments/";
    private const int CurrentFormat = 1;

    // Far beyond any real export; a zip that claims more is refused rather than filling the disk.
    private const long MaxUnpackedBytes = 4L * 1024 * 1024 * 1024;
    private const long MaxManifestBytes = 32L * 1024 * 1024;

    // The Test build has its own, so the two never open each other's files.
    public static string Extension => AppChannel.IsTest ? ".kanbanexport-test" : ".kanbanexport";

    // Whether the name ends in this build's export extension, existing or not (a file chosen or dropped for import).
    public static bool IsPackagePath(string? path) =>
        !string.IsNullOrWhiteSpace(path) && Unquote(path).EndsWith(Extension, StringComparison.OrdinalIgnoreCase);

    // Whether a start-up argument or a forwarded path is one of this build's export files that exists.
    public static bool IsPackage(string? path) => IsPackagePath(path) && File.Exists(Unquote(path!));

    // A path as Windows passes it on a command line or a drop may carry spaces and quotes around it.
    private static string Unquote(string path) => path.Trim().Trim('"');

    // Writes the package: rows for the workbook, the manifest, and each task's attachments by its Task ID.
    // Written beside the target first and moved into place, so a failure never leaves half a file.
    public static void Write(string path, IReadOnlyList<ImportedTaskRow> rows, IReadOnlyList<CustomFieldDef>? customFields,
        TaskPackageManifest manifest, IReadOnlyDictionary<string, IReadOnlyList<(string FilePath, string DisplayName)>> attachments)
    {
        var temp = path + ".part";
        var workbook = Path.Combine(Path.GetTempPath(), $"kanban-export-{Guid.NewGuid():N}.xlsx");
        try
        {
            ImportService.SaveTasksFile(workbook, rows, customFields);

            using (var zip = ZipFile.Open(temp, ZipArchiveMode.Create))
            {
                zip.CreateEntryFromFile(workbook, WorkbookName, CompressionLevel.Optimal);
                AddAttachments(zip, manifest, attachments);
                AddManifest(zip, manifest);
            }

            File.Move(temp, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
            if (File.Exists(workbook)) File.Delete(workbook);
        }
    }

    // Packs each task's attached files and folders as attachments/<n>/<name>, n counting across the whole export so
    // two files of the same name never meet, and records in the manifest where each one went. Whatever the manifest
    // listed before is replaced; a file no longer on disk is left out.
    private static void AddAttachments(ZipArchive zip, TaskPackageManifest manifest,
        IReadOnlyDictionary<string, IReadOnlyList<(string FilePath, string DisplayName)>> attachments)
    {
        var n = 0;
        foreach (var task in manifest.Tasks)
        {
            task.Attachments = [];
            if (!attachments.TryGetValue(task.ShareId, out var files)) continue;

            foreach (var (filePath, displayName) in files)
            {
                if (!AttachmentPaths.Exists(filePath)) continue; // gone from disk: nothing to send
                n++;
                var isFolder = AttachmentPaths.IsFolder(filePath);
                var name = SafeName(isFolder ? AttachmentPaths.FolderName(filePath) : Path.GetFileName(filePath));
                var entryRoot = $"{AttachmentsPrefix}{n}/{name}";
                if (isFolder)
                {
                    foreach (var file in Directory.EnumerateFiles(filePath, "*", SearchOption.AllDirectories))
                    {
                        var relative = Path.GetRelativePath(filePath, file).Replace('\\', '/');
                        zip.CreateEntryFromFile(file, $"{entryRoot}/{relative}", CompressionLevel.Optimal);
                    }
                    zip.CreateEntry($"{entryRoot}/"); // an empty folder still arrives
                }
                else
                {
                    zip.CreateEntryFromFile(filePath, entryRoot, CompressionLevel.Optimal);
                }
                task.Attachments.Add(new PackagedAttachment { Path = entryRoot, DisplayName = displayName, IsFolder = isFolder });
            }
        }
    }

    // The manifest goes in last, once AddAttachments has filled in where the files are, stamped with the format and
    // the version that wrote it.
    private static void AddManifest(ZipArchive zip, TaskPackageManifest manifest)
    {
        manifest.Format = CurrentFormat;
        manifest.AppVersion = DatabaseService.RunningAppVersion;
        var entry = zip.CreateEntry(ManifestName, CompressionLevel.Optimal);
        using var stream = entry.Open();
        JsonSerializer.Serialize(stream, manifest, JsonOptions);
    }

    // Unpacks a package into a new folder under workDir. Returns the workbook to read, the manifest, and the
    // folder the attachments were unpacked into (manifest paths resolve against it through LocalPath).
    public static OpenedPackage Open(string path, string workDir)
    {
        var root = Path.Combine(workDir, "package-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        using var zip = ZipFile.OpenRead(Unquote(path));
        if (zip.Entries.Sum(e => e.Length) > MaxUnpackedBytes) throw new InvalidDataException("The export is larger than the program will unpack.");

        var workbookEntry = zip.GetEntry(WorkbookName) ?? throw new InvalidDataException("The export has no tasks in it.");
        var workbook = Path.Combine(root, WorkbookName);
        workbookEntry.ExtractToFile(workbook);

        TaskPackageManifest manifest = new();
        if (zip.GetEntry(ManifestName) is { } manifestEntry)
        {
            if (manifestEntry.Length > MaxManifestBytes) throw new InvalidDataException("The export's details are larger than the program will read.");
            using var stream = manifestEntry.Open();
            manifest = JsonSerializer.Deserialize<TaskPackageManifest>(stream, JsonOptions) ?? new TaskPackageManifest();
        }

        foreach (var entry in zip.Entries)
        {
            if (!entry.FullName.StartsWith(AttachmentsPrefix, StringComparison.Ordinal)) continue;
            if (InsideRoot(root, entry.FullName) is not { } target) continue; // a name trying to climb out

            if (entry.FullName.EndsWith('/'))
            {
                Directory.CreateDirectory(target);
                continue;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            entry.ExtractToFile(target, overwrite: true);
        }

        return new OpenedPackage(workbook, manifest, root);
    }

    // Where an attachment of the manifest was unpacked, or null when the name is not one of ours or is not there.
    public static string? LocalPath(OpenedPackage package, PackagedAttachment attachment)
    {
        if (string.IsNullOrWhiteSpace(attachment.Path) || !attachment.Path.StartsWith(AttachmentsPrefix, StringComparison.Ordinal)) return null;

        var local = InsideRoot(package.Root, attachment.Path.TrimEnd('/'));
        return local is not null && AttachmentPaths.Exists(local) ? local : null;
    }

    // The full path a zip name (forward slashes) stands for under root, or null when ".." or a backslash in it would
    // land outside root. Both unpacking and looking a file up go through this, so neither trusts a name in the zip.
    private static string? InsideRoot(string root, string zipName)
    {
        var full = Path.GetFullPath(Path.Combine(root, zipName.Replace('/', Path.DirectorySeparatorChar)));
        return AttachmentPaths.IsInside(full, root) ? full : null;
    }

    // A file name safe in a zip and on Windows.
    private static string SafeName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(name.Select(c => invalid.Contains(c) || c == '/' ? '_' : c).ToArray()).Trim().Trim('.');
        return cleaned.Length == 0 ? "attachment" : cleaned;
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
}

// A package unpacked by Open: the workbook for the ordinary import, the manifest, and the folder holding both and
// the attachments. The folder is under the caller's work folder, which the caller clears.
public sealed record OpenedPackage(string WorkbookPath, TaskPackageManifest Manifest, string Root);

// What the workbook cannot carry. Keyed by Task ID, which every exported task has. The property names are the
// file format: a rename would leave exports already made unreadable.
public sealed class TaskPackageManifest
{
    // Stamped by Write (1 so far) with the version that wrote it, so a later version can tell an older layout;
    // nothing reads them yet.
    public int Format { get; set; }
    public string? AppVersion { get; set; }
    public List<PackagedTask> Tasks { get; set; } = [];
    public List<PackagedLink> Links { get; set; } = [];
}

// One exported task's extras, matched to its workbook row by ShareId (the Task ID).
public sealed class PackagedTask
{
    public string ShareId { get; set; } = string.Empty;
    public string? Color { get; set; }
    // The formatted notes (RichNotes JSON) and the plain Notes they were made from; applied only where they still match.
    public string? RichNotes { get; set; }
    public string? RichNotesPlain { get; set; }
    public List<PackagedAttachment> Attachments { get; set; } = [];
}

// One attached file or folder: Path is its zip name (attachments/<n>/<name>, a folder's without the trailing slash),
// DisplayName the name the task showed it under.
public sealed class PackagedAttachment
{
    public string Path { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsFolder { get; set; }
}

// A link between two exported tasks, by their Task IDs, read as CardLink reads (From ... To).
public sealed class PackagedLink
{
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
    public LinkKind Kind { get; set; }
}
