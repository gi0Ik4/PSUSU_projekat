using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace ScadaGUI.Settings
{
    public class AppSettings : INotifyPropertyChanged
    {
        public static readonly string[] AvailableDateFormats =
        {
            "dd.MM.yyyy HH:mm:ss",
            "MM/dd/yyyy HH:mm:ss",
            "yyyy-MM-dd HH:mm:ss"
        };

        public static AppSettings Instance { get; } = new AppSettings();

        public event PropertyChangedEventHandler PropertyChanged;

        private TimeZoneInfo _selectedTimeZone = TimeZoneInfo.Local;
        public TimeZoneInfo SelectedTimeZone
        {
            get { return _selectedTimeZone; }
            set
            {
                if (Equals(_selectedTimeZone, value)) return;
                _selectedTimeZone = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("SelectedTimeZone"));
                SettingsChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private string _selectedDateFormat = AvailableDateFormats[0];
        public string SelectedDateFormat
        {
            get { return _selectedDateFormat; }
            set
            {
                if (_selectedDateFormat == value) return;
                _selectedDateFormat = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("SelectedDateFormat"));
                SettingsChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public event EventHandler SettingsChanged;

        public static List<TimeZoneInfo> GetAvailableTimeZones()
        {
            return TimeZoneInfo.GetSystemTimeZones().OrderBy(tz => tz.BaseUtcOffset).ToList();
        }

        public string FormatLocal(DateTime localDateTime)
        {
            var utc = TimeZoneInfo.ConvertTimeToUtc(localDateTime, TimeZoneInfo.Local);
            var converted = TimeZoneInfo.ConvertTimeFromUtc(utc, SelectedTimeZone);
            return converted.ToString(SelectedDateFormat);
        }
    }
}
