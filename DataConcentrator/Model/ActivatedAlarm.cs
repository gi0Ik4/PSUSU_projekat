using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DataConcentrator
{
    /// <summary>
    /// Zapis o jednom aktiviranju alarma (treca EF tabela iz projektnog zadatka: "aktivirani alarmi").
    /// </summary>
    public class ActivatedAlarm
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public int AlarmId { get; set; }

        [ForeignKey("AlarmId")]
        public virtual Alarm Alarm { get; set; }

        public string TagName { get; set; }

        public string Message { get; set; }

        public DateTime Timestamp { get; set; }

        public double ValueAtTrigger { get; set; }

        public ActivatedAlarm() { }

        public ActivatedAlarm(Alarm alarm, double value)
        {
            AlarmId = alarm.Id;
            TagName = alarm.TagName;
            Message = alarm.Message;
            Timestamp = DateTime.Now;
            ValueAtTrigger = value;
        }
    }
}
