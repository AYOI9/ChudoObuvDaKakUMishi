using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace ChudoObuvStore.ValueConverters
{
    public class StockToBrushConverter : IValueConverter
    {
        private static readonly SolidColorBrush LowStockBrush = new SolidColorBrush(Color.FromRgb(255, 128, 128));
        private static readonly SolidColorBrush NormalCardBrush = new SolidColorBrush(Color.FromRgb(255, 255, 255));

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isLowStock && isLowStock)
            {
                return LowStockBrush;
            }

            return NormalCardBrush;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
