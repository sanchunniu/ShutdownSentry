using System;
using System.Windows;

namespace ShutdownSentry
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            using (SingleInstanceGuard instance = SingleInstanceGuard.TryAcquire("ShutdownSentry.Settings"))
            {
                if (instance == null) return 0;
                return Run(args);
            }
        }

        private static int Run(string[] args)
        {
            string configPath = null;
            string screenshotPath = null;
            int section = 0;
            try
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string arg = args[i];
                    if (string.Equals(arg, "--config", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        configPath = args[i + 1];
                        i++;
                    }
                    else if (string.Equals(arg, "--screenshot", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        screenshotPath = args[i + 1];
                        i++;
                    }
                    else if (string.Equals(arg, "--section", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        int.TryParse(args[i + 1], out section);
                        i++;
                    }
                }

                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                SettingsWindow window = new SettingsWindow(configPath);

                if (!string.IsNullOrEmpty(screenshotPath))
                {
                    window.Window.Show();
                    window.Window.UpdateLayout();
                    window.SelectSection(section);
                    window.Window.UpdateLayout();
                    window.SaveScreenshot(screenshotPath);
                    window.Window.Close();
                    app.Shutdown();
                    return 0;
                }

                app.Run(window.Window);
                return 0;
            }
            catch (Exception ex)
            {
                Logger.WriteException("设置程序启动失败", ex);
                MessageBox.Show("设置程序启动失败：\n" + ex.Message,
                    "关机守夜人", MessageBoxButton.OK, MessageBoxImage.Error);
                return 1;
            }
        }
    }
}
