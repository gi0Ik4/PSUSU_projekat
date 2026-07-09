using System;
using System.IO;

namespace DataConcentrator.Logging
{
    /// <summary>
    /// Staticki logger koji upisuje svaku akciju korisnika (dodavanje/izmena taga,
    /// acknowledge alarma, import/export, greske...) u system.log fajl sa vremenskim
    /// trenutkom u kome se dogadjaj desio.
    /// </summary>
    public static class Logger
    {
        private static readonly object SyncLock = new object();
        private const string LogFileName = "system.log";

        public static void Log(string action, string details)
        {
            try
            {
                lock (SyncLock)
                {
                    string line = string.Format("{0:yyyy-MM-dd HH:mm:ss} | {1} | {2}", DateTime.Now, action, details);
                    File.AppendAllText(LogFileName, line + Environment.NewLine);
                }
            }
            catch
            {
                // Logovanje ne sme da obori aplikaciju.
            }
        }

        public static void LogError(string context, Exception ex)
        {
            Log("ERROR", context + ": " + ex.Message);
        }
    }
}
