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
        private static readonly byte[] Utf8Bom = new byte[] { 0xEF, 0xBB, 0xBF };

        // 日志统一使用带 BOM 的 UTF-8，避免没有 BOM 的纯中文 UTF-8 被部分编辑器误判成 UTF-16。
        private static void EnsureLogHasBom()
        {
            string path = ConfigPaths.LogFile;
            if (!File.Exists(path))
            {
                File.WriteAllBytes(path, Utf8Bom);
                return;
            }
            if (new FileInfo(path).Length == 0)
            {
                File.WriteAllBytes(path, Utf8Bom);
                return;
            }

            byte[] existing = File.ReadAllBytes(path);
            if (existing.Length >= 3 &&
                existing[0] == 0xEF && existing[1] == 0xBB && existing[2] == 0xBF)
            {
                return;
            }
            // 如果旧日志是 UTF-16，先转成 UTF-8；无 BOM 的旧日志则保留原有 UTF-8 内容。
            byte[] payload = existing;
            if (existing.Length >= 2 &&
                existing[0] == 0xFF && existing[1] == 0xFE)
            {
                payload = Encoding.UTF8.GetBytes(Encoding.Unicode.GetString(existing, 2, existing.Length - 2));
            }
            else if (existing.Length >= 2 &&
                     existing[0] == 0xFE && existing[1] == 0xFF)
            {
                payload = Encoding.UTF8.GetBytes(Encoding.BigEndianUnicode.GetString(existing, 2, existing.Length - 2));
            }

            byte[] withBom = new byte[payload.Length + Utf8Bom.Length];
            Buffer.BlockCopy(Utf8Bom, 0, withBom, 0, Utf8Bom.Length);
            Buffer.BlockCopy(payload, 0, withBom, Utf8Bom.Length, payload.Length);
            File.WriteAllBytes(path, withBom);
        }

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
                EnsureLogHasBom();
                File.AppendAllText(ConfigPaths.LogFile, line, new UTF8Encoding(true));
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
                    File.WriteAllLines(temp, keep.ToArray(), new UTF8Encoding(true));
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
