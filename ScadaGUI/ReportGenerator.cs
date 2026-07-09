using System.Collections.Generic;
using System.Linq;
using DataConcentrator;
using ScadaGUI.Settings;

namespace ScadaGUI
{
    public static class ReportGenerator
    {
        public static List<string> Generate()
        {
            var lines = new List<string>();

            foreach (AnalogInput ai in ContextClass.Instance.AnalogInputs)
            {
                double mid = (ai.LowLimit + ai.HighLimit) / 2.0;
                double lower = mid - 5.0;
                double upper = mid + 5.0;

                var points = ValueHistory.GetForTag(ai.Name)
                    .Where(p => p.Item3 >= lower && p.Item3 <= upper)
                    .OrderBy(p => p.Item2);

                foreach (var p in points)
                {
                    lines.Add(string.Format("{0} | {1} | {2:0.##}", p.Item1, AppSettings.Instance.FormatLocal(p.Item2), p.Item3));
                }
            }

            return lines;
        }
    }
}
