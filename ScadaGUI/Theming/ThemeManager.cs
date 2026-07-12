using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;

namespace ScadaGUI.Theming
{
    /// <summary>Dostupne teme aplikacije.</summary>
    public enum AppTheme
    {
        Light,
        Dark
    }

    /// <summary>
    /// Upravlja temom aplikacije (svetla / tamna).
    ///
    /// Princip rada:
    /// U App.xaml su u MergedDictionaries ucitana TRI recnika:
    ///   [0] Themes/LightTheme.xaml   <- OVAJ se menja u letu (Light <-> Dark)
    ///   [1] Themes/ControlStyles.xaml
    ///
    /// ControlStyles.xaml sve boje uzima preko {DynamicResource ...}, a ne
    /// {StaticResource ...}. Zbog toga je dovoljno zameniti recnik boja na
    /// indeksu [0] i WPF sam ponovo razresi sve DynamicResource reference -
    /// ceo UI se prefarba odmah, bez restarta aplikacije.
    ///
    /// Singleton je (kao ContextClass, LocalizationManager, AppSettings) i
    /// implementira INotifyPropertyChanged, pa se moze bind-ovati iz XAML-a.
    /// </summary>
    public class ThemeManager : INotifyPropertyChanged
    {
        private const string LightThemeUri = "Themes/LightTheme.xaml";
        private const string DarkThemeUri = "Themes/DarkTheme.xaml";

        public static ThemeManager Instance { get; } = new ThemeManager();

        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>Javlja se svaki put kada se tema promeni (koristi MainWindow za osvezavanje boja redova).</summary>
        public event EventHandler ThemeChanged;

        private ThemeManager() { }

        private AppTheme _currentTheme = AppTheme.Light;

        public AppTheme CurrentTheme
        {
            get { return _currentTheme; }
            set
            {
                if (_currentTheme == value) return;

                _currentTheme = value;
                ApplyTheme(value);

                OnPropertyChanged("CurrentTheme");
                OnPropertyChanged("IsDarkTheme");

                DataConcentrator.Logging.Logger.Log("ThemeChanged", value.ToString());

                ThemeChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>Pomocna bool osobina - zgodna za direktan bind na CheckBox.IsChecked.</summary>
        public bool IsDarkTheme
        {
            get { return _currentTheme == AppTheme.Dark; }
            set { CurrentTheme = value ? AppTheme.Dark : AppTheme.Light; }
        }

        public void ToggleTheme()
        {
            CurrentTheme = _currentTheme == AppTheme.Light ? AppTheme.Dark : AppTheme.Light;
        }

        /// <summary>
        /// Fizicki menja recnik boja u App.Resources.MergedDictionaries.
        /// Stari recnik boja se pronalazi po imenu fajla u Source-u i zamenjuje novim,
        /// tako da ControlStyles.xaml ostaje netaknut.
        /// </summary>
        private static void ApplyTheme(AppTheme theme)
        {
            if (Application.Current == null) return;

            string newUri = theme == AppTheme.Dark ? DarkThemeUri : LightThemeUri;

            var dictionaries = Application.Current.Resources.MergedDictionaries;

            // Pronadji trenutno ucitan recnik boja (Light ILI Dark).
            var oldDict = dictionaries.FirstOrDefault(d =>
                d.Source != null &&
                (d.Source.OriginalString.EndsWith("LightTheme.xaml", StringComparison.OrdinalIgnoreCase) ||
                 d.Source.OriginalString.EndsWith("DarkTheme.xaml", StringComparison.OrdinalIgnoreCase)));

            var newDict = new ResourceDictionary
            {
                Source = new Uri(newUri, UriKind.Relative)
            };

            if (oldDict != null)
            {
                // Zamena "na mestu" (isti indeks) - da recnik boja ostane ISPRED
                // ControlStyles.xaml, kako je i zamisljeno u App.xaml.
                int index = dictionaries.IndexOf(oldDict);
                dictionaries[index] = newDict;
            }
            else
            {
                // Fallback: ako iz nekog razloga nije nadjen, samo ga dodaj.
                dictionaries.Insert(0, newDict);
            }
        }

        private void OnPropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
