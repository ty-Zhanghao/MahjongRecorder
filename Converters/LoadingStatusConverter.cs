using System;
using System.Globalization;
using System.Windows.Data;

namespace MahjongRecorder.Converters
{
    public class LoadingStatusConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isLoading)
            {
                return isLoading ? "正在处理..." : "就绪";
            }
            return "就绪";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
