using System.ComponentModel;
using System.Windows.Media;
using DataConcentrator;
using ScadaGUI.Localization;

namespace ScadaGUI.ViewModels
{
    public class TagRowViewModel : INotifyPropertyChanged
    {
        public Tag Model { get; }

        public TagRowViewModel(Tag model)
        {
            Model = model;

            var ai = model as AnalogInput;
            if (ai != null) ai.PropertyChanged += Model_PropertyChanged;

            var di = model as DigitalInput;
            if (di != null) di.PropertyChanged += Model_PropertyChanged;
        }

        private void Model_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "Value")
                OnPropertyChanged("CurrentValueDisplay");
        }

        public string Name { get { return Model.Name; } }
        public string Description { get { return Model.Description; } }
        public string IOAddress { get { return Model.IOAddress; } }

        public string TypeDisplay
        {
            get
            {
                if (Model is AnalogInput) return "AI";
                if (Model is AnalogOutput) return "AO";
                if (Model is DigitalInput) return "DI";
                if (Model is DigitalOutput) return "DO";
                return "?";
            }
        }

        public bool IsAI { get { return Model is AnalogInput; } }
        public bool IsOutputTag { get { return Model is AnalogOutput || Model is DigitalOutput; } }
        public bool IsInputTag { get { return Model is AnalogInput || Model is DigitalInput; } }

        public string CurrentValueDisplay
        {
            get
            {
                var ai = Model as AnalogInput;
                if (ai != null)
                    return string.IsNullOrEmpty(ai.Units) ? ai.Value.ToString("0.##") : ai.Value.ToString("0.##") + " " + ai.Units;

                var ao = Model as AnalogOutput;
                if (ao != null)
                    return string.IsNullOrEmpty(ao.Units) ? ao.Value.ToString("0.##") : ao.Value.ToString("0.##") + " " + ao.Units;

                var di = Model as DigitalInput;
                if (di != null)
                    return di.Value ? LocalizationManager.Instance.Translate("On") : LocalizationManager.Instance.Translate("Off");

                var doo = Model as DigitalOutput;
                if (doo != null)
                    return doo.Value ? LocalizationManager.Instance.Translate("On") : LocalizationManager.Instance.Translate("Off");

                return string.Empty;
            }
        }

        public bool ScanEnabled
        {
            get
            {
                var ai = Model as AnalogInput;
                if (ai != null) return ai.ScanEnabled;

                var di = Model as DigitalInput;
                if (di != null) return di.ScanEnabled;

                return false;
            }
            set
            {
                var ai = Model as AnalogInput;
                if (ai != null) ai.ScanEnabled = value;

                var di = Model as DigitalInput;
                if (di != null) di.ScanEnabled = value;

                OnPropertyChanged("ScanEnabled");
            }
        }

        private Brush _rowBackground = Brushes.Transparent;
        public Brush RowBackground
        {
            get { return _rowBackground; }
            set { _rowBackground = value; OnPropertyChanged("RowBackground"); }
        }

        public void RefreshLocalizedDisplay()
        {
            OnPropertyChanged("CurrentValueDisplay");
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
