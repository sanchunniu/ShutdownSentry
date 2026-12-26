using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ShutdownSentry
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            bool show = false;
            bool preview = false;
            bool selfTest = false;
            string configPath = null;
            string screenshot = null;
            int count = 2;

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.Equals(arg, "--selftest", StringComparison.OrdinalIgnoreCase))
                {
                    selfTest = true;
                }
                else if (string.Equals(arg, "--show", StringComparison.OrdinalIgnoreCase))
                {
                    show = true;
                }
                else if (string.Equals(arg, "--preview", StringComparison.OrdinalIgnoreCase))
                {
                    preview = true;
                    show = true;
                }
                else if (string.Equals(arg, "--check", StringComparison.OrdinalIgnoreCase))
                {
                    show = false;
                }
                else if (string.Equals(arg, "--config", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 < args.Length)
                    {
                        configPath = args[i + 1];
                        i++;
                    }
                }
                else if (string.Equals(arg, "--screenshot", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 < args.Length)
                    {
                        screenshot = args[i + 1];
                        i++;
                    }
                }
                else if (arg.StartsWith("--screenshot=", StringComparison.OrdinalIgnoreCase))
                {
                    screenshot = arg.Substring("--screenshot=".Length);
                }
                else if (arg.StartsWith("--config=", StringComparison.OrdinalIgnoreCase))
                {
                    configPath = arg.Substring("--config=".Length);
                }
                else if (string.Equals(arg, "--count", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 < args.Length)
                    {
                        int parsed;
                        if (int.TryParse(args[i + 1], out parsed) && parsed > 0)
                        {
                            count = parsed;
                        }
                        i++;
                    }
                }
                else if (arg.StartsWith("--count=", StringComparison.OrdinalIgnoreCase))
                {
                    int parsed;
                    if (int.TryParse(arg.Substring("--count=".Length), out parsed) && parsed > 0)
                    {
                        count = parsed;
                    }
                }
            }

            if (selfTest)
            {
                return Detector.RunSelfTest() ? 0 : 1;
            }

            AppConfig config;
            try
            {
                config = string.IsNullOrEmpty(configPath) ? AppConfig.Load() : AppConfig.Load(configPath);
            }
            catch (Exception ex)
            {
                Logger.WriteException("读取设置失败", ex);
                config = new AppConfig();
            }

            if (!string.IsNullOrEmpty(screenshot))
            {
                return ShowReminder(config, count, null, true, screenshot);
            }

            if (show)
            {
                if (preview)
                {
                    return ShowReminder(config, count, null, true);
                }

                Mutex mutex;
                if (!TryAcquireReminderMutex(out mutex))
                {
                    return 0;
                }
                try
                {
                    return ShowReminder(config, count, null, false);
                }
                finally
                {
                    ReleaseMutex(mutex);
                }
            }

            return RunCheck(config);
        }

        private static int RunCheck(AppConfig config)
        {
            Mutex mutex;
            if (!TryAcquireReminderMutex(out mutex))
            {
                return 0;
            }

            try
            {
                if (!config.AutoStartEnabled)
                {
                    Logger.Write("设置中已关闭「开机自动检测」，跳过本次检查。", config.LogEnabled);
                    return 0;
                }

                int delay = Math.Max(0, Math.Min(120, config.StartupDelaySeconds));
                if (delay > 0)
                {
                    Logger.Write("按设置等待 " + delay.ToString(CultureInfo.InvariantCulture) + " 秒后开始检测。", config.LogEnabled);
                    Thread.Sleep(delay * 1000);
                }

                DetectionResult result;
                try
                {
                    result = Detector.Check();
                }
                catch (Exception ex)
                {
                    Logger.WriteException("读取系统日志失败", ex);
                    Logger.Write("读取系统日志失败：" + ex.Message, config.LogEnabled);
                    return 0;
                }

                Logger.Write("检查完成：" + result.Summary, config.LogEnabled);
                if (!result.ShouldAlert)
                {
                    return 0;
                }

                DateTime? last = LastAlertStore.Read();
                if (last.HasValue && result.NewestAbnormal.HasValue &&
                    result.NewestAbnormal.Value <= last.Value)
                {
                    Logger.Write("同一次异常关机已经提醒过，跳过。", config.LogEnabled);
                    return 0;
                }

                ShowReminder(config, result.Count, result.NewestAbnormal, false);
                if (result.NewestAbnormal.HasValue)
                {
                    LastAlertStore.Write(result.NewestAbnormal.Value);
                }
                Logger.Write("已显示" + ReminderCatalog.ModeName(config.Mode) + "。", config.LogEnabled);
                return 0;
            }
            finally
            {
                ReleaseMutex(mutex);
            }
        }

        private static int ShowReminder(AppConfig config, int count, DateTime? newest, bool preview, string screenshot = null)
        {
            if (count < 1)
            {
                count = 1;
            }

            try
            {
                if (config.SoundEnabled && !preview)
                {
                    try
                    {
                        System.Media.SystemSounds.Exclamation.Play();
                    }
                    catch
                    {
                    }
                }

                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                Window window;
                if (config.Mode == ReminderMode.Popup)
                {
                    ToastWindow toast = new ToastWindow(config, count, newest, preview);
                    window = toast.Window;
                }
                else
                {
                    ReminderWindow reminder = new ReminderWindow(config, count, newest, preview);
                    window = reminder.Window;
                }

                if (!string.IsNullOrEmpty(screenshot))
                {
                    SaveWindowScreenshot(window, screenshot);
                    return 0;
                }

                app.Run(window);
                return 0;
            }
            catch (Exception ex)
            {
                Logger.WriteException("显示提醒失败", ex);
                return 1;
            }
        }

        private static void SaveWindowScreenshot(Window window, string path)
        {
            window.Show();
            window.UpdateLayout();
            window.Dispatcher.Invoke(new Action(delegate { }), DispatcherPriority.ApplicationIdle);
            window.BeginAnimation(Window.OpacityProperty, null);
            window.Opacity = 1;

            TranslateTransform stage = window.FindName("StageTranslate") as TranslateTransform;
            if (stage != null)
            {
                stage.BeginAnimation(TranslateTransform.YProperty, null);
                stage.Y = 0;
            }
            FrameworkElement hero = window.FindName("HeroPanel") as FrameworkElement;
            if (hero != null)
            {
                hero.BeginAnimation(UIElement.OpacityProperty, null);
                hero.Opacity = 1;
            }
            FrameworkElement cards = window.FindName("CardsGrid") as FrameworkElement;
            if (cards != null)
            {
                cards.BeginAnimation(UIElement.OpacityProperty, null);
                cards.Opacity = 1;
            }
            Border card = window.FindName("Card") as Border;
            if (card != null)
            {
                ScaleTransform scale = card.RenderTransform as ScaleTransform;
                if (scale != null)
                {
                    scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                    scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                    scale.ScaleX = 1;
                    scale.ScaleY = 1;
                }
            }
            window.UpdateLayout();
            int width = (int)Math.Ceiling(window.ActualWidth);
            int height = (int)Math.Ceiling(window.ActualHeight);
            if (width <= 0 || height <= 0)
            {
                throw new InvalidOperationException("提醒窗口尚未完成布局，无法截图");
            }
            RenderTargetBitmap bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(window);
            PngBitmapEncoder encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (FileStream stream = File.Create(path))
            {
                encoder.Save(stream);
            }
            window.Close();
        }

        private static bool TryAcquireReminderMutex(out Mutex mutex)
        {
            mutex = null;
            try
            {
                bool created;
                Mutex candidate = new Mutex(true, "ShutdownSentry.Reminder", out created);
                if (!created)
                {
                    candidate.Dispose();
                    return false;
                }
                mutex = candidate;
                return true;
            }
            catch
            {
                return true;
            }
        }

        private static void ReleaseMutex(Mutex mutex)
        {
            if (mutex == null)
            {
                return;
            }
            try
            {
                mutex.ReleaseMutex();
            }
            catch
            {
            }
            try
            {
                mutex.Dispose();
            }
            catch
            {
            }
        }
    }
}
