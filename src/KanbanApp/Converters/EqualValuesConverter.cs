using System.Globalization;
using System.Windows.Data;

namespace KanbanApp.Converters;

// True when the values are the same text: an added column's move button compares the card's column with its own.
public sealed class EqualValuesConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
        values.Length >= 2 && values[0] is string first && values.Skip(1).All(value => value is string text && text == first);

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
