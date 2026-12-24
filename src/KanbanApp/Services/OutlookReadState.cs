using System.Diagnostics;
using System.Runtime.InteropServices;

namespace KanbanApp.Services;

// Which email in Outlook a hand-over file is a copy of: Outlook's own id for the item, and for the mailbox it is in
// (null means the default one). Both are hexadecimal text, and nothing else is ever accepted as one.
public sealed record OutlookEmailId(string EntryId, string? StoreId)
{
    internal static bool IsId(string? id) => id is { Length: > 0 and <= 4096 } && id.All(Uri.IsHexDigit);
}

// Marks the emails that started a task as read in classic Outlook, once the task has been saved (Settings, General
// tab, Mark emails as read). Before 0.189.0 the Outlook button did this at the click, so an email was marked read
// even when the task was then cancelled or could not be started. Now a cancelled or refused task leaves it unread.
//
// Outlook is asked from a thread of its own, so a busy Outlook never holds up the board, and only when Outlook is
// running: it is never started for this. Nothing here can fail the task: an email that cannot be found or changed
// is left as it is.
public static class OutlookReadState
{
    // Swapped by the tests (NoOutlookCalls), which must never talk to the real Outlook.
    internal static Action<IReadOnlyList<OutlookEmailId>> Mark = MarkOnItsOwnThread;

    // After the New Task window that Outlook's button opened has closed: the emails are marked only when the task was
    // saved and the task file's Settings ask for it.
    public static void AfterTaskFromOutlook(bool taskSaved, bool markWanted, IReadOnlyList<OutlookEmailId> emails)
    {
        if (!taskSaved || !markWanted || emails.Count == 0) return;
        Mark(emails);
    }

    private static void MarkOnItsOwnThread(IReadOnlyList<OutlookEmailId> emails)
    {
        var thread = new Thread(() => MarkInOutlook(emails)) { IsBackground = true, Name = "Mark Outlook emails read" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    private static void MarkInOutlook(IReadOnlyList<OutlookEmailId> emails)
    {
        object? application = null;
        object? session = null;
        try
        {
            if (Process.GetProcessesByName("OUTLOOK").Length == 0) return; // closed since the click: left unread

            var outlookType = Type.GetTypeFromProgID("Outlook.Application");
            if (outlookType is null) return;

            // Outlook runs as one instance, so this attaches to the one that is open (as OutlookEmailHelper does).
            application = Activator.CreateInstance(outlookType);
            if (application is null) return;
            session = ((dynamic)application).Session;
            if (session is null) return;

            foreach (var email in emails) MarkOne(session, email);
        }
        catch (Exception)
        {
            // Outlook said no, or went away: the emails stay as they are.
        }
        finally
        {
            Release(session);
            Release(application);
        }
    }

    private static void MarkOne(object session, OutlookEmailId email)
    {
        object? item = null;
        try
        {
            item = email.StoreId is { } store ? ((dynamic)session).GetItemFromID(email.EntryId, store) : ((dynamic)session).GetItemFromID(email.EntryId);
            if (item is null) return;

            dynamic d = item;
            if (!(bool)d.UnRead) return;
            d.UnRead = false;
            d.Save();
        }
        catch (Exception)
        {
            // Moved or deleted since, or in a read-only folder: left as it is.
        }
        finally
        {
            Release(item);
        }
    }

    private static void Release(object? comObject)
    {
        if (comObject is null || !Marshal.IsComObject(comObject)) return;
        try
        {
            Marshal.ReleaseComObject(comObject);
        }
        catch (Exception)
        {
            // Already released.
        }
    }
}
