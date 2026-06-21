using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using DIndex.Core.Indexing.LinkedList;

namespace DIndex.App.Converters;

public sealed class OperationTypeToColorConverter : IValueConverter
{
    private static readonly SolidColorBrush InsertBrush = new(Color.FromRgb(0x10, 0xB9, 0x81));
    private static readonly SolidColorBrush DeleteBrush = new(Color.FromRgb(0xEF, 0x44, 0x44));
    private static readonly SolidColorBrush UpdateBrush = new(Color.FromRgb(0x3B, 0x82, 0xF6));
    private static readonly SolidColorBrush SearchBrush = new(Color.FromRgb(0x64, 0x74, 0x8B));

    public object Convert(object v, Type t, object p, CultureInfo c)
    {
        return v switch
        {
            OperationType.Insert => InsertBrush,
            OperationType.Delete => DeleteBrush,
            OperationType.Update => UpdateBrush,
            _ => SearchBrush,
        };
    }

    public object ConvertBack(object v, Type t, object p, CultureInfo c)
    {
        throw new NotImplementedException();
    }
}
