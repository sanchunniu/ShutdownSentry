using System;
using System.IO;
using System.Reflection;

namespace ShutdownSentry
{
    internal static class ConfigPaths
    {
        internal static string Root
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    AppInfo.ConfigFolderName);
            }
        }

        internal static string ConfigFile
        {
            get { return Path.Combine(Root, "settings.ini"); }
        }

        internal static string LogFile
        {
            get { return Path.Combine(Root, "log.txt"); }
        }

        internal static string LastAlertFile
        {
            get { return Path.Combine(Root, "last-alert.txt"); }
        }

        internal static string BackgroundsDir
        {
            get { return Path.Combine(Root, "backgrounds"); }
        }

        internal static string InstallDir
        {
            get
            {
                try
                {
                    string location = Assembly.GetExecutingAssembly().Location;
                    if (!string.IsNullOrEmpty(location))
                    {
                        return Path.GetDirectoryName(location);
                    }
                }
                catch
                {
                }
                return AppDomain.CurrentDomain.BaseDirectory;
            }
        }

        internal static void EnsureRoot()
        {
            Directory.CreateDirectory(Root);
            Directory.CreateDirectory(BackgroundsDir);
        }
    }
}
