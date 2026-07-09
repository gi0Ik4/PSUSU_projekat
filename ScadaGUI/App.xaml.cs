using System.Linq;
using System.Windows;
using DataConcentrator;
using DataConcentrator.Logging;

namespace ScadaGUI
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            if (!ContextClass.Instance.Tags.Any())
            {
                SeedDemoData();
            }

            Logger.Log("Startup", "Aplikacija pokrenuta.");
        }

        /// <summary>
        /// Demo konfiguracija za automatsku pivaru (Beer Brewing Plant), mapirana na
        /// fiksnu semu adresa iz PLCSimulatorManager-a: ADDR001-004 (AI), ADDR005-008 (AO),
        /// ADDR009/011-013 (DI), ADDR010/014-016 (DO).
        /// </summary>
        private void SeedDemoData()
        {
            // --- Analogni ulazi (AI) ---
            var fermTemp = new AnalogInput
            {
                Name = "FERM_TEMP", Description = "Temperatura fermentora", IOAddress = "ADDR001",
                ScanTime = 1, ScanEnabled = true, LowLimit = 15, HighLimit = 25, Units = "°C",
                Deadband = 0.2, Hysteresis = 0.5
            };
            var tankPressure = new AnalogInput
            {
                Name = "TANK_PRESSURE", Description = "Pritisak u tanku", IOAddress = "ADDR002",
                ScanTime = 1, ScanEnabled = true, LowLimit = 0.8, HighLimit = 2.5, Units = "bar",
                Deadband = 0.05, Hysteresis = 0.1
            };
            var liquidLevel = new AnalogInput
            {
                Name = "LIQUID_LEVEL", Description = "Nivo tecnosti", IOAddress = "ADDR003",
                ScanTime = 1, ScanEnabled = true, LowLimit = 10, HighLimit = 90, Units = "%",
                Deadband = 1, Hysteresis = 2
            };
            var phValue = new AnalogInput
            {
                Name = "PH_VALUE", Description = "pH vrednost", IOAddress = "ADDR004",
                ScanTime = 2, ScanEnabled = true, LowLimit = 4, HighLimit = 6, Units = "pH",
                Deadband = 0.05, Hysteresis = 0.1
            };

            ContextClass.Instance.Tags.Add(fermTemp);
            ContextClass.Instance.Tags.Add(tankPressure);
            ContextClass.Instance.Tags.Add(liquidLevel);
            ContextClass.Instance.Tags.Add(phValue);

            // --- Analogni izlazi (AO) ---
            ContextClass.Instance.Tags.Add(new AnalogOutput
            {
                Name = "TEMP_SETPOINT", Description = "Zadavanje temperature", IOAddress = "ADDR005",
                LowLimit = 15, HighLimit = 25, Units = "°C", InitialValue = 20
            });
            ContextClass.Instance.Tags.Add(new AnalogOutput
            {
                Name = "MIXER_SPEED", Description = "Brzina mesalice", IOAddress = "ADDR006",
                LowLimit = 0, HighLimit = 100, Units = "%", InitialValue = 50
            });
            ContextClass.Instance.Tags.Add(new AnalogOutput
            {
                Name = "VALVE_OPENING", Description = "Otvorenost regulacionog ventila", IOAddress = "ADDR007",
                LowLimit = 0, HighLimit = 100, Units = "%", InitialValue = 0
            });
            ContextClass.Instance.Tags.Add(new AnalogOutput
            {
                Name = "PUMP_SPEED", Description = "Brzina pumpe", IOAddress = "ADDR008",
                LowLimit = 0, HighLimit = 100, Units = "%", InitialValue = 0
            });

            // --- Digitalni ulazi (DI) ---
            ContextClass.Instance.Tags.Add(new DigitalInput
            {
                Name = "PUMP_ON", Description = "Pumpa ukljucena", IOAddress = "ADDR009",
                ScanTime = 1, ScanEnabled = true
            });
            ContextClass.Instance.Tags.Add(new DigitalInput
            {
                Name = "DOOR_CLOSED", Description = "Vrata zatvorena", IOAddress = "ADDR011",
                ScanTime = 1, ScanEnabled = true
            });
            ContextClass.Instance.Tags.Add(new DigitalInput
            {
                Name = "LEVEL_MAX", Description = "Nivo MAX", IOAddress = "ADDR012",
                ScanTime = 1, ScanEnabled = true
            });
            ContextClass.Instance.Tags.Add(new DigitalInput
            {
                Name = "EMERGENCY_STOP", Description = "Hitni STOP", IOAddress = "ADDR013",
                ScanTime = 1, ScanEnabled = true
            });

            // --- Digitalni izlazi (DO) ---
            ContextClass.Instance.Tags.Add(new DigitalOutput
            {
                Name = "HEATER", Description = "Grejac ON/OFF", IOAddress = "ADDR010", InitialValue = false
            });
            ContextClass.Instance.Tags.Add(new DigitalOutput
            {
                Name = "PUMP", Description = "Pumpa ON/OFF", IOAddress = "ADDR014", InitialValue = false
            });
            ContextClass.Instance.Tags.Add(new DigitalOutput
            {
                Name = "MIXER", Description = "Mesalica ON/OFF", IOAddress = "ADDR015", InitialValue = false
            });
            ContextClass.Instance.Tags.Add(new DigitalOutput
            {
                Name = "VALVE", Description = "Ventil ON/OFF", IOAddress = "ADDR016", InitialValue = false
            });

            ContextClass.Instance.SaveChanges();

            // --- Alarmi (samo nad AI tagovima) ---
            ContextClass.Instance.Alarms.Add(new Alarm
            {
                TagName = "FERM_TEMP", Direction = AlarmDirection.Above, LimitValue = 25,
                Message = "Visoka temperatura fermentora"
            });
            ContextClass.Instance.Alarms.Add(new Alarm
            {
                TagName = "FERM_TEMP", Direction = AlarmDirection.Below, LimitValue = 15,
                Message = "Niska temperatura fermentora"
            });
            ContextClass.Instance.Alarms.Add(new Alarm
            {
                TagName = "TANK_PRESSURE", Direction = AlarmDirection.Above, LimitValue = 2.5,
                Message = "Visok pritisak u tanku"
            });
            ContextClass.Instance.Alarms.Add(new Alarm
            {
                TagName = "LIQUID_LEVEL", Direction = AlarmDirection.Below, LimitValue = 10,
                Message = "Nizak nivo tecnosti"
            });

            ContextClass.Instance.SaveChanges();

            Logger.Log("Seed", "Demo konfiguracija (pivara) upisana u bazu.");
        }
    }
}
