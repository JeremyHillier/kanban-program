using System.Globalization;
using System.Windows;
using System.Windows.Data;
using KanbanApp.Views;

namespace KanbanApp.Converters;

// Where a cross sits over the blocks: its Margin, so it is in the middle of the gap where the blocks meet on its line
// between rows (BoardBlocks.CrossLocation). The values, in order: the blocks area's width and height, the split across,
// where the lines between rows are (a list of shares, or one share for the first line), how many blocks there are, and
// the number of the cross's line from the top (0 when left out).
public sealed class BlockCrossPlacementConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 5 || values[0] is not double width || values[1] is not double height || values[2] is not double splitX
            || values[4] is not int count) return new Thickness(0);

        IReadOnlyList<double>? rowSplits = values[3] switch
        {
            IReadOnlyList<double> list => list,
            double splitY => new[] { splitY },
            _ => null
        };
        if (rowSplits is not { Count: > 0 }) return new Thickness(0);

        var index = values.Length > 5 && values[5] is int line ? line : 0;
        var at = BoardBlocks.CrossLocation(index, count, width, height, splitX, rowSplits);
        return new Thickness(at.X, at.Y, 0, 0);
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
