using System.Globalization;
using System.Windows;
using DataConcentrator;
using ScadaGUI.Localization;
using ScadaGUI.Sound;

namespace ScadaGUI
{
    public partial class ValueEntryWindow : Window
    {
        private readonly AnalogOutput _analogOutput;
        private readonly DigitalOutput _digitalOutput;

        public ValueEntryWindow(Tag tag)
        {
            InitializeComponent();

            _analogOutput = tag as AnalogOutput;
            _digitalOutput = tag as DigitalOutput;

            Title = LocalizationManager.Instance.Translate("Write") + " — " + tag.Name;
            TagLabel.Text = tag.Name + " (" + tag.Description + ")";

            if (_digitalOutput != null)
            {
                AnalogPanel.Visibility = Visibility.Collapsed;
                DigitalPanel.Visibility = Visibility.Visible;

                DigitalCombo.Items.Add(LocalizationManager.Instance.Translate("Off"));
                DigitalCombo.Items.Add(LocalizationManager.Instance.Translate("On"));
                DigitalCombo.SelectedIndex = _digitalOutput.Value ? 1 : 0;
            }
            else if (_analogOutput != null)
            {
                AnalogPanel.Visibility = Visibility.Visible;
                DigitalPanel.Visibility = Visibility.Collapsed;

                ValueTextBox.Text = _analogOutput.Value.ToString(CultureInfo.InvariantCulture);
                UnitsLabel.Text = _analogOutput.Units;
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (_digitalOutput != null)
            {
                _digitalOutput.WriteValue(DigitalCombo.SelectedIndex == 1);
                DialogResult = true;
                Close();
                return;
            }

            double value;
            if (!double.TryParse(ValueTextBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out value))
            {
                SoundManager.Instance.Play(SoundType.Error);
                ErrorText.Text = LocalizationManager.Instance.Translate("ErrorInvalidNumber");
                return;
            }

            if (value < _analogOutput.LowLimit || value > _analogOutput.HighLimit)
            {
                SoundManager.Instance.Play(SoundType.Error);
                ErrorText.Text = LocalizationManager.Instance.Translate("ErrorOutOfRange");
                return;
            }

            _analogOutput.WriteValue(value);
            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
