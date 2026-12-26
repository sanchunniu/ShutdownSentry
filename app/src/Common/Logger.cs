using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ShutdownSentry
{
    internal static class Logger
    {
        private static DateTime _lastPrune = DateTime.MinValue;

        internal static void Write(string message, bool enabled)
        {
            if (!enabled)
            {
                return;
            }
            try
            {
                ConfigPaths.EnsureRoot();
                string line = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "] " + message + "\r\n";
                File.AppendAllText(ConfigPaths.LogFile, line, new UTF8Encoding(false));
                PruneIfNeeded();
            }
            catch
            {
            }
        }

        internal static void WriteException(string context, Exception exception)
        {
            try
            {
                string path = Path.Combine(Path.GetTempPath(), "ShutdownSentry-error.log");
                string text = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "] " +
                    context + "\r\n" + exception + "\r\n\r\n";
                File.AppendAllText(path, text, new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        private static void PruneIfNeeded()
        {
            DateTime today = DateTime.Today;
            if (_lastPrune == today)
            {
                return;
            }
            _lastPrune = today;

            try
            {
                if (!File.Exists(ConfigPaths.LogFile))
                {
                    return;
                }
                DateTime cutoff = DateTime.Now.AddDays(-30);
                string[] lines = File.ReadAllLines(ConfigPaths.LogFile, Encoding.UTF8);
                List<string> keep = new List<string>();
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    DateTime timestamp;
                    if (line.Length >= 21 &&
                        line[0] == '[' &&
                        DateTime.TryParseExact(
                            line.Substring(1, 19),
                            "yyyy-MM-dd HH:mm:ss",
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out timestamp))
                    {
                        if (timestamp < cutoff)
                        {
                            continue;
                        }
                    }
                    keep.Add(line);
                }
                if (keep.Count != lines.Length)
                {
                    string temp = ConfigPaths.LogFile + ".tmp";
                    File.WriteAllLines(temp, keep.ToArray(), new UTF8Encoding(false));
                    try
                    {
                        File.Replace(temp, ConfigPaths.LogFile, null);
                    }
                    catch
                    {
                        File.Copy(temp, ConfigPaths.LogFile, true);
                        File.Delete(temp);
                    }
                }
            }
            catch
            {
            }
        }
    }

    internal static class LastAlertStore
    {
        internal static DateTime? Read()
        {
            try
            {
                if (!File.Exists(ConfigPaths.LastAlertFile))
                {
                    return null;
                }
                string text = File.ReadAllText(ConfigPaths.LastAlertFile, Encoding.UTF8).Trim();
                DateTime value;
                if (DateTime.TryParse(
                    text,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out value))
                {
                    return value;
                }
            }
            catch
            {
            }
            return null;
        }

        internal static void Write(DateTime value)
        {
            try
            {
                ConfigPaths.EnsureRoot();
                File.WriteAllText(
                    ConfigPaths.LastAlertFile,
                    value.ToString("o", CultureInfo.InvariantCulture),
                    new UTF8Encoding(false));
            }
            catch
            {
            }
        }
    }
}
