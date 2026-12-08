using System.Windows;

namespace KanbanApp.Views;

// The board as blocks (Settings, Board tab): how many cards a block shows side by side, how wide each one is, and
// where a dropped card lands among them. Pure, so the rules are tested without a window.
public static class BoardBlocks
{
    // The space between cards side by side.
    public const double CardGap = 6;

    // A column's padding (10 a side) and border (1 a side): a card is this much narrower than its column, before
    // the list's scroll bar.
    public const double ColumnChrome = 22;

    // How many cards go side by side in a list this wide: as many as fit at the width a card has in the narrowest
    // fitted column (Settings), so cards in a block are never narrower than they can be on the plain board.
    // One when the board is not in blocks.
    public static int CardColumns(double listWidth, bool isBlocks, int minColumnWidth, double scrollBarWidth = 17)
    {
        if (!isBlocks || listWidth <= 0) return 1;
        var area = listWidth - scrollBarWidth;
        var cardWidth = Math.Max(120, minColumnWidth - ColumnChrome - scrollBarWidth);
        return Math.Max(1, (int)((area + CardGap) / (cardWidth + CardGap)));
    }

    // A card's width in a list showing this many side by side: the whole width for one (as before), otherwise an
    // equal share less the gap. Before the list has a size (0), the card is left to size itself.
    public static double CardWidth(double viewportWidth, int columns) =>
        viewportWidth <= 0 ? double.NaN : columns <= 1 ? viewportWidth : Math.Floor(viewportWidth / columns) - CardGap;

    // Where a dragged card goes among the others. In one column of cards it goes before the first card whose middle
    // is below the pointer; with cards side by side it is reading order: before a card in a later row, or before
    // one in the pointer's row whose middle is to its right.
    public static bool DropsBefore(Point pointer, Rect card, bool sideBySide) => sideBySide
        ? pointer.Y < card.Top || (pointer.Y < card.Bottom && pointer.X < card.Left + card.Width / 2)
        : pointer.Y < card.Top + card.Height / 2;

    // The smallest a block can be made: its narrowest column and the gap beside it, and a few cards' height.
    public const double MinBlockWidth = 172;
    public const double MinBlockHeight = 120;

    // A split (the share of the total the first part has) kept so the first part is at least minFirst and the rest at
    // least minRest. Too little room for both: shared evenly.
    public static double ClampSplit(double split, double total, double minFirst, double minRest)
    {
        if (total <= 0) return 0.5;
        var low = minFirst / total;
        var high = 1 - minRest / total;
        return low >= high ? 0.5 : Math.Clamp(split, low, high);
    }

    // A split moved by delta pixels of the total, kept within the limits.
    public static double MoveSplit(double split, double delta, double total, double minFirst, double minRest) =>
        total <= 0 ? split : ClampSplit(ClampSplit(split, total, minFirst, minRest) + delta / total, total, minFirst, minRest);

    // How many rows count blocks make, two to a row.
    public static int Rows(int count) => Math.Max(1, (count + 1) / 2);

    // The cells of count blocks laid out two to a row in width x height: the two columns' widths and each row's height.
    // splitX is the left column's share of the width; rowSplits says where each line between rows is (Boundaries), and
    // splitY alone places the first, the rows below sharing the rest. Whole pixels, so the edges stay sharp.
    public static (double[] Columns, double[] Rows) Cells(int count, double width, double height, double splitX, double splitY) =>
        Cells(count, width, height, splitX, new[] { splitY });

    public static (double[] Columns, double[] Rows) Cells(int count, double width, double height, double splitX, IReadOnlyList<double> rowSplits)
    {
        double[] columns = [width];
        if (count > 1)
        {
            var left = Math.Round(width * ClampSplit(splitX, width, MinBlockWidth, MinBlockWidth));
            columns = [left, width - left];
        }
        return (columns, RowHeights(Rows(count), height, rowSplits));
    }

    // The lines between rows, in pixels from the top (one fewer than the rows). Each is where its share of the height puts
    // it; a line with no share shares out the room below the line above evenly among the rows left, so with only the first
    // share the rows below it are even. Every row is kept at least MinBlockHeight; with too little room for that, the rows
    // are even.
    public static double[] Boundaries(int rows, double height, IReadOnlyList<double> rowSplits)
    {
        var lines = new double[Math.Max(0, rows - 1)];
        if (height < rows * MinBlockHeight)
        {
            for (var i = 0; i < lines.Length; i++) lines[i] = Math.Round(height * (i + 1) / rows);
            return lines;
        }

        var above = 0.0;
        for (var i = 0; i < lines.Length; i++)
        {
            var wanted = i < rowSplits.Count && double.IsFinite(rowSplits[i]) ? height * rowSplits[i] : above + (height - above) / (rows - i);
            var low = above + MinBlockHeight;
            var high = Math.Max(low, height - MinBlockHeight * (rows - 1 - i));
            above = lines[i] = Math.Clamp(Math.Round(wanted), low, high);
        }
        return lines;
    }

    // Each row's height, from the lines between them.
    public static double[] RowHeights(int rows, double height, IReadOnlyList<double> rowSplits)
    {
        var lines = Boundaries(rows, height, rowSplits);
        var heights = new double[rows];
        var above = 0.0;
        for (var r = 0; r < rows; r++)
        {
            var below = r < lines.Length ? lines[r] : height;
            heights[r] = below - above;
            above = below;
        }
        return heights;
    }

    // While Shift is held, a drag of the cross keeps to the direction it has moved furthest in: across, or up and down.
    public static Vector LockToAxis(Vector offset, bool shift) =>
        !shift ? offset : Math.Abs(offset.X) >= Math.Abs(offset.Y) ? new Vector(offset.X, 0) : new Vector(0, offset.Y);

    // How many crosses the blocks have: one on each line between rows, where the blocks meet. Two blocks side by side have
    // one under them, for the width alone; a single block has none.
    public static int CrossCount(int count) => count < 2 ? 0 : Math.Max(1, Rows(count) - 1);

    // The splits a drag of cross number index gives: from where they were when the drag began, moved by how far the pointer
    // has gone since (kept to one direction with Shift). Across moves where the blocks meet, in every row; up and down moves
    // that cross's own line, between the lines above and below it, so only the two rows beside it change. Every line on the
    // board is then kept as a share, so the others stay where they are drawn, and shares for rows not on the board just now
    // are kept. Worked out from the start each time, so pressing or letting go of Shift in the middle of a drag puts the
    // other direction straight back, or lets it go again.
    public static (double X, double[] RowSplits) DragCross(int index, (double X, IReadOnlyList<double> RowSplits) atStart, Vector offset, bool shift,
        double width, double height, int count)
    {
        var moved = LockToAxis(offset, shift);
        var x = MoveSplit(atStart.X, moved.X, width, MinBlockWidth, MinBlockWidth);
        var rows = Rows(count);
        if (rows < 2 || height < rows * MinBlockHeight || index < 0 || index > rows - 2) return (x, [.. atStart.RowSplits]);

        var lines = Boundaries(rows, height, atStart.RowSplits);
        var low = (index == 0 ? 0 : lines[index - 1]) + MinBlockHeight;
        var high = (index == rows - 2 ? height : lines[index + 1]) - MinBlockHeight;
        lines[index] = Math.Clamp(lines[index] + moved.Y, low, Math.Max(low, high));
        return (x, [.. lines.Select(line => line / height), .. atStart.RowSplits.Skip(lines.Length)]);
    }

    // The same for the cross under the top row, as the pair of shares for the width and the first line.
    public static (double X, double Y) DragSplits((double X, double Y) atStart, Vector offset, bool shift, double width, double height, int count)
    {
        var (x, rowSplits) = DragCross(0, (atStart.X, new[] { atStart.Y }), offset, shift, width, height, count);
        return (x, rowSplits[0]);
    }

    // The cross's size, and the gap each block keeps to its right and below it (the column's own margin and the cell's bottom
    // margin): a cross sits in the middle of the gap where the blocks meet, on its line between rows (two blocks side by
    // side: under them).
    public const double CrossSize = 28;
    public const double Gap = 12;

    public static Point CrossLocation(int count, double width, double height, double splitX, double splitY) =>
        CrossLocation(0, count, width, height, splitX, new[] { splitY });

    public static Point CrossLocation(int index, int count, double width, double height, double splitX, IReadOnlyList<double> rowSplits)
    {
        var (columns, rows) = Cells(count, width, height, splitX, rowSplits);
        var line = rows.Take(Math.Clamp(index + 1, 1, rows.Length)).Sum();
        return new Point(columns[0] - Gap / 2 - CrossSize / 2, line - Gap / 2 - CrossSize / 2);
    }
}
