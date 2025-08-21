using System;
using System.Globalization;
using System.Windows.Data;
using MahjongRecorder.Models;

namespace MahjongRecorder.Converters
{
    public class AverageScoreConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int totalScore && parameter is Player player)
            {
                if (player.TotalWins > 0)
                {
                    double average = (double)totalScore / player.TotalWins;
                    return average.ToString("F2");
                }
            }
            return "0.00";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
