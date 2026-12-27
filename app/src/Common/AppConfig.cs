using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace ShutdownSentry
{
    internal enum ReminderMode
    {
        Fullscreen = 0,
        Popup = 1
    }

    internal enum ReminderStyle
    {
        Gentle = 0,
        Normal = 1,
        Strict = 2
    }

    internal enum BackgroundMode
    {
        Color = 0,
        Image = 1
    }

    internal sealed class AppConfig
    {
        internal const int MaxCustomMessageLength = 200;

        public int ConfigVersion;
        public ReminderMode Mode;
        public ReminderStyle Style;
        public int MessageIndex;
        public bool UseCustomMessage;
        public string CustomMessage;
        public BackgroundMode BackgroundMode;
        public string BackgroundColor;
        public string BackgroundImage;
        public double OverlayOpacity;
        public bool LogEnabled;
        public bool SoundEnabled;
        public bool AutoStartEnabled;
        public string ThemeColor;
        public int StartupDelaySeconds;

        public AppConfig()
        {
            ConfigVersion = 4;
            Mode = ReminderMode.Fullscreen;
            Style = ReminderStyle.Normal;
            MessageIndex = 0;
            UseCustomMessage = false;
            CustomMessage = "";
            BackgroundMode = BackgroundMode.Color;
            BackgroundColor = "#0B1020";
            BackgroundImage = "";
            OverlayOpacity = 0.55;
            LogEnabled = true;
            SoundEnabled = true;
            AutoStartEnabled = true;
            ThemeColor = "#2563EB";
            StartupDelaySeconds = 0;
        }

        public AppConfig Clone()
        {
            AppConfig copy = new AppConfig();
            copy.ConfigVersion = ConfigVersion;
            copy.Mode = Mode;
            copy.Style = Style;
            copy.MessageIndex = MessageIndex;
            copy.UseCustomMessage = UseCustomMessage;
            copy.CustomMessage = CustomMessage;
            copy.BackgroundMode = BackgroundMode;
            copy.BackgroundColor = BackgroundColor;
            copy.BackgroundImage = BackgroundImage;
            copy.OverlayOpacity = OverlayOpacity;
            copy.LogEnabled = LogEnabled;
            copy.SoundEnabled = SoundEnabled;
            copy.AutoStartEnabled = AutoStartEnabled;
            copy.ThemeColor = ThemeColor;
            copy.StartupDelaySeconds = StartupDelaySeconds;
            return copy;
        }

        public void Normalize()
        {
            if (!Enum.IsDefined(typeof(ReminderMode), Mode))
            {
                Mode = ReminderMode.Fullscreen;
            }
            if (!Enum.IsDefined(typeof(ReminderStyle), Style))
            {
                Style = ReminderStyle.Normal;
            }
            if (!Enum.IsDefined(typeof(BackgroundMode), BackgroundMode))
            {
                BackgroundMode = BackgroundMode.Color;
            }

            if (MessageIndex < 0)
            {
                MessageIndex = 0;
            }
            if (MessageIndex > 3)
            {
                MessageIndex = 3;
            }
            if (CustomMessage == null)
            {
                CustomMessage = "";
            }
            CustomMessage = CustomMessage.Replace("\r\n", "\n").Replace('\r', '\n').Trim();
            if (CustomMessage.Length > MaxCustomMessageLength)
            {
                CustomMessage = CustomMessage.Substring(0, MaxCustomMessageLength);
            }
            if (string.IsNullOrWhiteSpace(CustomMessage))
            {
                UseCustomMessage = false;
            }

            System.Windows.Media.Color parsedColor;
            if (string.IsNullOrEmpty(BackgroundColor) ||
                !UiTheme.TryParseColor(BackgroundColor, out parsedColor))
            {
                BackgroundColor = "#0B1020";
            }
            if (BackgroundImage == null)
            {
                BackgroundImage = "";
            }
            if (double.IsNaN(OverlayOpacity) || double.IsInfinity(OverlayOpacity))
            {
                OverlayOpacity = 0.55;
            }
            if (OverlayOpacity < 0.35)
            {
                OverlayOpacity = 0.35;
            }
            if (OverlayOpacity > 0.85)
            {
                OverlayOpacity = 0.85;
            }
            if (string.IsNullOrEmpty(ThemeColor) || !UiTheme.TryParseColor(ThemeColor, out parsedColor))
            {
                ThemeColor = "#2563EB";
            }
            if (StartupDelaySeconds < 0)
            {
                StartupDelaySeconds = 0;
            }
            if (StartupDelaySeconds > 120)
            {
                StartupDelaySeconds = 120;
            }
            if (ConfigVersion < 4)
            {
                ConfigVersion = 4;
            }
        }

        public static AppConfig Load()
        {
            return Load(ConfigPaths.ConfigFile);
        }

        public static AppConfig Load(string path)
        {
            AppConfig config = new AppConfig();
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return config;
            }

            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#"))
                    {
                        continue;
                    }
                    if (line.StartsWith("[") && line.EndsWith("]"))
                    {
                        continue;
                    }
                    int equal = line.IndexOf('=');
                    if (equal <= 0)
                    {
                        continue;
                    }
                    string key = line.Substring(0, equal).Trim();
                    string value = line.Substring(equal + 1).Trim();
                    ApplyValue(config, key, value);
                }
            }
            catch
            {
                return new AppConfig();
            }

            config.Normalize();
            return config;
        }

        private static void ApplyValue(AppConfig config, string key, string value)
        {
            if (string.Equals(key, "ConfigVersion", StringComparison.OrdinalIgnoreCase))
            {
                int version;
                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out version))
                {
                    config.ConfigVersion = version;
                }
            }
            else if (string.Equals(key, "Mode", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(value, "Popup", StringComparison.OrdinalIgnoreCase))
                {
                    config.Mode = ReminderMode.Popup;
                }
                else if (string.Equals(value, "Fullscreen", StringComparison.OrdinalIgnoreCase))
                {
                    config.Mode = ReminderMode.Fullscreen;
                }
            }
            else if (string.Equals(key, "Style", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(value, "Gentle", StringComparison.OrdinalIgnoreCase))
                {
                    config.Style = ReminderStyle.Gentle;
                }
                else if (string.Equals(value, "Normal", StringComparison.OrdinalIgnoreCase))
                {
                    config.Style = ReminderStyle.Normal;
                }
                else if (string.Equals(value, "Strict", StringComparison.OrdinalIgnoreCase))
                {
                    config.Style = ReminderStyle.Strict;
                }
            }
            else if (string.Equals(key, "MessageIndex", StringComparison.OrdinalIgnoreCase))
            {
                int index;
                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out index))
                {
                    config.MessageIndex = index;
                }
            }
            else if (string.Equals(key, "UseCustomMessage", StringComparison.OrdinalIgnoreCase))
            {
                config.UseCustomMessage = ParseBool(value, config.UseCustomMessage);
            }
            else if (string.Equals(key, "CustomMessage", StringComparison.OrdinalIgnoreCase))
            {
                config.CustomMessage = UnescapeSettingValue(value);
            }
            else if (string.Equals(key, "BackgroundMode", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(value, "Image", StringComparison.OrdinalIgnoreCase))
                {
                    config.BackgroundMode = BackgroundMode.Image;
                }
                else if (string.Equals(value, "Color", StringComparison.OrdinalIgnoreCase))
                {
                    config.BackgroundMode = BackgroundMode.Color;
                }
            }
            else if (string.Equals(key, "BackgroundColor", StringComparison.OrdinalIgnoreCase))
            {
                config.BackgroundColor = value;
            }
            else if (string.Equals(key, "BackgroundImage", StringComparison.OrdinalIgnoreCase))
            {
                config.BackgroundImage = value;
            }
            else if (string.Equals(key, "OverlayOpacity", StringComparison.OrdinalIgnoreCase))
            {
                double opacity;
                if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out opacity) ||
                    double.TryParse(value, out opacity))
                {
                    config.OverlayOpacity = opacity;
                }
            }
            else if (string.Equals(key, "LogEnabled", StringComparison.OrdinalIgnoreCase))
            {
                config.LogEnabled = ParseBool(value, config.LogEnabled);
            }
            else if (string.Equals(key, "SoundEnabled", StringComparison.OrdinalIgnoreCase))
            {
                config.SoundEnabled = ParseBool(value, config.SoundEnabled);
            }
            else if (string.Equals(key, "AutoStartEnabled", StringComparison.OrdinalIgnoreCase))
            {
                config.AutoStartEnabled = ParseBool(value, config.AutoStartEnabled);
            }
            else if (string.Equals(key, "ThemeColor", StringComparison.OrdinalIgnoreCase))
            {
                config.ThemeColor = value;
            }
            else if (string.Equals(key, "StartupDelaySeconds", StringComparison.OrdinalIgnoreCase))
            {
                int delay;
                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out delay))
                {
                    config.StartupDelaySeconds = delay;
                }
            }
        }

        private static bool ParseBool(string value, bool fallback)
        {
            if (string.IsNullOrEmpty(value))
            {
                return fallback;
            }
            string text = value.Trim().ToLowerInvariant();
            if (text == "1" || text == "true" || text == "yes" || text == "on" || text == "是")
            {
                return true;
            }
            if (text == "0" || text == "false" || text == "no" || text == "off" || text == "否")
            {
                return false;
            }
            return fallback;
        }

        private static string EscapeSettingValue(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return "";
            }
            StringBuilder builder = new StringBuilder(text.Length + 8);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\\')
                {
                    builder.Append("\\\\");
                }
                else if (c == '\n')
                {
                    builder.Append("\\n");
                }
                else
                {
                    builder.Append(c);
                }
            }
            return builder.ToString();
        }

        private static string UnescapeSettingValue(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }
            StringBuilder builder = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == '\\' && i + 1 < value.Length)
                {
                    char next = value[i + 1];
                    if (next == 'n')
                    {
                        builder.Append('\n');
                        i++;
                        continue;
                    }
                    if (next == '\\')
                    {
                        builder.Append('\\');
                        i++;
                        continue;
                    }
                }
                builder.Append(c);
            }
            return builder.ToString();
        }

        public void Save()
        {
            Save(ConfigPaths.ConfigFile);
        }

        public void Save(string path)
        {
            Normalize();
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            StringBuilder builder = new StringBuilder();
            builder.AppendLine("[ShutdownSentry]");
            builder.AppendLine("ConfigVersion=" + ConfigVersion.ToString(CultureInfo.InvariantCulture));
            builder.AppendLine("Mode=" + Mode.ToString());
            builder.AppendLine("Style=" + Style.ToString());
            builder.AppendLine("MessageIndex=" + MessageIndex.ToString(CultureInfo.InvariantCulture));
            builder.AppendLine("UseCustomMessage=" + (UseCustomMessage ? "1" : "0"));
            builder.AppendLine("CustomMessage=" + EscapeSettingValue(CustomMessage));
            builder.AppendLine("BackgroundMode=" + BackgroundMode.ToString());
            builder.AppendLine("BackgroundColor=" + (BackgroundColor == null ? "#0B1020" : BackgroundColor));
            builder.AppendLine("BackgroundImage=" + (BackgroundImage == null ? "" : BackgroundImage));
            builder.AppendLine("OverlayOpacity=" + OverlayOpacity.ToString("0.##", CultureInfo.InvariantCulture));
            builder.AppendLine("LogEnabled=" + (LogEnabled ? "1" : "0"));
            builder.AppendLine("SoundEnabled=" + (SoundEnabled ? "1" : "0"));
            builder.AppendLine("AutoStartEnabled=" + (AutoStartEnabled ? "1" : "0"));
            builder.AppendLine("ThemeColor=" + (ThemeColor == null ? "#2563EB" : ThemeColor));
            builder.AppendLine("StartupDelaySeconds=" + StartupDelaySeconds.ToString(CultureInfo.InvariantCulture));

            string temp = path + ".tmp";
            File.WriteAllText(temp, builder.ToString(), new UTF8Encoding(false));
            try
            {
                if (File.Exists(path))
                {
                    File.Replace(temp, path, null);
                }
                else
                {
                    File.Move(temp, path);
                }
            }
            catch
            {
                File.Copy(temp, path, true);
                try
                {
                    File.Delete(temp);
                }
                catch
                {
                }
            }
        }
    }
}
