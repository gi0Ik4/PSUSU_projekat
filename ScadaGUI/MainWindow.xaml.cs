using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using DataConcentrator;
using Microsoft.Win32;
using ScadaGUI.Localization;
using ScadaGUI.Settings;
using ScadaGUI.Sound;
using ScadaGUI.Theming;
using ScadaGUI.ViewModels;

namespace ScadaGUI
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly ObservableCollection<TagRowViewModel> _tagViewModels = new ObservableCollection<TagRowViewModel>();
        private readonly ObservableCollection<EventLogEntry> _events = new ObservableCollection<EventLogEntry>();

        /// <summary>
        /// Spreci da SelectionChanged/Click handleri odrade nesto dok jos
        /// popunjavamo combo box-eve u konstruktoru (inace bi npr. ThemeCombo
        /// okinuo promenu teme pre nego sto je prozor uopste prikazan).
        /// </summary>
        private bool _isInitializing = true;

        public MainWindow()
        {
            InitializeComponent();

            TagsGrid.ItemsSource = _tagViewModels;
            EventsListBox.ItemsSource = _events;

            InitLanguageCombo();
            InitTimeZoneCombo();
            InitDateFormatCombo();
            InitThemeCombo();
            InitSoundControls();

            AppSettings.Instance.SettingsChanged += (s, e) => RefreshAllTimestamps();

            // Kada se tema promeni, boje redova (crvena/zuta) moraju da se preracunaju,
            // jer se za svaku temu koriste drugaciji tonovi.
            ThemeManager.Instance.ThemeChanged += (s, e) => RefreshAllRowColors();

            _isInitializing = false;

            LoadTagsFromDatabase();
            WireInputTags();
        }

        private void WireInputTags()
        {
            lock (ContextClass.DbLock)
            {
                foreach (AnalogInput ai in ContextClass.Instance.AnalogInputs)
                {
                    ai.AlarmActivated -= OnAlarmActivated;
                    ai.AlarmActivated += OnAlarmActivated;
                    ai.PropertyChanged -= Tag_PropertyChanged;
                    ai.PropertyChanged += Tag_PropertyChanged;
                    ai.StartScan();
                }

                foreach (DigitalInput di in ContextClass.Instance.DigitalInputs)
                {
                    di.PropertyChanged -= Tag_PropertyChanged;
                    di.PropertyChanged += Tag_PropertyChanged;
                    di.StartScan();
                }
            }
        }

        private void InitLanguageCombo()
        {
            LanguageCombo.Items.Add(new System.Windows.Controls.ComboBoxItem { Content = "Srpski", Tag = AppLanguage.Serbian });
            LanguageCombo.Items.Add(new System.Windows.Controls.ComboBoxItem { Content = "English", Tag = AppLanguage.English });
            LanguageCombo.SelectedIndex = 0;
        }

        private void InitTimeZoneCombo()
        {
            foreach (var tz in AppSettings.GetAvailableTimeZones())
                TimeZoneCombo.Items.Add(tz);

            var local = AppSettings.GetAvailableTimeZones().FirstOrDefault(t => t.Id == TimeZoneInfo.Local.Id);
            TimeZoneCombo.SelectedItem = local ?? TimeZoneCombo.Items[0];
        }

        private void InitDateFormatCombo()
        {
            foreach (var fmt in AppSettings.AvailableDateFormats)
                DateFormatCombo.Items.Add(fmt);
            DateFormatCombo.SelectedIndex = 0;
        }

        // ================= MOJ DEO: TEMA =================

        private void InitThemeCombo()
        {
            ThemeCombo.Items.Add(new System.Windows.Controls.ComboBoxItem
            {
                Content = LocalizationManager.Instance.Translate("ThemeLight"),
                Tag = AppTheme.Light
            });
            ThemeCombo.Items.Add(new System.Windows.Controls.ComboBoxItem
            {
                Content = LocalizationManager.Instance.Translate("ThemeDark"),
                Tag = AppTheme.Dark
            });

            ThemeCombo.SelectedIndex = ThemeManager.Instance.CurrentTheme == AppTheme.Dark ? 1 : 0;

            // Kada se promeni jezik, natpisi "Svetla/Tamna" moraju da se prevedu.
            LocalizationManager.Instance.PropertyChanged += (s, e) => RefreshThemeComboLabels();
        }

        private void RefreshThemeComboLabels()
        {
            bool prev = _isInitializing;
            _isInitializing = true;   // ne diraj temu dok samo menjamo natpise

            int selected = ThemeCombo.SelectedIndex;

            ((System.Windows.Controls.ComboBoxItem)ThemeCombo.Items[0]).Content =
                LocalizationManager.Instance.Translate("ThemeLight");
            ((System.Windows.Controls.ComboBoxItem)ThemeCombo.Items[1]).Content =
                LocalizationManager.Instance.Translate("ThemeDark");

            ThemeCombo.SelectedIndex = selected;

            _isInitializing = prev;
        }

        private void ThemeCombo_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;

            var item = ThemeCombo.SelectedItem as System.Windows.Controls.ComboBoxItem;
            if (item != null && item.Tag is AppTheme)
            {
                // Setter u ThemeManager-u sam menja recnik boja -> ceo UI se prefarba.
                ThemeManager.Instance.CurrentTheme = (AppTheme)item.Tag;

                AddEvent("THEME: " + LocalizationManager.Instance.Translate(
                    ThemeManager.Instance.CurrentTheme == AppTheme.Dark ? "ThemeDark" : "ThemeLight"));
            }
        }

        // ================= MOJ DEO: ZVUK =================

        private void InitSoundControls()
        {
            SoundCheckBox.IsChecked = SoundManager.Instance.IsSoundEnabled;
            VolumeSlider.Value = SoundManager.Instance.Volume;
            VolumeSlider.IsEnabled = SoundManager.Instance.IsSoundEnabled;
        }

        private void SoundCheckBox_Click(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;

            bool enabled = SoundCheckBox.IsChecked == true;

            SoundManager.Instance.IsSoundEnabled = enabled;
            VolumeSlider.IsEnabled = enabled;

            AddEvent("SOUND: " + LocalizationManager.Instance.Translate(enabled ? "On" : "Off"));

            // Mala potvrda da je zvuk ponovo ukljucen.
            if (enabled) SoundManager.Instance.Play(SoundType.Success);
        }

        private void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            SoundManager.Instance.Volume = e.NewValue;
        }

        private void TestSoundButton_Click(object sender, RoutedEventArgs e)
        {
            if (SoundManager.Instance.IsMuted)
            {
                MessageBox.Show(LocalizationManager.Instance.Translate("SoundIsMuted"));
                return;
            }

            SoundManager.Instance.Play(SoundType.Alarm);
        }

        // ================= TAGOVI / TABELA =================

        private void LoadTagsFromDatabase()
        {
            _tagViewModels.Clear();

            List<Tag> tags;
            lock (ContextClass.DbLock)
            {
                tags = ContextClass.Instance.Tags.ToList();
            }

            foreach (var tag in tags.OrderBy(t => t.GetType().Name).ThenBy(t => t.Name))
            {
                var vm = new TagRowViewModel(tag);
                UpdateRowColor(vm);
                _tagViewModels.Add(vm);
            }
        }

        /// <summary>
        /// Boje redova se NE hardkoduju vise (ranije su bile fiksne #FF8A80 / #FFF59D).
        /// Sada se citaju iz aktivnog recnika teme, pa u dark temi dobijamo tamnije
        /// tonove crvene/zute na kojima je svetao tekst i dalje citljiv.
        /// </summary>
        private static Brush GetThemeBrush(string key)
        {
            var brush = Application.Current.TryFindResource(key) as Brush;
            return brush ?? Brushes.Transparent;
        }

        private void UpdateRowColor(TagRowViewModel vm)
        {
            var ai = vm.Model as AnalogInput;
            if (ai == null)
            {
                vm.RowBackground = Brushes.Transparent;
                return;
            }

            List<Alarm> alarms;
            lock (ContextClass.DbLock)
            {
                alarms = ContextClass.Instance.Alarms.Where(a => a.TagName == ai.Name).ToList();
            }

            if (alarms.Any(a => a.State == AlarmState.Active))
                vm.RowBackground = GetThemeBrush("AlarmActiveRowBrush");
            else if (alarms.Any(a => a.State == AlarmState.Acknowledged))
                vm.RowBackground = GetThemeBrush("AlarmAcknowledgedRowBrush");
            else
                vm.RowBackground = Brushes.Transparent;
        }

        /// <summary>Poziva se posle promene teme - da alarmni redovi dobiju boje nove teme.</summary>
        private void RefreshAllRowColors()
        {
            foreach (var vm in _tagViewModels)
                UpdateRowColor(vm);
        }

        private void Tag_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName != "Value") return;

            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                var tag = (Tag)sender;
                var vm = _tagViewModels.FirstOrDefault(t => t.Model == tag);
                if (vm != null)
                {
                    vm.RefreshLocalizedDisplay();
                    UpdateRowColor(vm);
                }
            }));
        }

        /// <summary>
        /// Handler za AlarmActivated. Pazi: OVO SE POZIVA IZ POZADINSKE SKENIRAJUCE NITI
        /// (AnalogInput.ScanLoop -> EvaluateAlarms), zato sve ide preko Dispatcher-a.
        ///
        /// SoundManager.Play() je i sam bezbedan za pozive iz druge niti, ali ga ovde
        /// zovemo unutar BeginInvoke bloka - zajedno sa ostalim UI azuriranjima.
        /// </summary>
        private static void OnAlarmActivated(string alarmMessage)
        {
            Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                var main = Application.Current.MainWindow as MainWindow;
                if (main == null) return;

                main.AddEvent("ALARM: " + alarmMessage);

                foreach (var vm in main._tagViewModels)
                    main.UpdateRowColor(vm);

                // ---- MOJ DEO: zvucna signalizacija alarma ----
                SoundManager.Instance.Play(SoundType.Alarm);
            }));
        }

        private void AddEvent(string message)
        {
            var entry = new EventLogEntry(DateTime.Now, message);
            _events.Insert(0, entry);
            while (_events.Count > 200) _events.RemoveAt(_events.Count - 1);
        }

        private void RefreshAllTimestamps()
        {
            foreach (var ev in _events) ev.RefreshDisplay();
        }

        private void LanguageCombo_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            var item = LanguageCombo.SelectedItem as System.Windows.Controls.ComboBoxItem;
            if (item != null && item.Tag is AppLanguage)
            {
                LocalizationManager.Instance.CurrentLanguage = (AppLanguage)item.Tag;
                foreach (var vm in _tagViewModels) vm.RefreshLocalizedDisplay();
            }
        }

        private void TimeZoneCombo_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            var tz = TimeZoneCombo.SelectedItem as TimeZoneInfo;
            if (tz != null) AppSettings.Instance.SelectedTimeZone = tz;
        }

        private void DateFormatCombo_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            var fmt = DateFormatCombo.SelectedItem as string;
            if (fmt != null) AppSettings.Instance.SelectedDateFormat = fmt;
        }

        private void AddTagButton_Click(object sender, RoutedEventArgs e)
        {
            var wnd = new AddWindow { Owner = this };
            if (wnd.ShowDialog() == true)
            {
                LoadTagsFromDatabase();
                WireInputTags();

                SoundManager.Instance.Play(SoundType.Success);
            }
        }

        private void RemoveButton_Click(object sender, RoutedEventArgs e)
        {
            var vm = TagsGrid.SelectedItem as TagRowViewModel;
            if (vm == null)
            {
                SoundManager.Instance.Play(SoundType.Error);
                MessageBox.Show(LocalizationManager.Instance.Translate("NoTagSelected"));
                return;
            }

            var confirm = MessageBox.Show(
                LocalizationManager.Instance.Translate("ConfirmRemoveTag"),
                LocalizationManager.Instance.Translate("Remove"),
                MessageBoxButton.YesNo);

            if (confirm != MessageBoxResult.Yes) return;

            var ai = vm.Model as AnalogInput;
            if (ai != null) ai.StopScan();

            var di = vm.Model as DigitalInput;
            if (di != null) di.StopScan();

            lock (ContextClass.DbLock)
            {
                var relatedAlarms = ContextClass.Instance.Alarms.Where(a => a.TagName == vm.Name).ToList();
                foreach (var alarm in relatedAlarms) ContextClass.Instance.Alarms.Remove(alarm);

                ContextClass.Instance.Tags.Remove(vm.Model);
                ContextClass.Instance.SaveChanges();
            }

            DataConcentrator.Logging.Logger.Log("RemoveTag", vm.Name);
            LoadTagsFromDatabase();

            SoundManager.Instance.Play(SoundType.Success);
        }

        private void ReportButton_Click(object sender, RoutedEventArgs e)
        {
            var lines = ReportGenerator.Generate();
            if (lines.Count == 0)
            {
                SoundManager.Instance.Play(SoundType.Error);
                MessageBox.Show(LocalizationManager.Instance.Translate("ReportEmptyNoData"));
                return;
            }

            var dialog = new SaveFileDialog
            {
                FileName = string.Format("report_{0:yyyyMMdd_HHmmss}.txt", DateTime.Now),
                Filter = "Text files (*.txt)|*.txt"
            };

            if (dialog.ShowDialog() == true)
            {
                File.WriteAllLines(dialog.FileName, lines);
                DataConcentrator.Logging.Logger.Log("Report", dialog.FileName);

                SoundManager.Instance.Play(SoundType.Success);
                MessageBox.Show(LocalizationManager.Instance.Translate("ReportGenerated"));
            }
        }

        private void ScanCheckBox_Click(object sender, RoutedEventArgs e)
        {
            var checkBox = (System.Windows.Controls.CheckBox)sender;
            var vm = (TagRowViewModel)checkBox.DataContext;
            bool newState = checkBox.IsChecked == true;

            vm.ScanEnabled = newState;

            lock (ContextClass.DbLock)
            {
                ContextClass.Instance.SaveChanges();
            }

            DataConcentrator.Logging.Logger.Log("SetScanEnabled", vm.Name + " = " + newState);
        }

        private void AlarmsButton_Click(object sender, RoutedEventArgs e)
        {
            var vm = (TagRowViewModel)((FrameworkElement)sender).DataContext;
            var wnd = new AlarmDetailsWindow((AnalogInput)vm.Model) { Owner = this };
            wnd.ShowDialog();
            UpdateRowColor(vm);
        }

        private void WriteButton_Click(object sender, RoutedEventArgs e)
        {
            var vm = (TagRowViewModel)((FrameworkElement)sender).DataContext;
            var wnd = new ValueEntryWindow(vm.Model) { Owner = this };
            wnd.ShowDialog();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            List<AnalogInput> analogInputs;
            List<DigitalInput> digitalInputs;

            lock (ContextClass.DbLock)
            {
                analogInputs = ContextClass.Instance.AnalogInputs.ToList();
                digitalInputs = ContextClass.Instance.DigitalInputs.ToList();
            }

            // StopScan() ceka (Join) da se skenirajuca nit zavrsi - to se radi VAN lock-a,
            // jer nit unutar EvaluateAlarms sama uzima ContextClass.DbLock; da smo ovde drzali
            // lock dok cekamo Join, doslo bi do deadlock-a.
            foreach (var ai in analogInputs) ai.StopScan();
            foreach (var di in digitalInputs) di.StopScan();

            if (PLC.Instance != null)
            {
                PLC.Instance.Abort();
            }

            lock (ContextClass.DbLock)
            {
                ContextClass.Instance.SaveChanges();
                ContextClass.Instance.Dispose();
            }

            DataConcentrator.Logging.Logger.Log("Shutdown", "Aplikacija zatvorena.");
        }

        // ================= EXPORT / IMPORT (Lazarov deo) =================
        // Nije menjana logika - samo su dodati zvucni signali i lokalizovane poruke.

        private void ExportConfiguration_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                SaveFileDialog saveFileDialog = new SaveFileDialog
                {
                    Filter = "JSON files (*.json)|*.json",
                    FileName = "scada_configuration.json"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    ConfigurationExportImportService.ExportConfiguration(saveFileDialog.FileName);

                    AddEvent("EXPORT CONFIGURATION: " + saveFileDialog.FileName);

                    SoundManager.Instance.Play(SoundType.Success);

                    MessageBox.Show(
                        LocalizationManager.Instance.Translate("ExportSuccess"),
                        LocalizationManager.Instance.Translate("ExportConfig"),
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                SoundManager.Instance.Play(SoundType.Error);

                MessageBox.Show(
                    LocalizationManager.Instance.Translate("ExportError") + "\n" + ex.Message,
                    LocalizationManager.Instance.Translate("ExportConfig"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void ImportConfiguration_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                OpenFileDialog openFileDialog = new OpenFileDialog
                {
                    Filter = "JSON files (*.json)|*.json"
                };

                if (openFileDialog.ShowDialog() == true)
                {
                    MessageBoxResult result = MessageBox.Show(
                        LocalizationManager.Instance.Translate("ConfirmImport"),
                        LocalizationManager.Instance.Translate("ImportConfig"),
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (result != MessageBoxResult.Yes)
                        return;

                    ConfigurationExportImportService.ImportConfiguration(openFileDialog.FileName);

                    LoadTagsFromDatabase();
                    WireInputTags();
                    AddEvent("IMPORT CONFIGURATION: " + openFileDialog.FileName);

                    SoundManager.Instance.Play(SoundType.Success);

                    MessageBox.Show(
                        LocalizationManager.Instance.Translate("ImportSuccess"),
                        LocalizationManager.Instance.Translate("ImportConfig"),
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                SoundManager.Instance.Play(SoundType.Error);

                MessageBox.Show(
                    LocalizationManager.Instance.Translate("ImportError") + "\n" + ex.Message,
                    LocalizationManager.Instance.Translate("ImportConfig"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
