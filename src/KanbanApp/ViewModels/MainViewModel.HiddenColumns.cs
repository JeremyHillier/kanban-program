using System.Globalization;
using System.Windows.Data;

namespace KanbanApp.ViewModels;

// Hiding a column (right-click its name on the board): it leaves the plain board, the blocks and every swimlane, and the
// columns left share its room. It is still a column: its tasks are kept, counted and reported, and can still be moved to
// it from a card's buttons, Move To or the task window. The last column showing can't be hidden. Which are hidden is kept
// in the task file (by column id), like where the blocks' crosses were left: a way of looking at the board, so not part
// of Settings or its Cancel.
public partial class MainViewModel
{
    private const string HiddenColumnsKey = "HiddenColumns";

    // The columns the plain board lists: every one not hidden, in board order.
    private ListCollectionView? _shownColumns;
    public ListCollectionView ShownColumns => _shownColumns ??= new ListCollectionView(Columns) { Filter = c => c is ColumnViewModel { IsHidden: false } };

    public int ShownColumnCount => Columns.Count(c => !c.IsHidden);

    public IReadOnlyList<ColumnViewModel> HiddenColumns => [.. Columns.Where(c => c.IsHidden)];

    public bool CanHideColumn(ColumnViewModel column) => Columns.Contains(column) && !column.IsHidden && ShownColumnCount > 1;

    public void HideColumn(ColumnViewModel column)
    {
        if (!CanHideColumn(column)) return;
        // Nothing out of sight stays picked, so a change to the picked tasks never reaches one the user can't see.
        foreach (var card in column.Cards.Where(c => c.IsSelected)) card.IsSelected = false;
        column.IsHidden = true;
        HiddenColumnsChanged();
    }

    public void ShowColumn(ColumnViewModel column)
    {
        if (!column.IsHidden) return;
        column.IsHidden = false;
        HiddenColumnsChanged();
    }

    public void ShowAllColumns()
    {
        if (ShownColumnCount == Columns.Count) return;
        foreach (var column in Columns) column.IsHidden = false;
        HiddenColumnsChanged();
    }

    private void HiddenColumnsChanged()
    {
        SaveHiddenColumns();
        RefreshShownColumns();
        NotifySelectionChanged();
        if (IsSwimlanesOn) RebuildLanes(); // each lane has every column that shows across it
    }

    private void SaveHiddenColumns() =>
        _db.SetSetting(HiddenColumnsKey, string.Join(",", Columns.Where(c => c.IsHidden).Select(c => c.Id.ToString(CultureInfo.InvariantCulture))));

    // Read as Load builds the columns. An id no longer on the board is ignored; if none would show (the setting changed
    // elsewhere), they all do.
    private void LoadHiddenColumns()
    {
        var ids = ParseColumnIds(_db.GetSetting(HiddenColumnsKey));
        foreach (var column in Columns) column.IsHidden = ids.Contains(column.Id);
        if (Columns.All(c => c.IsHidden))
        {
            foreach (var column in Columns) column.IsHidden = false;
        }
        RefreshShownColumns();
    }

    internal static HashSet<int> ParseColumnIds(string? text) =>
        [.. (text ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part => int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) ? id : (int?)null)
            .OfType<int>()];

    // A removed column leaves the list too: a column added later could be given the same id and must not start hidden.
    // And if it was the last one showing, the rest show again.
    private void ForgetRemovedColumn(ColumnViewModel removed)
    {
        var wasHidden = removed.IsHidden;
        removed.IsHidden = false;
        var noneShowing = Columns.Count > 0 && Columns.All(c => c.IsHidden);
        if (noneShowing)
        {
            foreach (var column in Columns) column.IsHidden = false;
        }
        if (!wasHidden && !noneShowing) return;
        SaveHiddenColumns();
        RefreshShownColumns();
    }

    // The board's lists of columns follow, and everything sized by how many show.
    private void RefreshShownColumns()
    {
        _shownColumns?.Refresh();
        _blockColumns?.Refresh();
        OnPropertyChanged(nameof(ShownColumnCount));
        OnPropertyChanged(nameof(IsDoneShownInBlocks));
        NotifyBlockCountChanged();
        NotifyColumnWidthChanged(); // the columns showing share the board's width
    }
}
