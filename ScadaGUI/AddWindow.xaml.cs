using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using DataConcentrator;
using DataConcentrator.Validation;
using ScadaGUI.Localization;
using ScadaGUI.Sound;

namespace ScadaGUI
{
    public partial class AddWindow : Window
    {
        private readonly string _presetAlarmTagName;

        public AddWindow()
        {
            InitializeComponent();
            TypeCombo.SelectedIndex = 0;
        }

        public AddWindow(string presetTagName)
        {
            InitializeComponent();
            _presetAlarmTagName = presetTagName;
            TypeCombo.SelectedIndex = 4; // Alarm
            TypeCombo.IsEnabled = false;
        }

        private void TypeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var item = TypeCombo.SelectedItem as ComboBoxItem;
            if (item == null) return;
            string type = item.Content.ToString();

            bool isAlarm = type == "Alarm";
            bool isAI = type == "AI";
            bool isAO = type == "AO";
            bool isDI = type == "DI";
            bool isDO = type == "DO";

            CommonPanel.Visibility = isAlarm ? Visibility.Collapsed : Visibility.Visible;
            InputPanel.Visibility = (isAI || isDI) ? Visibility.Visible : Visibility.Collapsed;
            AnalogPanel.Visibility = (isAI || isAO) ? Visibility.Visible : Visibility.Collapsed;
            OutputPanel.Visibility = (isDO || isAO) ? Visibility.Visible : Visibility.Collapsed;
            AiOnlyPanel.Visibility = isAI ? Visibility.Visible : Visibility.Collapsed;
            AlarmPanel.Visibility = isAlarm ? Visibility.Visible : Visibility.Collapsed;

            if (isAlarm)
            {
                AlarmTagCombo.Items.Clear();

                lock (ContextClass.DbLock)
                {
                    foreach (AnalogInput ai in ContextClass.Instance.AnalogInputs)
                        AlarmTagCombo.Items.Add(ai.Name);
                }

                if (_presetAlarmTagName != null)
                {
                    AlarmTagCombo.SelectedItem = _presetAlarmTagName;
                    AlarmTagCombo.IsEnabled = false;
                }
                else if (AlarmTagCombo.Items.Count > 0)
                {
                    AlarmTagCombo.SelectedIndex = 0;
                }
            }

            ErrorText.Text = string.Empty;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            var item = (ComboBoxItem)TypeCombo.SelectedItem;
            string type = item.Content.ToString();

            if (type == "Alarm")
                SaveAlarm();
            else
                SaveTag(type);
        }

        private void SaveTag(string type)
        {
            string name = NameBox.Text.Trim();
            string description = DescriptionBox.Text.Trim();
            string ioAddress = IOAddressBox.Text.Trim();

            lock (ContextClass.DbLock)
            {
                var existingNames = ContextClass.Instance.Tags.Select(t => t.Name).ToList();
                var commonCheck = TagValidator.ValidateCommon(name, ioAddress, existingNames);
                if (!commonCheck.IsValid)
                {
                    ShowError(commonCheck.ErrorKeys);
                    return;
                }

                double scanTime, low, high, initial, deadband, hysteresis;

                switch (type)
                {
                    case "AI":
                        if (!TryParse(ScanTimeBox.Text, out scanTime) || !TryParse(LowLimitBox.Text, out low) ||
                            !TryParse(HighLimitBox.Text, out high) || !TryParse(DeadbandBox.Text, out deadband) ||
                            !TryParse(HysteresisBox.Text, out hysteresis))
                        {
                            ShowError("ErrorInvalidNumber");
                            return;
                        }

                        var limitsCheck = TagValidator.ValidateLimits(low, high);
                        if (!limitsCheck.IsValid) { ShowError(limitsCheck.ErrorKeys); return; }

                        var ai = new AnalogInput
                        {
                            Name = name,
                            Description = description,
                            IOAddress = ioAddress,
                            ScanTime = scanTime,
                            ScanEnabled = ScanEnabledBox.IsChecked == true,
                            LowLimit = low,
                            HighLimit = high,
                            Units = UnitsBox.Text.Trim(),
                            Deadband = deadband,
                            Hysteresis = hysteresis
                        };
                        ContextClass.Instance.Tags.Add(ai);
                        break;

                    case "AO":
                        if (!TryParse(LowLimitBox.Text, out low) || !TryParse(HighLimitBox.Text, out high) ||
                            !TryParse(InitialValueBox.Text, out initial))
                        {
                            ShowError("ErrorInvalidNumber");
                            return;
                        }

                        var limitsCheckAo = TagValidator.ValidateLimits(low, high);
                        if (!limitsCheckAo.IsValid) { ShowError(limitsCheckAo.ErrorKeys); return; }

                        var ao = new AnalogOutput
                        {
                            Name = name,
                            Description = description,
                            IOAddress = ioAddress,
                            LowLimit = low,
                            HighLimit = high,
                            Units = UnitsBox.Text.Trim(),
                            InitialValue = initial
                        };
                        ContextClass.Instance.Tags.Add(ao);
                        break;

                    case "DI":
                        if (!TryParse(ScanTimeBox.Text, out scanTime))
                        {
                            ShowError("ErrorInvalidNumber");
                            return;
                        }

                        var di = new DigitalInput
                        {
                            Name = name,
                            Description = description,
                            IOAddress = ioAddress,
                            ScanTime = scanTime,
                            ScanEnabled = ScanEnabledBox.IsChecked == true
                        };
                        ContextClass.Instance.Tags.Add(di);
                        break;

                    case "DO":
                        var doo = new DigitalOutput
                        {
                            Name = name,
                            Description = description,
                            IOAddress = ioAddress,
                            InitialValue = false
                        };
                        ContextClass.Instance.Tags.Add(doo);
                        break;
                }

                ContextClass.Instance.SaveChanges();
            }

            DataConcentrator.Logging.Logger.Log("AddTag", name + " (" + type + ")");

            SoundManager.Instance.Play(SoundType.Success);
            DialogResult = true;
            Close();
        }

        private void SaveAlarm()
        {
            string tagName = AlarmTagCombo.SelectedItem as string;
            string message = AlarmMessageBox.Text.Trim();

            double limit;
            if (!TryParse(AlarmLimitBox.Text, out limit))
            {
                ShowError("ErrorInvalidNumber");
                return;
            }

            lock (ContextClass.DbLock)
            {
                var existingAiNames = ContextClass.Instance.AnalogInputs.Select(a => a.Name).ToList();
                var check = TagValidator.ValidateAlarm(tagName, existingAiNames, message);
                if (!check.IsValid)
                {
                    ShowError(check.ErrorKeys);
                    return;
                }

                var alarm = new Alarm
                {
                    TagName = tagName,
                    LimitValue = limit,
                    Direction = AlarmDirectionCombo.SelectedIndex == 1 ? AlarmDirection.Below : AlarmDirection.Above,
                    Message = message,
                    State = AlarmState.Inactive
                };

                ContextClass.Instance.Alarms.Add(alarm);
                ContextClass.Instance.SaveChanges();
                DataConcentrator.Logging.Logger.Log("AddAlarm", tagName + ": " + alarm.Direction + " " + limit);
            }

            SoundManager.Instance.Play(SoundType.Success);
            DialogResult = true;
            Close();
        }

        private static bool TryParse(string text, out double value)
        {
            return double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
        }

        private void ShowError(string key)
        {
            SoundManager.Instance.Play(SoundType.Error);      // <-- DODAJ
            ErrorText.Text = LocalizationManager.Instance.Translate(key);
        }

        private void ShowError(System.Collections.Generic.List<string> keys)
        {
            SoundManager.Instance.Play(SoundType.Error);      // <-- DODAJ
            ErrorText.Text = string.Join(" ", keys.Select(k => LocalizationManager.Instance.Translate(k)));
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
