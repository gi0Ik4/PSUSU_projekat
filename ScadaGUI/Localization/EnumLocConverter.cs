using System;
using System.Globalization;
using System.Windows.Data;
using DataConcentrator;

namespace ScadaGUI.Localization
{
    public class EnumLocConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is AlarmDirection)
            {
                return ((AlarmDirection)value) == AlarmDirection.Above
                    ? LocalizationManager.Instance.Translate("Above")
                    : LocalizationManager.Instance.Translate("Below");
            }

            if (value is AlarmState)
            {
                switch ((AlarmState)value)
                {
                    case AlarmState.Active: return LocalizationManager.Instance.Translate("Active");
                    case AlarmState.Acknowledged: return LocalizationManager.Instance.Translate("Acknowledged");
                    default: return LocalizationManager.Instance.Translate("Inactive");
                }
            }

            return value?.ToString();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
