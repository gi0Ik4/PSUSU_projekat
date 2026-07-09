using System.ComponentModel.DataAnnotations.Schema;

namespace DataConcentrator
{
    /// <summary>Analogni izlaz (AO) - vrednost upisuje SCADA aplikacija preko WriteValue().</summary>
    public class AnalogOutput : Tag
    {
        private double value;

        public double LowLimit { get; set; }
        public double HighLimit { get; set; }
        public string Units { get; set; }

        /// <summary>Pocetna vrednost izlaza.</summary>
        public double InitialValue { get; set; }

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

        /// <summary>Upisuje vrednost u PLC simulator na adresi ovog taga.</summary>
        public void WriteValue(double newValue)
        {
            PLC.Instance.SetAnalogValue(IOAddress, newValue);
            Value = newValue;
            Logging.Logger.Log("WriteTag", Name + " = " + newValue);
        }
    }
}
