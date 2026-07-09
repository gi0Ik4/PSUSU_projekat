using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading;

namespace DataConcentrator
{
    /// <summary>
    /// Analogni ulaz (AI). Skenira PLC simulator u posebnoj niti (StartScan/StopScan),
    /// primenjuje deadband, i za svaku promenu proverava da li je vrednost u alarmnoj zoni
    /// (uz histerezis, da se spreci treperenje alarma).
    /// </summary>
    public class AnalogInput : Tag
    {
        private double value;
        private Thread scanThread;
        private volatile bool scanning;

        public AnalogInput()
        {
            Alarms = new List<Alarm>();
        }

        /// <summary>Vreme skeniranja u sekundama.</summary>
        public double ScanTime { get; set; }

        /// <summary>Da li je skeniranje ove ulazne velicine ukljuceno (on/off scan).</summary>
        public bool ScanEnabled { get; set; }

        public double LowLimit { get; set; }
        public double HighLimit { get; set; }
        public string Units { get; set; }

        /// <summary>Na koliku promenu vrednosti sistem reaguje.</summary>
        public double Deadband { get; set; }

        /// <summary>Koristi se pri gasenju vec aktivnog alarma, da se spreci treperenje.</summary>
        public double Hysteresis { get; set; }

        public virtual ICollection<Alarm> Alarms { get; set; }

        /// <summary>Trenutna vrednost - runtime podatak, ne perzistira se u bazi.</summary>
        [NotMapped]
        public double Value
        {
            get { return value; }
            private set
            {
                this.value = value;
                OnPropertyChanged("Value");
            }
        }

        /// <summary>Javlja se kada se neki alarm nad ovim tagom aktivira (nosi poruku alarma).</summary>
        public event Action<string> AlarmActivated;

        public void StartScan()
        {
            if (scanning) return;
            scanning = true;

            scanThread = new Thread(ScanLoop) { IsBackground = true };
            scanThread.Start();
        }

        public void StopScan()
        {
            scanning = false;
            scanThread?.Join(200);
        }

        private void ScanLoop()
        {
            while (scanning)
            {
                if (ScanEnabled)
                {
                    double newValue = PLC.Instance.GetAnalogValue(IOAddress);

                    if (Math.Abs(newValue - Value) >= Deadband || Deadband <= 0)
                    {
                        Value = newValue;
                        ValueHistory.Add(Name, newValue);
                        EvaluateAlarms(newValue);
                    }
                }

                Thread.Sleep((int)Math.Max(100, ScanTime * 1000));
            }
        }

        private void EvaluateAlarms(double currentValue)
        {
            // Vise AI tagova skenira paralelno (svaki u svojoj niti), a svi dele isti
            // ContextClass.Instance singleton - zato je pristup bazi ovde sinhronizovan.
            lock (ContextClass.DbLock)
            {
                var alarmsForTag = ContextClass.Instance.Alarms.Where(a => a.TagName == Name).ToList();

                foreach (var alarm in alarmsForTag)
                {
                    bool conditionActive = alarm.Direction == AlarmDirection.Above
                        ? (alarm.State == AlarmState.Inactive
                            ? currentValue > alarm.LimitValue
                            : currentValue > alarm.LimitValue - Hysteresis)
                        : (alarm.State == AlarmState.Inactive
                            ? currentValue < alarm.LimitValue
                            : currentValue < alarm.LimitValue + Hysteresis);

                    if (conditionActive && alarm.State == AlarmState.Inactive)
                    {
                        alarm.State = AlarmState.Active;

                        var activated = new ActivatedAlarm(alarm, currentValue);
                        ContextClass.Instance.ActivatedAlarms.Add(activated);
                        ContextClass.Instance.SaveChanges();

                        Logging.Logger.Log("AlarmRaised", alarm.TagName + ": " + alarm.Message + " (vrednost=" + currentValue + ")");
                        AlarmActivated?.Invoke(alarm.Message);
                    }
                    else if (!conditionActive && alarm.State != AlarmState.Inactive)
                    {
                        alarm.State = AlarmState.Inactive;
                        ContextClass.Instance.SaveChanges();
                        Logging.Logger.Log("AlarmCleared", alarm.TagName);
                    }
                }
            }
        }
    }
}
