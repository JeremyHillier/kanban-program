using System.Globalization;
using System.Windows.Data;
using KanbanApp.Models;
using KanbanApp.Views;

namespace KanbanApp.ViewModels;

// Blocks (Settings, Board tab, off at first): instead of one row of columns, the columns before Done are laid out two
// to a row - To Do and In Progress across the top, On Hold and Waiting below, then any the user added - with Done down
// the right at an ordinary column's width. Each block shows its cards in as many columns as fit (Views/BoardBlocks).
// Swimlanes keep their own layout. A preference, so it is in the Settings snapshot. The crosses where the blocks meet
// are dragged to resize them, and where they were left is kept in the file. A hidden column has no block.
public partial class MainViewModel
{
    private bool _showColumnsAsBlocks;
    public bool ShowColumnsAsBlocks
    {
        get => _showColumnsAsBlocks;
        private set
        {
            if (SetField(ref _showColumnsAsBlocks, value)) NotifyBoardLayoutChanged();
        }
    }

    public void SetShowColumnsAsBlocks(bool value)
    {
        if (value && _blocksSetAside)
        {
            _blocksSetAside = false; // switched on again in Settings: try the blocks once more
            NotifyBoardLayoutChanged();
        }
        ShowColumnsAsBlocks = value;
        _db.SetFlag("ShowColumnsAsBlocks", value);
    }

    // Where the blocks meet, dragged with the crosses: the left blocks' share of the width, and where each line between
    // rows is, as a share of the height from the top - the first between the top two rows, then one more for each row the
    // added columns make. A line with no share yet shares out the room below the one above (BoardBlocks.Boundaries).
    // Shares are kept for rows not on the board just now, so hiding a column and showing it again puts its row back.
    // Kept in the task file when a drag ends (SaveBlocksSplit); the panel keeps every block big enough.
    private double _blocksSplitX = 0.5;
    private double[] _blocksRowSplits = [0.5];

    public double BlocksSplitX
    {
        get => _blocksSplitX;
        set => SetField(ref _blocksSplitX, Math.Clamp(value, 0.05, 0.95));
    }

    public IReadOnlyList<double> BlocksRowSplits
    {
        get => _blocksRowSplits;
        set
        {
            double[] splits = [.. value.Select((split, i) => i == 0 ? Math.Clamp(split, 0.05, 0.95) : Math.Clamp(split, 0.02, 0.98))];
            if (splits.Length == 0) splits = [0.5];
            if (splits.SequenceEqual(_blocksRowSplits)) return;
            _blocksRowSplits = splits;
            OnPropertyChanged();
            OnPropertyChanged(nameof(BlocksSplitY));
        }
    }

    // The line between the top two rows: the one an older copy of the program reads and saves.
    public double BlocksSplitY
    {
        get => _blocksRowSplits[0];
        set => BlocksRowSplits = [value, .. _blocksRowSplits.Skip(1)];
    }

    private const string LowerRowSplitsKey = "BlocksLowerRowSplits";

    private void LoadBlocksSplit()
    {
        _blocksSplitX = ParseSplit(_db.GetSetting("BlocksSplitX"));
        _blocksRowSplits = [ParseSplit(_db.GetSetting("BlocksSplitY")), .. ParseLowerSplits(_db.GetSetting(LowerRowSplitsKey))];
    }

    public void SaveBlocksSplit()
    {
        _db.SetSetting("BlocksSplitX", FormatSplit(BlocksSplitX));
        _db.SetSetting("BlocksSplitY", FormatSplit(BlocksSplitY));
        _db.SetSetting(LowerRowSplitsKey, string.Join(";", _blocksRowSplits.Skip(1).Select(FormatSplit)));
    }

    // Double-clicking a cross: the blocks as they start - the line between the top rows half way down, the rows below
    // sharing the rest evenly.
    public void ResetBlocksSplit()
    {
        BlocksSplitX = 0.5;
        BlocksRowSplits = [0.5];
        SaveBlocksSplit();
    }

    // The lines below the first, in order; reading stops at the first that is not a share between 2% and 98%.
    internal static double[] ParseLowerSplits(string? text) =>
        [.. (text ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part => double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out var split) && split is >= 0.02 and <= 0.98 ? split : double.NaN)
            .TakeWhile(double.IsFinite)];

    // Anything that is not a share between 5% and 95% is the even split.
    internal static double ParseSplit(string? text) =>
        double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var value) && value is >= 0.05 and <= 0.95 ? value : 0.5;

    internal static string FormatSplit(double split) => split.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);

    public bool IsBlocksOn => ShowColumnsAsBlocks && !_blocksSetAside && IsSwimlanesOff;
    public bool IsPlainBoardOn => (!ShowColumnsAsBlocks || _blocksSetAside) && IsSwimlanesOff;

    // After the blocks failed to lay out (App's error handler sees the same layout error again and again, which froze
    // the board), the board is drawn as ordinary columns until the app is next started. The setting itself is kept.
    private bool _blocksSetAside;

    public void SetAsideBlocksForThisSession()
    {
        if (_blocksSetAside) return;
        _blocksSetAside = true;
        NotifyBoardLayoutChanged();
    }

    // Every column showing but Done, in board order, following columns added, moved, removed, hidden or shown.
    private ListCollectionView? _blockColumns;
    public ListCollectionView BlockColumns => _blockColumns ??= new ListCollectionView(Columns) { Filter = c => c is ColumnViewModel { IsHidden: false, Name: not "Done" } };

    // How many blocks there are, and the crosses that go with them (BoardBlocks.CrossCount): each item is the number of
    // the line it sits on, from the top.
    public int BlockCount => BlockColumns.Count;
    public IReadOnlyList<int> BlockCrossRows => [.. Enumerable.Range(0, BoardBlocks.CrossCount(BlockCount))];

    private void NotifyBlockCountChanged()
    {
        OnPropertyChanged(nameof(BlockCount));
        OnPropertyChanged(nameof(BlockCrossRows));
    }

    // Done hidden: no strip down the right, and the blocks take its room.
    public bool IsDoneShownInBlocks => DoneColumn is { IsHidden: false };

    // The width the column template draws a column at: an ordinary column's on the plain board and in swimlanes; in
    // blocks the column fills the block (or, for Done, the strip down the right).
    public double ColumnTemplateWidth => IsBlocksOn ? double.NaN : EffectiveColumnWidth;

    // Done, down the right: as wide as a column on a board of the five standard columns.
    public double BlocksDoneWidth => FittedColumnWidth(IsFitColumnsToWindow, _boardWidth, KanbanColumn.RoleNames.Length, ColumnWidth, MinFittedColumnWidth);
    public double BlocksDoneSlotWidth => IsDoneShownInBlocks ? BlocksDoneWidth + ColumnGap : 0;

    // The blocks share what is left, two to a row, but never come out narrower than one narrowest column each
    // (the board scrolls sideways instead). Not fitted to the window, each block is two fixed-width columns wide.
    public double BlocksWidth => IsFitColumnsToWindow
        ? Math.Max(2 * (MinFittedColumnWidth + ColumnGap), Math.Floor(_boardWidth - 1 - BlocksDoneSlotWidth))
        : 4 * (ColumnWidth + ColumnGap);

    private void NotifyBoardLayoutChanged()
    {
        OnPropertyChanged(nameof(IsBlocksOn));
        OnPropertyChanged(nameof(IsPlainBoardOn));
        NotifyColumnWidthChanged();
    }
}
