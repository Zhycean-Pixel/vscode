using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace WpfApp6.Helpers
{
    /// <summary>
    /// Bool → Color 转换器（用于LED状态颜色）
    /// </summary>
    public class BoolToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string colorName)
            {
                return colorName switch
                {
                    "Green" => new SolidColorBrush(Colors.Green),
                    "LimeGreen" => new SolidColorBrush(Colors.LimeGreen),
                    "Red" => new SolidColorBrush(Colors.Red),
                    "Gray" => new SolidColorBrush(Colors.Gray),
                    _ => new SolidColorBrush(Colors.Gray)
                };
            }
            return new SolidColorBrush(Colors.Gray);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
