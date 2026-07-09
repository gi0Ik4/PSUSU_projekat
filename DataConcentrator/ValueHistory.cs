using System;
using System.Collections.Generic;
using System.Linq;

namespace DataConcentrator
{
    /// <summary>
    /// Cuva istoriju ocitanih vrednosti AI tagova (u memoriji, dok aplikacija radi).
    /// Koristi je Report dugme u ScadaGUI-ju da pronadje vrednosti koje su bile u
    /// opsegu (High+Low)/2 +/- 5.
    /// </summary>
    public static class ValueHistory
    {
        private static readonly object SyncLock = new object();
        private static readonly List<Tuple<string, DateTime, double>> Points = new List<Tuple<string, DateTime, double>>();

        public static void Add(string tagName, double value)
        {
            lock (SyncLock)
            {
                Points.Add(Tuple.Create(tagName, DateTime.Now, value));
            }
        }

        public static List<Tuple<string, DateTime, double>> GetForTag(string tagName)
        {
            lock (SyncLock)
            {
                return Points.Where(p => p.Item1 == tagName).ToList();
            }
        }
    }
}
