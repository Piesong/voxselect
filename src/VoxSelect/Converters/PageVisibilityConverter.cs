using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using VoxSelect.ViewModels;

namespace VoxSelect.Converters;

public sealed class PageVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is SettingsPage current && parameter is string expected &&
            Enum.TryParse<SettingsPage>(expected, true, out var page) && current == page)
        {
            return Visibility.Visible;
        }

        return Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
