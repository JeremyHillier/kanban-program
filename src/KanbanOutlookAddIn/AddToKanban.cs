using System;
using System.Collections.Generic;
using System.Linq;

namespace KanbanOutlookAddIn;

// What one click of the button does. Never throws: every problem becomes a plain message.
internal static class AddToKanban
{
    public static void Run(object? context, object? application, bool waiting)
    {
        var picked = OutlookItems.Pick(context, application);
        string? batch = null;
        try
        {
            var usable = picked.Where(p => OutlookItems.IsUsable(p.Item)).ToList();
            if (usable.Count == 0)
            {
                Messages.Tell(picked.Count == 0
                    ? "Select an email first, then click Add to Kanban."
                    : "Add to Kanban takes emails, meeting requests and appointments. Nothing selected is one of those.");
                return;
            }

            var exe = Launcher.FindApp();
            if (exe == null)
            {
                Messages.Tell(AddInLogic.NotInstalledMessage);
                return;
            }

            batch = Launcher.NewBatchFolder();
            var used = new HashSet<string>();
            var saved = new List<string>();
            foreach (var p in usable)
            {
                try
                {
                    var path = OutlookItems.Save(p.Item, batch, used);
                    saved.Add(path);
                    OutlookItems.SaveId(p.Item, path); // the app marks it read once the task is saved, if its Settings say so
                }
                catch (Exception)
                {
                    // Counted below.
                }
            }

            if (saved.Count == 0)
            {
                Messages.Tell("The email could not be saved, so no task was started.");
                return;
            }

            Launcher.Start(exe, saved, waiting);
            batch = null; // the app takes the copies from here and removes them

            if (saved.Count < usable.Count)
            {
                Messages.Tell((usable.Count - saved.Count) + " of the " + usable.Count + " emails could not be saved. The new task has the others.");
            }
        }
        finally
        {
            if (batch != null) Launcher.Remove(batch);
            OutlookItems.Release(picked);
            Launcher.PruneOld();
        }
    }
}
