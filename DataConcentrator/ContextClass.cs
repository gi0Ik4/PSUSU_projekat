using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataConcentrator
{
    public class ContextClass : DbContext
    {
        //singleton pattern
        private static ContextClass instance;

        public static ContextClass Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = new ContextClass();
                }
                return instance;
            }
        }

        static ContextClass()
        {
            Database.SetInitializer(new CreateDatabaseIfNotExists<ContextClass>());
        }

        /// <summary>
        /// ContextClass.Instance je singleton koji dele sve niti (skeniranje po AI tagu
        /// radi u svojoj niti). EF6 DbContext/DbConnection NIJE thread-safe, pa se svaki
        /// pristup bazi (Add/Remove/SaveChanges/upit) mora sinhronizovati preko ovog lock-a,
        /// inace dolazi do "The connection was not closed" greske pri konkurentnom pristupu.
        /// </summary>
        public static readonly object DbLock = new object();

        public DbSet<Tag> Tags { get; set; }

        public DbSet<Alarm> Alarms { get; set; }

        public DbSet<ActivatedAlarm> ActivatedAlarms { get; set; }

        // Pomocni "pogledi" na konkretne podtipove (koriste se u MainWindow-u i pri skeniranju).
        public IEnumerable<AnalogInput> AnalogInputs => Tags.OfType<AnalogInput>();
        public IEnumerable<AnalogOutput> AnalogOutputs => Tags.OfType<AnalogOutput>();
        public IEnumerable<DigitalInput> DigitalInputs => Tags.OfType<DigitalInput>();
        public IEnumerable<DigitalOutput> DigitalOutputs => Tags.OfType<DigitalOutput>();

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            // Eksplicitna registracija izvedenih tipova (TPH - Table Per Hierarchy)
            // da bi EF6 znao za AnalogInput/AnalogOutput/DigitalInput/DigitalOutput
            // iako se sve nalaze u istoj DbSet<Tag> kolekciji.
            modelBuilder.Entity<AnalogInput>();
            modelBuilder.Entity<AnalogOutput>();
            modelBuilder.Entity<DigitalInput>();
            modelBuilder.Entity<DigitalOutput>();

            base.OnModelCreating(modelBuilder);
        }
    }
}
