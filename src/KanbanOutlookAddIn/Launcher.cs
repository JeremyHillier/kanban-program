using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace KanbanOutlookAddIn;

// Finds the app, makes the hand-over folder for a click, and starts the app with what was saved. Nothing here goes
// anywhere but this computer's own temp folder and the app's own exe.
internal static class Launcher
{
    private static string Root => Path.Combine(Path.GetTempPath(), AddInLogic.HandOverFolderName(Identity.IsTest));

    // Where the app is, from the task link registration the app writes each time it starts (and Setup writes at
    // install), so a moved or reinstalled app is always found. The 64-bit view first: the app is 64-bit, and a 32-bit
    // Outlook would otherwise be shown the 32-bit copy of Software\Classes.
    public static string? FindApp()
    {
        var scheme = AddInLogic.LinkSchemeFor(Identity.IsTest);
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            try
            {
                using (var hive = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, view))
                using (var key = hive.OpenSubKey(@"Software\Classes\" + scheme + @"\shell\open\command"))
                {
                    var exe = AddInLogic.ExePathFromCommand(key?.GetValue(null) as string);
                    if (exe != null && File.Exists(exe)) return exe;
                }
            }
            catch (Exception)
            {
                // Try the other view.
            }
        }
        return null;
    }

    // The app's Settings choice to mark the handed-over emails as read, from the copy the app keeps in the registry.
    public static bool MarkEmailsReadWanted()
    {
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            try
            {
                using (var hive = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, view))
                using (var key = hive.OpenSubKey(AddInLogic.SettingsKeyFor(Identity.IsTest)))
                {
                    if (key != null) return AddInLogic.IsOn(key.GetValue(AddInLogic.MarkEmailsReadValue));
                }
            }
            catch (Exception)
            {
                // Try the other view.
            }
        }
        return false;
    }

    // A new folder for this click's copies.
    public static string NewBatchFolder()
    {
        var unique = Guid.NewGuid().ToString("N").Substring(0, 6);
        var folder = Path.Combine(Root, AddInLogic.BatchFolderName(DateTime.Now, unique));
        Directory.CreateDirectory(folder);
        return folder;
    }

    // The app is started once with every saved email. It may let the board come in front of Outlook, which is in front now.
    public static void Start(string exe, IEnumerable<string> paths, bool waiting)
    {
        AllowSetForegroundWindow(-1); // ASFW_ANY
        var info = new ProcessStartInfo
        {
            FileName = exe,
            Arguments = AddInLogic.BuildArguments(paths, waiting),
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(exe) ?? string.Empty,
        };
        using (Process.Start(info))
        {
        }
    }

    public static void Remove(string folder)
    {
        try
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
        catch (Exception)
        {
            // Tidied away by a later click.
        }
    }

    // Folders the app never collected (it was not installed, or was closed in between) are removed a day later.
    public static void PruneOld()
    {
        try
        {
            if (!Directory.Exists(Root)) return;
            foreach (var folder in Directory.GetDirectories(Root))
            {
                if (AddInLogic.IsStale(Directory.GetCreationTimeUtc(folder), DateTime.UtcNow)) Remove(folder);
            }
        }
        catch (Exception)
        {
            // Best effort.
        }
    }

    [DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(int processId);
}
