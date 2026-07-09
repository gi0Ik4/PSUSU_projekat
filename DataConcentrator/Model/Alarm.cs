using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DataConcentrator
{
    /// <summary>
    /// Alarm definisan nad ulaznom analognom velicinom (AnalogInput tagom).
    /// </summary>
    public class Alarm : INotifyPropertyChanged
    {
        private AlarmState state = AlarmState.Inactive;

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        /// <summary>Naziv AnalogInput taga nad kojim je alarm definisan (FK).</summary>
        public string TagName { get; set; }

        [ForeignKey("TagName")]
        public virtual AnalogInput AnalogInput { get; set; }

        /// <summary>Granicna vrednost velicine.</summary>
        public double LimitValue { get; set; }

        /// <summary>Da li se alarm aktivira kada vrednost predje iznad ili ispod granice.</summary>
        public AlarmDirection Direction { get; set; }

        /// <summary>Poruka o alarmu.</summary>
        public string Message { get; set; }

        /// <summary>Trenutno stanje alarma.</summary>
        public AlarmState State
        {
            get { return state; }
            set
            {
                state = value;
                OnPropertyChanged("State");
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public void OnPropertyChanged(string property)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
        }
    }
}
