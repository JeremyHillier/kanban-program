using System.Diagnostics;
using System.Runtime.InteropServices;

namespace KanbanApp.Services;

// A task link was clicked while the app is already open: Windows starts a second copy with the link,
// and that copy hands the link to the open one (MainWindow.TaskLinks) and exits, rather than telling
// the user "already open". Only ever sends text; the open copy checks it is exactly a task link.
internal static class TaskLinkForwarder
{
    private const uint AbortIfHung = 0x0002;

    // True when an open copy took the link.
    public static bool TrySend(string link)
    {
        using var me = Process.GetCurrentProcess();
        foreach (var other in Process.GetProcessesByName(me.ProcessName))
        {
            using (other)
            {
                if (other.Id == me.Id || other.MainWindowHandle == IntPtr.Zero) continue;
                // Only a copy of this same build: a Test and a Production copy can be open together, and an older copy
                // says it took whatever it is sent, even what it cannot use.
                if (!IsSameBuild(other.MainWindowTitle)) continue;
                if (Deliver(other.MainWindowHandle, link)) return true;
            }
        }
        return false;
    }

    // True when an open copy took every text. It waits up to `wait` for that copy to be ready: right after a first
    // start the board is still loading and nothing answers yet, which is what a second click of Outlook's Add to
    // Kanban button meets.
    public static bool TrySendAll(IReadOnlyList<string> texts, TimeSpan wait)
    {
        var until = DateTime.UtcNow + wait;
        var sent = 0;
        foreach (var text in texts)
        {
            while (!TrySend(text))
            {
                if (DateTime.UtcNow >= until) return sent > 0;
                Thread.Sleep(250);
            }
            sent++;
        }
        return sent > 0;
    }

    // The board's title is this build's name, alone or followed by " - " and the task file's name (MainViewModel.WindowTitle).
    internal static bool IsSameBuild(string? windowTitle) =>
        windowTitle is not null && (windowTitle == AppChannel.DisplayName || windowTitle.StartsWith(AppChannel.DisplayName + " - ", StringComparison.Ordinal));

    private static bool Deliver(IntPtr window, string link)
    {
        var data = TaskLinkMessage.Allocate(link, out var text);
        try
        {
            AllowSetForegroundWindow(-1); // this copy was just started by a click, so it may let the open one come forward
            // The open copy answers 1 when it took the link; 0 (or no answer within 5 s) means try the next one.
            return SendMessageTimeout(window, TaskLinkMessage.WmCopyData, IntPtr.Zero, data, AbortIfHung, 5000, out var result) != IntPtr.Zero && result == 1;
        }
        finally
        {
            Marshal.FreeHGlobal(text);
            Marshal.FreeHGlobal(data);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool AllowSetForegroundWindow(int processId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(IntPtr window, int message, IntPtr wParam, IntPtr lParam, uint flags, uint timeoutMs, out IntPtr result);
}
