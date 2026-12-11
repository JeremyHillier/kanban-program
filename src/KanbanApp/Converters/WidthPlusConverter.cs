using System.Globalization;
using System.Windows.Data;

namespace KanbanApp.Converters;

// The sum of the values, plus the parameter, never below 0. The button column's lower part is as wide as its top row
// of buttons (less the last button's 4px margin) plus however much wider the user has made the column.
public sealed class WidthPlusConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        var sum = values.OfType<double>().Where(v => !double.IsNaN(v)).Sum();
        if (parameter is string text && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var add)) sum += add;
        return Math.Max(0, sum);
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
