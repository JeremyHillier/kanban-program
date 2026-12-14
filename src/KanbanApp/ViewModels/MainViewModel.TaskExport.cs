using System.IO;
using KanbanApp.Models;
using KanbanApp.Services;

namespace KanbanApp.ViewModels;

// Exporting tasks to a .kanbanexport package (Services/TaskPackage) and taking in what a package carries beyond its
// workbook when one is imported: formatted notes, colour, attached files and the links between the exported tasks.
// The workbook itself goes through the ordinary import, so Task IDs, clashes and the review screen work as they do
// for an emailed task.
public partial class MainViewModel
{
    // The tasks the board shows now, whatever filters, hidden columns and lanes leave in view, in board order.
    public List<CardViewModel> VisibleTasks() =>
        Columns.Where(c => !c.IsHidden).SelectMany(c => c.Cards).Where(c => c.IsVisible).ToList();

    // Writes the package. Every task gets its permanent Task ID first (as emailing does), so an import of the
    // export, or of one sent back, finds the same tasks.
    public void ExportTasks(IReadOnlyList<CardViewModel> cards, string path)
    {
        var rows = cards.Select(card => OutlookEmailHelper.BuildImportRow(card, this)).ToList();
        var manifest = new TaskPackageManifest();
        var attachments = new Dictionary<string, IReadOnlyList<(string FilePath, string DisplayName)>>(StringComparer.OrdinalIgnoreCase);
        var shareIds = new Dictionary<int, string>();

        foreach (var (card, row) in cards.Zip(rows))
        {
            if (row.ShareId is not { } shareId) continue;
            shareIds[card.Id] = shareId;

            var rich = _db.GetRichNotes(card.Id, card.Notes);
            manifest.Tasks.Add(new PackagedTask
            {
                ShareId = shareId,
                Color = card.Color,
                RichNotes = rich,
                RichNotesPlain = rich is null ? null : card.Notes
            });
            attachments[shareId] = card.Attachments.Select(a => (a.FilePath, a.DisplayName)).ToList();
        }

        // Only links with both ends in the export: a link to a task left behind has nothing to point at.
        foreach (var link in _links)
        {
            if (shareIds.TryGetValue(link.FromId, out var from) && shareIds.TryGetValue(link.ToId, out var to))
            {
                manifest.Links.Add(new PackagedLink { From = from, To = to, Kind = link.Kind });
            }
        }

        TaskPackage.Write(path, rows, ActiveCustomFields, manifest, attachments);
    }

    // Applies a package's extras to the tasks an import added or updated (ImportCards' afterImport, so inside its
    // Undo step). An updated task keeps the attachments it has and gains any it does not have by name.
    internal void ApplyPackage(OpenedPackage package, List<(ImportedTaskRow Row, CardViewModel Card)> imported)
    {
        var extras = package.Manifest.Tasks
            .Where(t => !string.IsNullOrWhiteSpace(t.ShareId))
            .GroupBy(t => t.ShareId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var byShareId = new Dictionary<string, CardViewModel>(StringComparer.OrdinalIgnoreCase);
        foreach (var (row, card) in imported)
        {
            if (row.ShareId is not { } shareId) continue;
            byShareId.TryAdd(shareId, card);
            if (!extras.TryGetValue(shareId, out var extra)) continue;

            if (CardColors.Get(extra.Color)?.Key is { } color && card.Color != color)
            {
                card.Color = color;
                _db.SetCardColor(card.Id, color);
            }

            // Formatting is kept only for the very Notes it was made from, and only when it reads as formatting.
            if (extra.RichNotes is { } rich && RichNotes.Deserialize(rich) is not null
                && string.Equals(extra.RichNotesPlain?.Trim(), card.Notes, StringComparison.Ordinal) && card.Notes is not null)
            {
                _db.SetRichNotes(card.Id, card.Notes, rich);
            }

            AddPackagedAttachments(package, card, extra.Attachments);
        }

        foreach (var link in package.Manifest.Links)
        {
            var from = byShareId.GetValueOrDefault(link.From) ?? FindSharedCard(link.From);
            var to = byShareId.GetValueOrDefault(link.To) ?? FindSharedCard(link.To);
            if (from is null || to is null || from == to || !Enum.IsDefined(link.Kind)) continue;

            var wanted = link.Kind == LinkKind.Related
                ? new CardLink(Math.Min(from.Id, to.Id), Math.Max(from.Id, to.Id), LinkKind.Related)
                : new CardLink(from.Id, to.Id, link.Kind);
            var current = _links.Where(l => CardLinkRules.Involves(l, from.Id)).ToList();
            if (current.Contains(wanted)) continue;
            SetCardLinks(from, [.. current, wanted]); // the rules still refuse a circle or a second parent
        }
    }

    private void AddPackagedAttachments(OpenedPackage package, CardViewModel card, IReadOnlyList<PackagedAttachment> attachments)
    {
        var list = card.Attachments.Select(a => (a.FilePath, a.DisplayName, a.AddedDate)).ToList();
        var added = false;
        foreach (var attachment in attachments)
        {
            var name = string.IsNullOrWhiteSpace(attachment.DisplayName) ? Path.GetFileName(attachment.Path.TrimEnd('/')) : attachment.DisplayName;
            if (list.Any(a => string.Equals(a.DisplayName, name, StringComparison.OrdinalIgnoreCase))) continue;
            if (TaskPackage.LocalPath(package, attachment) is not { } local) continue;

            try
            {
                var stored = OutlookDragDropHelper.CopyFileIntoAttachmentsDir(local, AttachmentsDir);
                list.Add((stored, name, DateTime.Now));
                added = true;
            }
            catch (IOException) { /* one file that will not copy does not stop the rest */ }
            catch (UnauthorizedAccessException) { }
        }
        if (!added) return;

        var items = _db.SetCardAttachments(card.Id, list);
        card.Attachments = items.Select(a => new AttachmentViewModel(a)).ToList();
        var column = ColumnOf(card);
        ReconcileAttachmentLocations(card, column?.Name == "Done" ? "Done" : null);
    }
}
