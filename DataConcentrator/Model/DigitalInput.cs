using System;
using System.ComponentModel.DataAnnotations.Schema;
using System.Threading;

namespace DataConcentrator
{
    /// <summary>Digitalni ulaz (DI). Skenira PLC simulator u posebnoj niti.</summary>
    public class DigitalInput : Tag
    {
        private bool value;
        private Thread scanThread;
        private volatile bool scanning;

        /// <summary>Vreme skeniranja u sekundama.</summary>
        public double ScanTime { get; set; }

        /// <summary>Da li je skeniranje ove ulazne velicine ukljuceno (on/off scan).</summary>
        public bool ScanEnabled { get; set; }

        [NotMapped]
        public bool Value
        {
            get { return value; }
            private set
            {
                this.value = value;
                OnPropertyChanged("Value");
            }
        }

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
                    bool newValue = PLC.Instance.GetAnalogValue(IOAddress) != 0;
                    if (newValue != Value)
                    {
                        Value = newValue;
                    }
                }

                Thread.Sleep((int)Math.Max(100, ScanTime * 1000));
            }
        }
    }
}
