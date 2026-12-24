using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace KanbanOutlookAddIn;

// One item the click took from Outlook. Owned means this code holds its own reference to it and must release it;
// an item that Outlook handed over as the click's context is Outlook's to release.
internal sealed class PickedItem
{
    public PickedItem(object item, bool owned)
    {
        Item = item;
        Owned = owned;
    }

    public object Item { get; }
    public bool Owned { get; }
}

// Reads Outlook with late-bound calls (dynamic), as the app itself does, so no Office assembly is referenced. Every COM
// object taken from a selection is released.
internal static class OutlookItems
{
    private const int ClassExplorer = 34;
    private const int ClassInspector = 35;
    private const int ClassSelection = 74;
    private const int SaveAsUnicodeMsg = 9; // OlSaveAsType.olMSGUnicode

    // What the click acts on: the selected items, or the email open in its own window. The ribbon says which in its
    // context; if that is not recognised, the active window is used.
    public static List<PickedItem> Pick(object? context, object? application)
    {
        var picked = new List<PickedItem>();
        if (context != null && TryPick(context, picked)) return picked;
        if (application == null) return picked;

        object? inspector = null;
        object? explorer = null;
        try
        {
            inspector = ((dynamic)application).ActiveInspector();
            if (inspector != null && TryPick(inspector, picked)) return picked;

            explorer = ((dynamic)application).ActiveExplorer();
            if (explorer != null) TryPick(explorer, picked);
        }
        catch (Exception)
        {
            // Nothing selectable: the caller says so.
        }
        finally
        {
            Release(inspector);
            Release(explorer);
        }
        return picked;
    }

    private static bool TryPick(object context, List<PickedItem> picked)
    {
        int kind;
        try
        {
            kind = (int)((dynamic)context).Class;
        }
        catch (Exception)
        {
            return false;
        }

        switch (kind)
        {
            case ClassExplorer:
                object? selection = null;
                try
                {
                    selection = ((dynamic)context).Selection;
                    if (selection != null) AddAll(selection, picked);
                }
                finally
                {
                    Release(selection);
                }
                return true;

            case ClassInspector:
                object? item = ((dynamic)context).CurrentItem;
                if (item != null) picked.Add(new PickedItem(item, true));
                return true;

            case ClassSelection:
                AddAll(context, picked);
                return true;

            default:
                picked.Add(new PickedItem(context, false)); // the item itself
                return true;
        }
    }

    private static void AddAll(object selection, List<PickedItem> picked)
    {
        int count = ((dynamic)selection).Count;
        for (var i = 1; i <= count; i++)
        {
            object item = ((dynamic)selection).Item(i);
            picked.Add(new PickedItem(item, true));
        }
    }

    public static bool IsUsable(object item)
    {
        try
        {
            return AddInLogic.IsAcceptedItemClass((int)((dynamic)item).Class);
        }
        catch (Exception)
        {
            return false;
        }
    }

    // Saves the item as a Unicode .msg in the folder, named after its subject. Returns the path.
    public static string Save(object item, string folder, ISet<string> usedNames)
    {
        string subject;
        try
        {
            subject = ((dynamic)item).Subject as string ?? string.Empty;
        }
        catch (Exception)
        {
            subject = string.Empty;
        }

        var name = AddInLogic.SafeFileName(subject, AddInLogic.MaxNameLength(folder));
        var file = AddInLogic.UniqueFileName(name, ".msg", used => usedNames.Contains(used.ToUpperInvariant()));
        usedNames.Add(file.ToUpperInvariant());

        var path = Path.Combine(folder, file);
        ((dynamic)item).SaveAs(path, SaveAsUnicodeMsg);
        return path;
    }

    // Writes, beside the saved copy, which email it is, so the app can mark it read once the task is saved (if its
    // Settings say so). Only for an email or a meeting request: an appointment has no read state. Never throws: without
    // the file the email is simply left as it is.
    public static void SaveId(object item, string msgPath)
    {
        object? folder = null;
        try
        {
            if (!AddInLogic.HasReadState((int)((dynamic)item).Class)) return;

            var entryId = ((dynamic)item).EntryID as string;
            if (!AddInLogic.IsOutlookId(entryId)) return; // an email not yet kept in a mailbox has none

            string? storeId = null;
            try
            {
                folder = ((dynamic)item).Parent;
                storeId = folder == null ? null : ((dynamic)folder).StoreID as string;
            }
            catch (Exception)
            {
                // The default mailbox is tried.
            }
            if (!AddInLogic.IsOutlookId(storeId)) storeId = null;

            File.WriteAllText(AddInLogic.EmailIdFileFor(msgPath), AddInLogic.EmailIdText(entryId!, storeId));
        }
        catch (Exception)
        {
            // Left unread.
        }
        finally
        {
            Release(folder);
        }
    }

    public static void Release(IEnumerable<PickedItem> picked)
    {
        foreach (var p in picked)
        {
            if (p.Owned) Release(p.Item);
        }
    }

    private static void Release(object? comObject)
    {
        if (comObject == null) return;
        try
        {
            Marshal.ReleaseComObject(comObject);
        }
        catch (Exception)
        {
            // Not a COM object, or already released.
        }
    }
}
