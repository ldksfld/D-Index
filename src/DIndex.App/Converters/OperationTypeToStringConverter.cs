using System.Globalization;
using System.Windows.Data;
using DIndex.Core.Indexing.LinkedList;

namespace DIndex.App.Converters;

public sealed class OperationTypeToStringConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c)
    {
        return v switch
        {
            OperationType.Insert => "Вставка",
            OperationType.Delete => "Видалення",
            OperationType.Update => "Оновлення",
            OperationType.Search => "Пошук",
            _ => v?.ToString() ?? ""
        };
    }

    public object ConvertBack(object v, Type t, object p, CultureInfo c)
    {
        throw new NotImplementedException();
    }
}
