using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace ScadaGUI.Localization
{
    public enum AppLanguage
    {
        Serbian,
        English
    }

    public class LocalizationManager : INotifyPropertyChanged
    {
        public static LocalizationManager Instance { get; } = new LocalizationManager();

        public event PropertyChangedEventHandler PropertyChanged;

        private AppLanguage _currentLanguage = AppLanguage.Serbian;

        public AppLanguage CurrentLanguage
        {
            get { return _currentLanguage; }
            set
            {
                if (_currentLanguage == value) return;
                _currentLanguage = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentLanguage)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
            }
        }

        public string this[string key]
        {
            get { return Translate(key); }
        }

        public string Translate(string key)
        {
            Tuple<string, string> pair;
            if (Dictionary.TryGetValue(key, out pair))
                return _currentLanguage == AppLanguage.Serbian ? pair.Item1 : pair.Item2;
            return key;
        }

        private static readonly Dictionary<string, Tuple<string, string>> Dictionary = new Dictionary<string, Tuple<string, string>>
        {
            ["AppTitle"] = Tuple.Create("SCADA Aplikacija — Pivara", "SCADA Application — Brewery"),
            ["MainTabTags"] = Tuple.Create("Tagovi", "Tags"),
            ["RecentEvents"] = Tuple.Create("Poslednji dogadjaji", "Recent events"),

            ["Add"] = Tuple.Create("Dodaj", "Add"),
            ["Remove"] = Tuple.Create("Ukloni", "Remove"),
            ["Report"] = Tuple.Create("Izvestaj", "Report"),
            ["Save"] = Tuple.Create("Sacuvaj", "Save"),
            ["Cancel"] = Tuple.Create("Otkazi", "Cancel"),
            ["Close"] = Tuple.Create("Zatvori", "Close"),
            ["Write"] = Tuple.Create("Upisi", "Write"),
            ["Alarms"] = Tuple.Create("Alarmi", "Alarms"),
            ["Acknowledge"] = Tuple.Create("Potvrdi", "Acknowledge"),

            ["Language"] = Tuple.Create("Jezik", "Language"),
            ["TimeZone"] = Tuple.Create("Vremenska zona", "Time zone"),
            ["DateFormat"] = Tuple.Create("Format datuma", "Date format"),
            ["Serbian"] = Tuple.Create("Srpski", "Serbian"),
            ["English"] = Tuple.Create("Engleski", "English"),

            ["ColName"] = Tuple.Create("Naziv", "Name"),
            ["ColType"] = Tuple.Create("Tip", "Type"),
            ["ColDescription"] = Tuple.Create("Opis", "Description"),
            ["ColIOAddress"] = Tuple.Create("I/O adresa", "I/O address"),
            ["ColCurrentValue"] = Tuple.Create("Trenutna vrednost", "Current value"),
            ["ColScan"] = Tuple.Create("Skeniranje", "Scan"),
            ["ColActions"] = Tuple.Create("Akcije", "Actions"),

            ["AddWindowTitle"] = Tuple.Create("Dodaj tag / alarm", "Add tag / alarm"),
            ["SelectType"] = Tuple.Create("Izaberi tip", "Select type"),
            ["Name"] = Tuple.Create("Naziv", "Name"),
            ["Description"] = Tuple.Create("Opis", "Description"),
            ["IOAddress"] = Tuple.Create("I/O adresa", "I/O address"),
            ["ScanTime"] = Tuple.Create("Vreme skeniranja (s)", "Scan time (s)"),
            ["ScanEnabled"] = Tuple.Create("Skeniranje ukljuceno", "Scan enabled"),
            ["LowLimit"] = Tuple.Create("Donja granica", "Low limit"),
            ["HighLimit"] = Tuple.Create("Gornja granica", "High limit"),
            ["Units"] = Tuple.Create("Jedinica mere", "Units"),
            ["InitialValue"] = Tuple.Create("Pocetna vrednost", "Initial value"),
            ["Deadband"] = Tuple.Create("Mrtva zona (deadband)", "Deadband"),
            ["Hysteresis"] = Tuple.Create("Histerezis", "Hysteresis"),
            ["AlarmTag"] = Tuple.Create("Tag", "Tag"),
            ["LimitValue"] = Tuple.Create("Granicna vrednost", "Limit value"),
            ["Direction"] = Tuple.Create("Smer", "Direction"),
            ["Above"] = Tuple.Create("Iznad", "Above"),
            ["Below"] = Tuple.Create("Ispod", "Below"),
            ["Message"] = Tuple.Create("Poruka", "Message"),
            ["State"] = Tuple.Create("Stanje", "State"),

            ["Active"] = Tuple.Create("Aktivan", "Active"),
            ["Acknowledged"] = Tuple.Create("Potvrdjen", "Acknowledged"),
            ["Inactive"] = Tuple.Create("Neaktivan", "Inactive"),

            ["On"] = Tuple.Create("UKLJ", "ON"),
            ["Off"] = Tuple.Create("ISKLJ", "OFF"),

            ["ErrorRequiredField"] = Tuple.Create("Sva obavezna polja moraju biti popunjena.", "All required fields must be filled in."),
            ["ErrorDuplicateName"] = Tuple.Create("Tag sa tim imenom vec postoji.", "A tag with that name already exists."),
            ["ErrorInvalidNumber"] = Tuple.Create("Unesite ispravnu brojnu vrednost.", "Please enter a valid numeric value."),
            ["ErrorOutOfRange"] = Tuple.Create("Vrednost je izvan dozvoljenog opsega.", "Value is out of the allowed range."),
            ["ErrorLowGreaterThanHigh"] = Tuple.Create("Donja granica ne sme biti veca od gornje.", "Low limit cannot be greater than high limit."),
            ["ErrorAlarmOnlyOnAI"] = Tuple.Create("Alarm se moze vezati samo za analogni ulaz (AI).", "An alarm can only be attached to an analog input (AI)."),
            ["NoTagSelected"] = Tuple.Create("Nijedan tag nije izabran.", "No tag selected."),
            ["ConfirmRemoveTag"] = Tuple.Create("Da li ste sigurni da zelite da uklonite izabrani tag?", "Are you sure you want to remove the selected tag?"),
            ["ConfirmRemoveAlarm"] = Tuple.Create("Da li ste sigurni da zelite da uklonite izabrani alarm?", "Are you sure you want to remove the selected alarm?"),
            ["ReportGenerated"] = Tuple.Create("Izvestaj je uspesno generisan.", "Report generated successfully."),
            ["ReportEmptyNoData"] = Tuple.Create("Nema podataka koji odgovaraju uslovu izvestaja.", "No data matches the report condition."),

            ["TooltipAdd"] = Tuple.Create("Dodaje novi tag ili alarm", "Adds a new tag or alarm"),
            ["TooltipRemove"] = Tuple.Create("Uklanja izabrani tag", "Removes the selected tag"),
            ["TooltipReport"] = Tuple.Create("Generise izvestaj o vrednostima analognih ulaza u okolini sredisnje vrednosti", "Generates a report of analog input values around the midpoint value"),
            ["TooltipScan"] = Tuple.Create("Ukljucuje/iskljucuje skeniranje ulazne velicine", "Enables/disables scanning of the input value"),
            ["TooltipLanguage"] = Tuple.Create("Promena jezika aplikacije", "Change the application language"),
            ["TooltipTimeZone"] = Tuple.Create("Vremenska zona za prikaz vremenskih oznaka", "Time zone used to display timestamps"),
            ["TooltipDateFormat"] = Tuple.Create("Format prikaza datuma i vremena", "Display format for date and time"),
            ["TooltipWrite"] = Tuple.Create("Upisuje vrednost u izlaznu velicinu", "Writes a value to the output tag"),
            ["TooltipAlarms"] = Tuple.Create("Prikazuje alarme vezane za ovaj tag", "Shows alarms attached to this tag"),
            ["TooltipAcknowledge"] = Tuple.Create("Potvrdjuje aktivan alarm", "Acknowledges the active alarm"),

            // ================= DODATO: TEMA I ZVUK =================

            ["Theme"] = Tuple.Create("Tema", "Theme"),
            ["ThemeLight"] = Tuple.Create("Svetla", "Light"),
            ["ThemeDark"] = Tuple.Create("Tamna", "Dark"),

            ["Sound"] = Tuple.Create("Zvuk", "Sound"),
            ["Volume"] = Tuple.Create("Jacina", "Volume"),
            ["TestSound"] = Tuple.Create("Test zvuka", "Test sound"),
            ["SoundIsMuted"] = Tuple.Create("Zvuk je trenutno iskljucen.", "Sound is currently muted."),

            ["TooltipTheme"] = Tuple.Create("Promena teme (svetla / tamna)", "Change the theme (light / dark)"),
            ["TooltipSound"] = Tuple.Create("Ukljucuje/iskljucuje zvucnu signalizaciju alarma",
                                            "Enables/disables audible alarm signalling"),
            ["TooltipVolume"] = Tuple.Create("Jacina zvuka", "Sound volume"),
            ["TooltipTestSound"] = Tuple.Create("Pusta probni alarmni zvuk", "Plays a test alarm sound"),

            // ================= DODATO: EXPORT / IMPORT =================

            ["ExportConfig"] = Tuple.Create("Izvoz konfiguracije", "Export configuration"),
            ["ImportConfig"] = Tuple.Create("Uvoz konfiguracije", "Import configuration"),
            ["TooltipExportConfig"] = Tuple.Create("Cuva tagove i alarme u JSON fajl",
                                                   "Saves tags and alarms to a JSON file"),
            ["TooltipImportConfig"] = Tuple.Create("Ucitava tagove i alarme iz JSON fajla",
                                                   "Loads tags and alarms from a JSON file"),
            ["ExportSuccess"] = Tuple.Create("Konfiguracija je uspesno izvezena.",
                                             "Configuration exported successfully."),
            ["ImportSuccess"] = Tuple.Create("Konfiguracija je uspesno uvezena.",
                                             "Configuration imported successfully."),
            ["ExportError"] = Tuple.Create("Greska prilikom izvoza konfiguracije:",
                                           "Error while exporting the configuration:"),
            ["ImportError"] = Tuple.Create("Greska prilikom uvoza konfiguracije:",
                                           "Error while importing the configuration:"),
            ["ConfirmImport"] = Tuple.Create(
                "Uvoz konfiguracije ce obrisati trenutne tagove i alarme. Da li zelite da nastavite?",
                "Importing a configuration will delete the current tags and alarms. Do you want to continue?"),
        };
    }
}
