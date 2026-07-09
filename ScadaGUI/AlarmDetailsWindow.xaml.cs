using System.Linq;
using System.Windows;
using DataConcentrator;
using ScadaGUI.Localization;

namespace ScadaGUI
{
    public partial class AlarmDetailsWindow : Window
    {
        private readonly AnalogInput _tag;

        public AlarmDetailsWindow(AnalogInput tag)
        {
            InitializeComponent();
            _tag = tag;
            TagTitle.Text = tag.Name;
            RefreshGrid();

            LocalizationManager.Instance.PropertyChanged += (s, e) => RefreshGrid();
        }

        private void RefreshGrid()
        {
            lock (ContextClass.DbLock)
            {
                AlarmsGrid.ItemsSource = ContextClass.Instance.Alarms.Where(a => a.TagName == _tag.Name).ToList();
            }
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var wnd = new AddWindow(_tag.Name) { Owner = this };
            if (wnd.ShowDialog() == true)
            {
                RefreshGrid();
            }
        }

        private void RemoveButton_Click(object sender, RoutedEventArgs e)
        {
            var alarm = AlarmsGrid.SelectedItem as Alarm;
            if (alarm == null)
            {
                MessageBox.Show(LocalizationManager.Instance.Translate("NoTagSelected"));
                return;
            }

            var confirm = MessageBox.Show(
                LocalizationManager.Instance.Translate("ConfirmRemoveAlarm"),
                LocalizationManager.Instance.Translate("Remove"),
                MessageBoxButton.YesNo);

            if (confirm == MessageBoxResult.Yes)
            {
                lock (ContextClass.DbLock)
                {
                    ContextClass.Instance.Alarms.Remove(alarm);
                    ContextClass.Instance.SaveChanges();
                }
                DataConcentrator.Logging.Logger.Log("RemoveAlarm", alarm.TagName + " #" + alarm.Id);
                RefreshGrid();
            }
        }

        private void AcknowledgeButton_Click(object sender, RoutedEventArgs e)
        {
            var alarm = AlarmsGrid.SelectedItem as Alarm;
            if (alarm == null)
            {
                MessageBox.Show(LocalizationManager.Instance.Translate("NoTagSelected"));
                return;
            }

            if (alarm.State == AlarmState.Active)
            {
                lock (ContextClass.DbLock)
                {
                    alarm.State = AlarmState.Acknowledged;
                    ContextClass.Instance.SaveChanges();
                }
                DataConcentrator.Logging.Logger.Log("AcknowledgeAlarm", alarm.TagName + " #" + alarm.Id);
            }

            RefreshGrid();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
