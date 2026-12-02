using FolderCompass.Models;
using FolderCompass.Services;
using System.Globalization;
using System.Windows.Data;

namespace FolderCompass.Converters;

public class FileIconConverter : IValueConverter
{
    private static readonly FileIconService Svc = new();

    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is FileSystemItem item)
            return Svc.GetIcon(item.FullPath, item.IsDirectory);
        return null;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}