using System.ComponentModel.DataAnnotations.Schema;

namespace DataConcentrator
{
    /// <summary>Digitalni izlaz (DO) - vrednost upisuje SCADA aplikacija preko WriteValue().</summary>
    public class DigitalOutput : Tag
    {
        private bool value;

        /// <summary>Pocetna vrednost izlaza.</summary>
        public bool InitialValue { get; set; }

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

        /// <summary>Upisuje vrednost u PLC simulator na adresi ovog taga.</summary>
        public void WriteValue(bool newValue)
        {
            PLC.Instance.SetDigitalValue(IOAddress, newValue ? 1 : 0);
            Value = newValue;
            Logging.Logger.Log("WriteTag", Name + " = " + newValue);
        }
    }
}
