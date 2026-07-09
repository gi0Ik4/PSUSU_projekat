using System;
using System.ComponentModel;
using ScadaGUI.Settings;

namespace ScadaGUI.ViewModels
{
    public class EventLogEntry : INotifyPropertyChanged
    {
        public DateTime Timestamp { get; }
        public string Message { get; }

        public EventLogEntry(DateTime timestamp, string message)
        {
            Timestamp = timestamp;
            Message = message;
        }

        public string DisplayText
        {
            get { return AppSettings.Instance.FormatLocal(Timestamp) + "  —  " + Message; }
        }

        public void RefreshDisplay()
        {
            OnPropertyChanged("DisplayText");
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
