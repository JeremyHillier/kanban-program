using System.IO;
using System.IO.Compression;

namespace KanbanApp.Services;

// An attachment is a file, or a whole folder dropped on a task, copied in with everything inside it. These answer
// for either, so opening, moving, removing and sending an attachment never has to ask which it is.
public static class AttachmentPaths
{
    public static bool Exists(string path) => File.Exists(path) || Directory.Exists(path);

    public static bool IsFolder(string path) => Directory.Exists(path);

    public static void Delete(string path)
    {
        if (File.Exists(path)) File.Delete(path);
        else if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
    }

    public static void Move(string from, string to)
    {
        if (Directory.Exists(from)) Directory.Move(from, to);
        else File.Move(from, to);
    }

    // Strictly inside the folder: never the folder itself, and never a neighbour whose name merely starts the same.
    public static bool IsInside(string path, string folder)
    {
        var parent = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)) + Path.DirectorySeparatorChar;
        return Path.GetFullPath(path).StartsWith(parent, StringComparison.OrdinalIgnoreCase);
    }

    // The name a dropped folder is kept under. A whole drive has none, so it can't be attached.
    public static string FolderName(string folder)
    {
        var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)));
        if (string.IsNullOrEmpty(name)) throw new IOException("A whole drive can't be attached. Drop the folders or files on it instead.");
        return name;
    }

    // A folder with everything in it. A folder that holds the place it would be copied to is refused, since the copy
    // would never end. Links to other folders (junctions) inside it are left out for the same reason.
    public static void CopyFolder(string source, string destination)
    {
        if (IsInside(destination, source) || SamePlace(source, destination))
        {
            throw new IOException("This folder holds the place the copy would go, so it can't be copied there. Drop a folder that is not the task file's own folder.");
        }
        CopyInto(source, destination);
    }

    private static bool SamePlace(string a, string b) => string.Equals(
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)), StringComparison.OrdinalIgnoreCase);

    private static void CopyInto(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.GetFiles(source)) File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));
        foreach (var folder in Directory.GetDirectories(source))
        {
            if (new DirectoryInfo(folder).Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
            CopyInto(folder, Path.Combine(destination, Path.GetFileName(folder)));
        }
    }

    // Where folders are zipped for sending. Emptied each time, as Outlook keeps its own copy once a file is attached.
    public static string ZipRoot => Path.Combine(Path.GetTempPath(), "KanbanApp", "Zipped Folders");

    // What can go into an email or an appointment: each file as it is, and each folder as a .zip of it under its own
    // name. Anything no longer there, or a folder that can't be zipped (a file in it is locked), is left out.
    public static List<string> ForSending(IEnumerable<string> paths, string zipRoot)
    {
        try { if (Directory.Exists(zipRoot)) Directory.Delete(zipRoot, recursive: true); } catch { /* an old zip still open somewhere */ }

        var result = new List<string>();
        var n = 0;
        foreach (var path in paths)
        {
            if (File.Exists(path))
            {
                result.Add(path);
                continue;
            }
            if (!Directory.Exists(path)) continue;

            try
            {
                var holder = Path.Combine(zipRoot, (++n).ToString(System.Globalization.CultureInfo.InvariantCulture));
                Directory.CreateDirectory(holder);
                var zip = Path.Combine(holder, FolderName(path) + ".zip");
                ZipFile.CreateFromDirectory(path, zip, CompressionLevel.Optimal, includeBaseDirectory: true);
                result.Add(zip);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Left out, as a missing file is.
            }
        }
        return result;
    }
}
