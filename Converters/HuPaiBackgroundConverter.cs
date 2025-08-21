using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace MahjongRecorder.Converters
{
    public class HuPaiBackgroundConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isHuPai)
            {
                // 如果是胡牌状态，显示为红色；否则显示为绿色
                return isHuPai ? new SolidColorBrush(Colors.Red) : new SolidColorBrush(Colors.Green);
            }
            
            return new SolidColorBrush(Colors.Green);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
