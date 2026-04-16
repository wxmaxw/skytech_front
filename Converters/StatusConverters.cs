using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace skytech_front.Converters
{
    public class AlarmStateColorConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is int state)
            {
                return state switch
                {
                    0 => Brushes.Teal, // SAFE
                    1 => Brushes.Red,  // RISKY
                    _ => Brushes.SlateGray
                };
            }
            return Brushes.Transparent;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotImplementedException();
    }

    public class AlarmStateTextConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is int state)
            {
                return state switch
                {
                    0 => "GÜVENLİ",
                    1 => "KRİTİK",
                    _ => "BİLİNMİYOR"
                };
            }
            return "N/A";
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotImplementedException();
    }
}
