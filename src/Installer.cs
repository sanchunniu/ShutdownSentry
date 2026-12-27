// ============================================================
//  关机守夜人 · 图形化安装 / 卸载程序
//  编译目标: .NET Framework 4.x (Windows 10 / 11 自带)
// ============================================================

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using ShutdownSentry;

#if UNINSTALLER_ONLY
[assembly: AssemblyTitle("关机守夜人 卸载程序")]
[assembly: AssemblyDescription("关机守夜人 · 独立卸载程序")]
#else
[assembly: AssemblyTitle("关机守夜人 安装程序")]
[assembly: AssemblyDescription("关机守夜人 · 独立安装程序")]
#endif
[assembly: AssemblyProduct("关机守夜人")]
[assembly: AssemblyCompany("三春牛-创客")]
[assembly: AssemblyVersion("2.6.0.0")]
[assembly: AssemblyFileVersion("2.6.0.0")]

namespace ShutdownSentrySetup
{
    internal static class Program
    {
        internal const string ProductName = "关机守夜人";
        internal const string ProductVersion = "2.6.0";
        internal const string TaskName = "ShutdownSentry";
        internal const string AppExeName = "ShutdownSentry.exe";
        internal const string SettingsExeName = "ShutdownSentrySettings.exe";
        internal const string UninstallRegPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\ShutdownSentry";
        internal const string RegRunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

#if UNINSTALLER_ONLY
        private const string InstanceMutexName = "ShutdownSentry.Uninstaller";
#else
        private const string InstanceMutexName = "ShutdownSentry.Setup";
#endif

        [STAThread]
        public static int Main(string[] args)
        {
            using (SingleInstanceGuard instance = SingleInstanceGuard.TryAcquire(InstanceMutexName))
            {
                if (instance == null) return 0;
                return Run(args);
            }
        }

        private static int Run(string[] args)
        {
            bool silent = HasArg(args, "/silent") || HasArg(args, "-silent") || HasArg(args, "/s");
            bool uninstall = false;
#if UNINSTALLER_ONLY
            uninstall = true;
#else
            // 安装程序只负责安装；卸载由独立的卸载程序完成。
            if (HasArg(args, "/uninstall") || HasArg(args, "-uninstall") || HasArg(args, "/u"))
            {
                if (!silent)
                    MessageBox.Show("此程序仅用于安装。\n\n如需卸载，请运行「关机守夜人卸载程序」（ShutdownSentry-Uninstaller.exe）。",
                        ProductName, MessageBoxButton.OK, MessageBoxImage.Information);
                return 2;
            }
#endif
            bool noAutoStart = HasArg(args, "/noautostart") || HasArg(args, "-noautostart");
            bool noLog = HasArg(args, "/nolog") || HasArg(args, "-nolog");
            string dirArg = GetDirArg(args);
            string screenshot = GetArgValue(args, "/screenshot", "-screenshot");
            bool screenshotInstall = HasArg(args, "/screenshot-install") || HasArg(args, "-screenshot-install");

            if (!string.IsNullOrEmpty(screenshot))
            {
                try
                {
                    Application previewApp = new Application();
                    SetupWindow preview = new SetupWindow(previewApp, uninstall);
                    preview.Window.Show();
                    preview.Window.UpdateLayout();
                    if (screenshotInstall) preview.PrepareScreenshot();
                    else preview.ShowDonePreview();
                    preview.Window.UpdateLayout();
                    preview.SaveScreenshot(screenshot);
                    preview.Window.Close();
                    return 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("生成安装界面截图失败：\n\n" + ex.Message, ProductName,
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return 1;
                }
            }

            if (silent) return RunSilent(uninstall, dirArg, !noAutoStart, !noLog);

            try
            {
                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                SetupWindow window = new SetupWindow(app, uninstall);
                app.Run(window.Window);
                return 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show((uninstall ? "卸载程序启动失败：" : "安装程序启动失败：") + "\n\n" + ex.Message, ProductName,
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return 1;
            }
        }

        private static bool HasArg(string[] args, string value)
        {
            foreach (string a in args)
            {
                if (string.Equals(a.Trim(), value, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private static string GetDirArg(string[] args)
        {
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].Trim();
                string[] prefixes = { "/dir=", "-dir=", "/d=", "-d=" };
                foreach (string p in prefixes)
                {
                    if (a.StartsWith(p, StringComparison.OrdinalIgnoreCase))
                        return a.Substring(p.Length).Trim().Trim('"');
                }
                if ((string.Equals(a, "/dir", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(a, "-dir", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(a, "/d", StringComparison.OrdinalIgnoreCase)) && i + 1 < args.Length)
                {
                    return args[i + 1].Trim().Trim('"');
                }
            }
            return null;
        }

        private static string GetArgValue(string[] args, string prefix, string shortPrefix)
        {
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].Trim();
                if (a.StartsWith(prefix + "=", StringComparison.OrdinalIgnoreCase))
                    return a.Substring(prefix.Length + 1).Trim().Trim('"');
                if (a.StartsWith(shortPrefix + "=", StringComparison.OrdinalIgnoreCase))
                    return a.Substring(shortPrefix.Length + 1).Trim().Trim('"');
                if ((string.Equals(a, prefix, StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(a, shortPrefix, StringComparison.OrdinalIgnoreCase)) && i + 1 < args.Length)
                    return args[i + 1].Trim().Trim('"');
            }
            return null;
        }

        private static int RunSilent(bool uninstall, string dirArg, bool autoStart, bool logEnabled)
        {
            StringBuilder log = new StringBuilder();
            log.AppendLine("[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] 静默模式: " + (uninstall ? "卸载" : "安装"));
            try
            {
                if (uninstall)
                {
                    InstalledInfo info = InstallerEngine.GetInstalled();
                    string dir = dirArg;
                    if (string.IsNullOrEmpty(dir) && info != null) dir = info.InstallLocation;
                    if (string.IsNullOrEmpty(dir))
                    {
                        log.AppendLine("未检测到安装记录，无需卸载。");
                        WriteSilentLog(log);
                        return 0;
                    }
                    log.AppendLine("目标目录: " + dir);
                    UninstallResult r = InstallerEngine.Uninstall(dir);
                    log.AppendLine(r.Message);
                    if (r.NeedsCleanup)
                    {
                        InstallerEngine.ScheduleSelfCleanup(r.CleanupExe, r.CleanupDir);
                        log.AppendLine("已安排清理: " + r.CleanupExe);
                    }
                    WriteSilentLog(log);
                    return r.Ok ? 0 : 1;
                }
                else
                {
                    string target = dirArg;
                    if (string.IsNullOrEmpty(target))
                        target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "ShutdownSentry");
                    string canonical, error;
                    if (!InstallerEngine.ValidateInstallPath(target, out canonical, out error))
                    {
                        log.AppendLine("路径无效: " + error);
                        WriteSilentLog(log);
                        return 2;
                    }
                    log.AppendLine("目标目录: " + canonical);
                    log.AppendLine("开机自动检测: " + (autoStart ? "开启（创建登录任务）" : "未开启（/noautostart）"));
                    log.AppendLine("软件日志: " + (logEnabled ? "开启（保留最近 30 天）" : "关闭"));
                    InstallResult r = InstallerEngine.Install(canonical, autoStart, logEnabled);
                    log.AppendLine(r.Message);
                    WriteSilentLog(log);
                    return r.Ok ? 0 : 1;
                }
            }
            catch (Exception ex)
            {
                log.AppendLine("异常: " + ex);
                WriteSilentLog(log);
                return 1;
            }
        }

        private static void WriteSilentLog(StringBuilder log)
        {
            try
            {
                string path = Path.Combine(Path.GetTempPath(), "ShutdownSentry-Setup.log");
                File.AppendAllText(path, log.ToString(), new UTF8Encoding(true));
            }
            catch { }
        }

        internal static string LoadResource(string name)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(name))
            {
                if (s == null) throw new InvalidOperationException("缺少内置资源: " + name);
                using (StreamReader reader = new StreamReader(s, Encoding.UTF8, true))
                    return reader.ReadToEnd();
            }
        }

        internal static byte[] LoadBytes(string name)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(name))
            {
                if (s == null) throw new InvalidOperationException("缺少内置资源: " + name);
                using (MemoryStream memory = new MemoryStream())
                {
                    byte[] buffer = new byte[81920];
                    int read;
                    while ((read = s.Read(buffer, 0, buffer.Length)) > 0)
                        memory.Write(buffer, 0, read);
                    return memory.ToArray();
                }
            }
        }
    }

    internal sealed class InstalledInfo
    {
        public string InstallLocation;
        public string DisplayVersion;
    }

    internal sealed class InstallResult
    {
        public bool Ok;
        public string Message;
        public string Dir;
    }

    internal sealed class UninstallResult
    {
        public bool Ok;
        public string Message;
        public bool NeedsCleanup;
        public string CleanupExe;
        public string CleanupDir;
    }

    internal static class InstallerEngine
    {
        private const string ProductName = "关机守夜人";
        private const string ProductVersion = "2.6.0";
        private const string TaskName = "ShutdownSentry";
        private const string DataFolderName = "ShutdownSentry";
        private const string StartMenuFolderName = "关机守夜人";
        private const string StartMenuLinkName = "关机守夜人设置.lnk";

        // ---- 旧品牌（2.0 及更早版本）遗留标识：仅用于升级迁移与卸载兜底 ----
        internal const string LegacyTaskName = "AbnormalShutdownAlert";
        private const string LegacyUninstallRegPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\AbnormalShutdownAlert";
        private const string LegacyDataFolderName = "AbnormalShutdownAlert";
        private const string LegacyStartMenuFolderName = "异常关机提醒";
        private const string LegacyRunValue = "AbnormalShutdownAlert";

        internal static string DefaultInstallDir
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "ShutdownSentry");
            }
        }

        internal static string DataDir
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), DataFolderName);
            }
        }

        internal static string DataConfigFile
        {
            get { return Path.Combine(DataDir, "settings.ini"); }
        }

        internal static string DataBackgroundsDir
        {
            get { return Path.Combine(DataDir, "backgrounds"); }
        }

        internal static string LegacyDataDir
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), LegacyDataFolderName);
            }
        }

        private static string LegacyDefaultInstallDir
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "AbnormalShutdownAlert");
            }
        }

        // ---------------- path validation ----------------

        internal static bool ValidateInstallPath(string input, out string canonical, out string error)
        {
            canonical = null;
            error = null;
            if (string.IsNullOrWhiteSpace(input))
            {
                error = "请输入安装路径。";
                return false;
            }

            string full;
            try
            {
                full = Path.GetFullPath(input.Trim().Trim('"'));
            }
            catch
            {
                error = "安装路径格式不正确，请重新选择。";
                return false;
            }

            if (full.Length > 190)
            {
                error = "安装路径过长，请换一个更短的路径。";
                return false;
            }

            string root = Path.GetPathRoot(full);
            if (!string.IsNullOrEmpty(root) &&
                string.Equals(full.TrimEnd('\\'), root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            {
                error = "不能直接安装到磁盘根目录，请使用子文件夹。";
                return false;
            }

            canonical = full.TrimEnd('\\');

            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows).TrimEnd('\\');
            if (!string.IsNullOrEmpty(windows) &&
                (string.Equals(canonical, windows, StringComparison.OrdinalIgnoreCase) ||
                 canonical.StartsWith(windows + "\\", StringComparison.OrdinalIgnoreCase)))
            {
                error = "不能安装到 Windows 系统目录。";
                return false;
            }

            return true;
        }

        // ---------------- registry ----------------

        internal static InstalledInfo GetInstalled()
        {
            return ReadInstalledEntry(Program.UninstallRegPath, true);
        }

        /// <summary>检测旧品牌版本的部署登记；没有登记时回退检查旧默认目录。</summary>
        internal static InstalledInfo GetLegacyInstalled()
        {
            InstalledInfo info = ReadInstalledEntry(LegacyUninstallRegPath, false);
            if (info != null) return info;
            try
            {
                string dir = LegacyDefaultInstallDir;
                if (File.Exists(Path.Combine(dir, "ShutdownAlert.exe")) ||
                    File.Exists(Path.Combine(dir, "ShutdownAlertSettings.exe")))
                {
                    info = new InstalledInfo();
                    info.InstallLocation = dir;
                    info.DisplayVersion = "";
                    return info;
                }
            }
            catch { }
            return null;
        }

        private static InstalledInfo ReadInstalledEntry(string regPath, bool fallbackVersion)
        {
            foreach (RegistryView view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try
                {
                    using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                    using (RegistryKey key = baseKey.OpenSubKey(regPath))
                    {
                        if (key == null) continue;
                        InstalledInfo info = new InstalledInfo();
                        info.InstallLocation = Convert.ToString(key.GetValue("InstallLocation", ""));
                        info.DisplayVersion = Convert.ToString(key.GetValue("DisplayVersion", fallbackVersion ? ProductVersion : ""));
                        if (!string.IsNullOrEmpty(info.InstallLocation)) return info;
                    }
                }
                catch { }
            }
            return null;
        }

        private static void WriteUninstallEntry(string dir)
        {
            string uninstaller = Path.Combine(dir, "Uninstall.exe");
            using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            using (RegistryKey key = baseKey.CreateSubKey(Program.UninstallRegPath))
            {
                key.SetValue("DisplayName", ProductName);
                key.SetValue("DisplayVersion", ProductVersion);
                key.SetValue("Publisher", "本地实用工具");
                key.SetValue("InstallLocation", dir);
                key.SetValue("DisplayIcon", uninstaller + ",0");
                key.SetValue("UninstallString", "\"" + uninstaller + "\" /uninstall");
                key.SetValue("QuietUninstallString", "\"" + uninstaller + "\" /uninstall /silent");
                key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
                key.SetValue("EstimatedSize", (int)Math.Max(1, GetKnownSize(dir) / 1024), RegistryValueKind.DWord);
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        private static void DeleteUninstallEntry()
        {
            DeleteRegistryKey(Program.UninstallRegPath);
            DeleteRegistryKey(LegacyUninstallRegPath);
        }

        private static void DeleteRegistryKey(string path)
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                {
                    baseKey.DeleteSubKeyTree(path, false);
                }
            }
            catch { }
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32))
                {
                    baseKey.DeleteSubKeyTree(path, false);
                }
            }
            catch { }
        }

        private static long GetKnownSize(string dir)
        {
            long total = 0;
            foreach (string name in KnownFileNames)
            {
                try
                {
                    string path = Path.Combine(dir, name);
                    if (File.Exists(path)) total += new FileInfo(path).Length;
                }
                catch { }
            }
            return total;
        }

        private static readonly string[] KnownFileNames =
        {
            "ShutdownSentry.exe", "ShutdownSentrySettings.exe", "Uninstall.exe",
            "ShutdownAlert.exe", "ShutdownAlertSettings.exe",
            "Check-Shutdown.ps1", "launch-hidden.vbs", "settings.ini",
            "log.txt", "debug.log", "debug.old.log", "last-alert.txt"
        };

        // ---------------- settings / data ----------------

        internal static string SettingsFilePath(string dir)
        {
            return DataConfigFile;
        }

        internal static void EnsureDataDirectory(bool logEnabled, bool autoStart)
        {
            Directory.CreateDirectory(DataDir);
            Directory.CreateDirectory(DataBackgroundsDir);
            GrantUsersModify(DataDir);
            GrantUsersModify(DataBackgroundsDir);

            if (!File.Exists(DataConfigFile))
            {
                WriteDefaultSettings(logEnabled, autoStart);
            }
            // 安装时的最终选择同样写入已有配置，避免任务已创建但程序仍按旧的关闭值跳过检测。
            ApplyAutoStartSetting(autoStart);
        }

        private static void ApplyAutoStartSetting(bool enabled)
        {
            try
            {
                if (!File.Exists(DataConfigFile)) return;
                string[] lines = File.ReadAllLines(DataConfigFile, Encoding.UTF8);
                bool replaced = false;
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].TrimStart().StartsWith("AutoStartEnabled=", StringComparison.OrdinalIgnoreCase))
                    {
                        lines[i] = "AutoStartEnabled=" + (enabled ? "1" : "0");
                        replaced = true;
                    }
                }
                if (!replaced)
                {
                    Array.Resize(ref lines, lines.Length + 1);
                    lines[lines.Length - 1] = "AutoStartEnabled=" + (enabled ? "1" : "0");
                }
                File.WriteAllLines(DataConfigFile, lines, new UTF8Encoding(false));
            }
            catch { }
        }

        /// <summary>安装界面上的「记录软件日志」是本次安装的最终选择：已有配置也要同步这一项。</summary>
        private static void ApplyLogSetting(bool logEnabled)
        {
            try
            {
                if (!File.Exists(DataConfigFile)) return;
                string[] lines = File.ReadAllLines(DataConfigFile, Encoding.UTF8);
                bool replaced = false;
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].TrimStart().StartsWith("LogEnabled=", StringComparison.OrdinalIgnoreCase))
                    {
                        lines[i] = "LogEnabled=" + (logEnabled ? "1" : "0");
                        replaced = true;
                    }
                }
                if (!replaced)
                {
                    Array.Resize(ref lines, lines.Length + 1);
                    lines[lines.Length - 1] = "LogEnabled=" + (logEnabled ? "1" : "0");
                }
                File.WriteAllLines(DataConfigFile, lines, new UTF8Encoding(false));
            }
            catch { }
        }

        internal static void WriteDefaultSettings(bool logEnabled, bool autoStart)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("[ShutdownSentry]");
            sb.AppendLine("ConfigVersion=4");
            sb.AppendLine("Mode=Fullscreen");
            sb.AppendLine("Style=Normal");
            sb.AppendLine("MessageIndex=0");
            sb.AppendLine("UseCustomMessage=0");
            sb.AppendLine("CustomMessage=");
            sb.AppendLine("BackgroundMode=Color");
            sb.AppendLine("BackgroundColor=#0B1020");
            sb.AppendLine("BackgroundImage=");
            sb.AppendLine("OverlayOpacity=0.55");
            sb.AppendLine("LogEnabled=" + (logEnabled ? "1" : "0"));
            sb.AppendLine("SoundEnabled=1");
            sb.AppendLine("AutoStartEnabled=" + (autoStart ? "1" : "0"));
            sb.AppendLine("ThemeColor=#2563EB");
            sb.AppendLine("StartupDelaySeconds=0");
            File.WriteAllText(DataConfigFile, sb.ToString(), new UTF8Encoding(false));
        }

        internal static bool ReadLogEnabled(string dir)
        {
            string path = DataConfigFile;
            if (!File.Exists(path) && File.Exists(Path.Combine(LegacyDataDir, "settings.ini")))
            {
                path = Path.Combine(LegacyDataDir, "settings.ini");
            }
            if (!File.Exists(path) && !string.IsNullOrEmpty(dir))
            {
                // 兼容 1.x 安装在程序目录下的旧配置
                string legacy = Path.Combine(dir, "settings.ini");
                if (File.Exists(legacy)) path = legacy;
            }
            try
            {
                if (!File.Exists(path)) return true;
                foreach (string line in File.ReadAllLines(path))
                {
                    string text = line.Trim();
                    if (text.StartsWith("LogEnabled=", StringComparison.OrdinalIgnoreCase))
                    {
                        string value = text.Substring("LogEnabled=".Length).Trim();
                        return value != "0";
                    }
                }
            }
            catch { }
            return true;
        }

        internal static bool ReadAutoStartEnabled(string dir)
        {
            string path = DataConfigFile;
            if (!File.Exists(path) && File.Exists(Path.Combine(LegacyDataDir, "settings.ini")))
                path = Path.Combine(LegacyDataDir, "settings.ini");
            if (!File.Exists(path) && !string.IsNullOrEmpty(dir))
            {
                string legacy = Path.Combine(dir, "settings.ini");
                if (File.Exists(legacy)) path = legacy;
            }
            try
            {
                if (!File.Exists(path)) return true;
                foreach (string line in File.ReadAllLines(path))
                {
                    string text = line.Trim();
                    if (text.StartsWith("AutoStartEnabled=", StringComparison.OrdinalIgnoreCase))
                    {
                        string value = text.Substring("AutoStartEnabled=".Length).Trim();
                        return value != "0";
                    }
                }
            }
            catch { }
            return true;
        }

        private static void GrantUsersModify(string dir)
        {
            try
            {
                DirectorySecurity security = Directory.GetAccessControl(dir);
                SecurityIdentifier users = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);
                FileSystemAccessRule rule = new FileSystemAccessRule(
                    users, FileSystemRights.Modify,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                    PropagationFlags.None, AccessControlType.Allow);
                security.AddAccessRule(rule);
                Directory.SetAccessControl(dir, security);
            }
            catch { }
        }

        // ---------------- install ----------------

        internal static InstallResult Install(string dir, bool autoStart, bool logEnabled)
        {
            InstallResult result = new InstallResult();
            result.Dir = dir;
            InstalledInfo old = GetInstalled();
            InstalledInfo legacy = GetLegacyInstalled();
            bool legacyDataMigrated = false;

            try
            {
                Directory.CreateDirectory(dir);
                VerifyWritable(dir);

                // 旧品牌的数据（设置、背景图、日志、提醒记录）先迁移到新目录
                legacyDataMigrated = MigrateLegacyData();

                WriteResourceBinary("ShutdownSentry.exe", Path.Combine(dir, Program.AppExeName));
                WriteResourceBinary("ShutdownSentrySettings.exe", Path.Combine(dir, Program.SettingsExeName));
                CleanupLegacyPayload(dir);
                EnsureDataDirectory(logEnabled, autoStart);

                string uninstaller = Path.Combine(dir, "Uninstall.exe");
                WriteResourceBinary("Uninstaller.exe", uninstaller);

                if (autoStart)
                {
                    string taskError;
                    if (!ScheduledTask.Create(TaskName, Path.Combine(dir, Program.AppExeName), dir, out taskError))
                        throw new InvalidOperationException("创建开机启动任务失败：" + taskError);
                }
                else
                {
                    ScheduledTask.Delete(TaskName);
                }

                CreateStartMenuShortcut(dir);
                WriteUninstallEntry(dir);

                // 旧版本装在别的目录时，把旧目录里的已知文件清理掉
                if (old != null && !string.IsNullOrEmpty(old.InstallLocation) &&
                    !string.Equals(old.InstallLocation.TrimEnd('\\'), dir, StringComparison.OrdinalIgnoreCase))
                {
                    CleanupKnownFiles(old.InstallLocation);
                }

                if (legacy != null)
                {
                    RetireLegacyDeployment(legacy, dir, legacyDataMigrated);
                }

                result.Ok = true;
                bool effectiveLog = ReadLogEnabled(dir);
                result.Message = (autoStart
                    ? "安装成功：程序文件已写入，开机自动检测任务已创建。"
                    : "安装成功：程序文件已写入（未开启开机自动检测）。") +
                    (effectiveLog ? "软件日志已开启，自动保留最近 30 天。" : "软件日志已关闭。") +
                    (legacy != null ? "已从旧版升级，原有设置与日志已迁移。" : "");
            }
            catch (Exception ex)
            {
                result.Ok = false;
                result.Message = ex.Message;
            }
            return result;
        }

        private static void VerifyWritable(string dir)
        {
            string probe = Path.Combine(dir, ".shutdownsentry-write-test.tmp");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
        }

        private static bool IsSamePath(string a, string b)
        {
            try
            {
                return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        private static void WriteResourceBinary(string resourceName, string targetPath)
        {
            byte[] bytes = Program.LoadBytes(resourceName);
            File.WriteAllBytes(targetPath, bytes);
        }

        private static void CleanupLegacyPayload(string dir)
        {
            string[] legacy =
            {
                "Check-Shutdown.ps1", "launch-hidden.vbs",
                "ShutdownAlert.exe", "ShutdownAlertSettings.exe"
            };
            foreach (string name in legacy)
            {
                try
                {
                    string path = Path.Combine(dir, name);
                    if (File.Exists(path)) File.Delete(path);
                }
                catch { }
            }
        }

        private static void CreateStartMenuShortcut(string dir)
        {
            try
            {
                string programs = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu);
                string folder = Path.Combine(programs, "Programs", StartMenuFolderName);
                Directory.CreateDirectory(folder);
                string link = Path.Combine(folder, StartMenuLinkName);
                string target = Path.Combine(dir, Program.SettingsExeName);
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;
                dynamic shell = Activator.CreateInstance(shellType);
                dynamic shortcut = shell.CreateShortcut(link);
                shortcut.TargetPath = target;
                shortcut.WorkingDirectory = dir;
                shortcut.Description = "关机守夜人设置";
                shortcut.IconLocation = target + ",0";
                shortcut.Save();
            }
            catch { }
        }

        private static void DeleteStartMenuShortcut()
        {
            try
            {
                string programs = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu);
                string folder = Path.Combine(programs, "Programs", StartMenuFolderName);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
            catch { }
        }

        private static void DeleteDataDirectory()
        {
            try
            {
                if (Directory.Exists(DataDir)) Directory.Delete(DataDir, true);
            }
            catch { }
        }

        private static void DeleteLegacyDataDirectory()
        {
            try
            {
                if (!IsSamePath(LegacyDataDir, DataDir) && Directory.Exists(LegacyDataDir))
                    Directory.Delete(LegacyDataDir, true);
            }
            catch { }
        }

        private static void DeleteLegacyStartMenuFolder()
        {
            try
            {
                string programs = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu);
                string folder = Path.Combine(programs, "Programs", LegacyStartMenuFolderName);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
            catch { }
        }

        private static void DeleteLegacyRunValue()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(Program.RegRunKey, true))
                {
                    if (key != null) key.DeleteValue(LegacyRunValue, false);
                }
            }
            catch { }
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(Program.RegRunKey, true))
                {
                    if (key != null) key.DeleteValue(LegacyRunValue, false);
                }
            }
            catch { }
        }

        // ---------------- legacy migration ----------------

        /// <summary>
        /// 把旧品牌目录里的设置、日志、提醒记录与背景图复制到新数据目录。
        /// 返回 false 时调用方不得删除旧数据目录，避免用户数据丢失。
        /// </summary>
        private static bool MigrateLegacyData()
        {
            try
            {
                if (!Directory.Exists(LegacyDataDir) || IsSamePath(LegacyDataDir, DataDir)) return true;

                Directory.CreateDirectory(DataDir);
                Directory.CreateDirectory(DataBackgroundsDir);

                string legacyConfig = Path.Combine(LegacyDataDir, "settings.ini");
                if (File.Exists(legacyConfig) && !File.Exists(DataConfigFile))
                {
                    string text = File.ReadAllText(legacyConfig, Encoding.UTF8);
                    text = text.Replace("[ShutdownAlert]", "[ShutdownSentry]");
                    string legacyRoot = LegacyDataDir.TrimEnd('\\');
                    text = Regex.Replace(text, Regex.Escape(legacyRoot), new MatchEvaluator(delegate { return DataDir; }), RegexOptions.IgnoreCase);
                    File.WriteAllText(DataConfigFile, text, new UTF8Encoding(false));
                }

                foreach (string src in Directory.GetFiles(LegacyDataDir, "*", SearchOption.TopDirectoryOnly))
                {
                    string name = Path.GetFileName(src);
                    if (string.Equals(name, "settings.ini", StringComparison.OrdinalIgnoreCase)) continue;
                    string dst = Path.Combine(DataDir, name);
                    if (!File.Exists(dst)) File.Copy(src, dst, false);
                }

                string legacyBackgrounds = Path.Combine(LegacyDataDir, "backgrounds");
                if (Directory.Exists(legacyBackgrounds))
                {
                    foreach (string src in Directory.GetFiles(legacyBackgrounds, "*", SearchOption.AllDirectories))
                    {
                        string rel = src.Substring(legacyBackgrounds.Length).TrimStart('\\');
                        string dst = Path.Combine(DataBackgroundsDir, rel);
                        Directory.CreateDirectory(Path.GetDirectoryName(dst));
                        if (!File.Exists(dst)) File.Copy(src, dst, false);
                    }
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>新版本写入完成后，移除旧品牌的任务、登记项、快捷方式、旧程序与旧数据目录。</summary>
        private static void RetireLegacyDeployment(InstalledInfo legacy, string newDir, bool dataMigrated)
        {
            try { ScheduledTask.Delete(LegacyTaskName); } catch { }
            DeleteRegistryKey(LegacyUninstallRegPath);
            DeleteLegacyRunValue();
            DeleteLegacyStartMenuFolder();

            try
            {
                if (legacy != null && !string.IsNullOrEmpty(legacy.InstallLocation))
                {
                    string oldDir = legacy.InstallLocation.TrimEnd('\\');
                    if (!IsSamePath(oldDir, newDir)) CleanupKnownFiles(oldDir);
                }
            }
            catch { }

            if (dataMigrated) DeleteLegacyDataDirectory();
        }

        // ---------------- uninstall ----------------

        internal static UninstallResult Uninstall(string dir)
        {
            UninstallResult result = new UninstallResult();
            try
            {
                result.Ok = true;
                bool hadEntry = GetInstalled() != null;

                ScheduledTask.Delete(TaskName);
                ScheduledTask.Delete(LegacyTaskName);
                DeleteUninstallEntry();
                DeleteStartMenuShortcut();
                DeleteLegacyStartMenuFolder();
                DeleteDataDirectory();
                DeleteLegacyDataDirectory();
                DeleteLegacyRunValue();

                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                {
                    result.Message = hadEntry
                        ? "已清理系统登记项；安装目录此前已被删除。"
                        : "未检测到安装记录。";
                    return result;
                }

                string self = Assembly.GetExecutingAssembly().Location;
                string dirFull = Path.GetFullPath(dir).TrimEnd('\\');
                bool selfInside = IsInsideDirectory(self, dirFull);
                string uninstaller = Path.Combine(dir, "Uninstall.exe");

                foreach (string name in KnownFileNames)
                {
                    string path = Path.Combine(dir, name);
                    if (name.Equals("Uninstall.exe", StringComparison.OrdinalIgnoreCase) && selfInside) continue;
                    try { if (File.Exists(path)) File.Delete(path); } catch { }
                }

                if (selfInside)
                {
                    result.NeedsCleanup = true;
                    result.CleanupExe = Path.GetFullPath(self);
                    result.CleanupDir = dirFull;
                    result.Message = "卸载成功：计划任务与系统登记项已移除，程序文件会在窗口关闭后自动清理。";
                }
                else
                {
                    bool leftFiles = false;
                    try
                    {
                        if (Directory.Exists(dirFull))
                        {
                            string[] rest = Directory.GetFiles(dirFull);
                            string[] subs = Directory.GetDirectories(dirFull);
                            if (rest.Length == 0 && subs.Length == 0) Directory.Delete(dirFull, false);
                            else leftFiles = true;
                        }
                    }
                    catch { leftFiles = true; }

                    result.Message = leftFiles
                        ? "卸载成功：计划任务与系统登记项已移除。安装目录中还有其它文件，已为你保留。"
                        : "卸载成功：程序文件、计划任务与系统登记项均已移除。";
                }
                return result;
            }
            catch (Exception ex)
            {
                result.Ok = false;
                result.Message = ex.Message;
                return result;
            }
        }

        private static bool IsInsideDirectory(string file, string dir)
        {
            try
            {
                string full = Path.GetFullPath(file);
                return full.StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        private static void CleanupKnownFiles(string dir)
        {
            try
            {
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
                foreach (string name in KnownFileNames)
                {
                    string path = Path.Combine(dir, name);
                    try { if (File.Exists(path)) File.Delete(path); } catch { }
                }
                try
                {
                    if (Directory.GetFiles(dir).Length == 0 && Directory.GetDirectories(dir).Length == 0)
                        Directory.Delete(dir, false);
                }
                catch { }
            }
            catch { }
        }

        /// <summary>
        /// 卸载程序自身位于安装目录时无法立即删除，交给一个隐藏的批处理在进程退出后清理。
        /// </summary>
        internal static void ScheduleSelfCleanup(string exePath, string dir)
        {
            if (string.IsNullOrEmpty(exePath)) return;
            try
            {
                string bat = Path.Combine(Path.GetTempPath(),
                    "ShutdownSentryCleanup_" + Guid.NewGuid().ToString("N") + ".cmd");
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("@echo off");
                sb.AppendLine("setlocal enableextensions");
                sb.AppendLine("set /a n=0");
                sb.AppendLine(":wait");
                // 直接尝试删除自身 exe：运行中会失败，进程退出后即可成功
                sb.AppendLine("del /f /q \"" + exePath + "\" >nul 2>&1");
                sb.AppendLine("if not exist \"" + exePath + "\" goto cleanup");
                sb.AppendLine("set /a n+=1");
                sb.AppendLine("if %n% geq 60 goto cleanup");
                sb.AppendLine("ping -n 2 127.0.0.1 >nul");
                sb.AppendLine("goto wait");
                sb.AppendLine(":cleanup");
                if (!string.IsNullOrEmpty(dir))
                {
                    // 仅删除空目录；目录里有用户自己的文件就保留
                    sb.AppendLine("rmdir \"" + dir + "\" >nul 2>&1");
                }
                sb.AppendLine("(goto) 2>nul & del /f /q \"%~f0\"");
                File.WriteAllText(bat, sb.ToString(), Encoding.Default);

                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"" + bat + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(psi);
            }
            catch { }
        }
    }

    internal static class ScheduledTask
    {
        private const string TaskName = "ShutdownSentry";

        internal static bool Create(string name, string exePath, string workingDirectory, out string error)
        {
            error = null;
            string xml;
            try
            {
                xml = BuildTaskXml(name, exePath, workingDirectory);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }

            // 统一使用 schtasks + 1.2 版任务定义：Windows 7 / 10 / 11 通用，不依赖 COM 类型库
            try
            {
                string tmp = Path.Combine(Path.GetTempPath(),
                    "ShutdownSentryTask_" + Guid.NewGuid().ToString("N") + ".xml");
                File.WriteAllText(tmp, xml, Encoding.Unicode);
                int code;
                string output;
                RunTool("schtasks.exe", "/Create /TN \"" + FullName(name) + "\" /XML \"" + tmp + "\" /F", out code, out output);
                try { File.Delete(tmp); } catch { }
                if (code == 0 && Exists(name)) { error = null; return true; }
                error = (output ?? "").Trim();
                if (error.Length == 0) error = "计划任务未能创建";
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        internal static void Delete(string name)
        {
            try
            {
                int code;
                string output;
                RunTool("schtasks.exe", "/Delete /TN \"" + FullName(name) + "\" /F", out code, out output);
            }
            catch { }
        }

        internal static bool Exists(string name)
        {
            try
            {
                int code;
                string output;
                RunTool("schtasks.exe", "/Query /TN \"" + FullName(name) + "\"", out code, out output);
                return code == 0;
            }
            catch { }
            return false;
        }

        private static string FullName(string name)
        {
            return "\\" + name;
        }

        private static string BuildTaskXml(string name, string exePath, string workingDirectory)
        {
            // 不使用 WindowsIdentity（部分精简系统缺少该类型）；Win32 环境变量在 Win7 起全部可用
            string user = (Environment.UserDomainName ?? Environment.MachineName) + "\\" + Environment.UserName;
            string author = XmlEscape(user);
            string description = XmlEscape("关机守夜人：进入桌面后按设置检测连续异常关机，发现问题时弹窗提醒。");
            string command = XmlEscape(exePath);
            string workDir = XmlEscape(workingDirectory);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-16\"?>");
            sb.AppendLine("<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">");
            sb.AppendLine("  <RegistrationInfo>");
            sb.AppendLine("    <Description>" + description + "</Description>");
            sb.AppendLine("    <Author>" + author + "</Author>");
            sb.AppendLine("  </RegistrationInfo>");
            sb.AppendLine("  <Triggers>");
            sb.AppendLine("    <LogonTrigger>");
            sb.AppendLine("      <Enabled>true</Enabled>");
            sb.AppendLine("      <UserId>" + author + "</UserId>");
            sb.AppendLine("    </LogonTrigger>");
            sb.AppendLine("  </Triggers>");
            sb.AppendLine("  <Principals>");
            sb.AppendLine("    <Principal id=\"Author\">");
            sb.AppendLine("      <UserId>" + author + "</UserId>");
            sb.AppendLine("      <LogonType>InteractiveToken</LogonType>");
            sb.AppendLine("      <RunLevel>HighestAvailable</RunLevel>");
            sb.AppendLine("    </Principal>");
            sb.AppendLine("  </Principals>");
            sb.AppendLine("  <Settings>");
            sb.AppendLine("    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>");
            sb.AppendLine("    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>");
            sb.AppendLine("    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>");
            sb.AppendLine("    <AllowHardTerminate>true</AllowHardTerminate>");
            sb.AppendLine("    <StartWhenAvailable>true</StartWhenAvailable>");
            sb.AppendLine("    <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>");
            sb.AppendLine("    <IdleSettings>");
            sb.AppendLine("      <StopOnIdleEnd>false</StopOnIdleEnd>");
            sb.AppendLine("      <RestartOnIdle>false</RestartOnIdle>");
            sb.AppendLine("    </IdleSettings>");
            sb.AppendLine("    <AllowStartOnDemand>true</AllowStartOnDemand>");
            sb.AppendLine("    <Enabled>true</Enabled>");
            sb.AppendLine("    <Hidden>false</Hidden>");
            sb.AppendLine("    <RunOnlyIfIdle>false</RunOnlyIfIdle>");
            sb.AppendLine("    <WakeToRun>false</WakeToRun>");
            sb.AppendLine("    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>");
            sb.AppendLine("    <Priority>7</Priority>");
            sb.AppendLine("  </Settings>");
            sb.AppendLine("  <Actions Context=\"Author\">");
            sb.AppendLine("    <Exec>");
            sb.AppendLine("      <Command>" + command + "</Command>");
            sb.AppendLine("      <Arguments>--check</Arguments>");
            sb.AppendLine("      <WorkingDirectory>" + workDir + "</WorkingDirectory>");
            sb.AppendLine("    </Exec>");
            sb.AppendLine("  </Actions>");
            sb.AppendLine("</Task>");
            return sb.ToString();
        }

        private static string XmlEscape(string value)
        {
            if (value == null) return "";
            return value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")
                        .Replace("\"", "&quot;").Replace("'", "&apos;");
        }

        private static void RunTool(string file, string arguments, out int exitCode, out string output)
        {
            ProcessStartInfo psi = new ProcessStartInfo(file, arguments);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Encoding.Default;
            psi.StandardErrorEncoding = Encoding.Default;
            using (Process p = Process.Start(psi))
            {
                string stdout = p.StandardOutput.ReadToEnd();
                string stderr = p.StandardError.ReadToEnd();
                p.WaitForExit(15000);
                exitCode = p.HasExited ? p.ExitCode : -1;
                output = (stdout + " " + stderr).Trim();
            }
        }
    }

    internal enum StatusKind { Ready, Ok, Info, Warn, Error }

    internal sealed class SetupWindow
    {
        private readonly Application _app;
        private readonly Window _win;
        private readonly bool _uninstallMode;
        private readonly string _defaultDir;

        private TextBox _txtPath;
        private Button _btnInstall;
        private Button _btnUninstall;
        private Button _btnBrowse;
        private Button _btnDefault;
        private CheckBox _chkAuto;
        private CheckBox _chkLog;
        private Border _installedPanel;
        private Border _optionsCard;
        private Border _uninstallInfoPanel;
        private Border _overlay;
        private FrameworkElement _busyPanel;
        private FrameworkElement _confirmPanel;
        private FrameworkElement _donePanel;
        private TextBlock _txtHeaderTitle;
        private TextBlock _txtHeaderSub;
        private TextBlock _txtHint;
        private TextBlock _txtInstalledInfo;
        private TextBlock _statusText;
        private System.Windows.Shapes.Ellipse _statusDot;
        private TextBlock _txtBusyTitle;
        private TextBlock _txtBusySub;
        private TextBlock _txtConfirmPath;
        private TextBlock _txtDoneTitle;
        private TextBlock _txtDoneMsg;
        private Button _btnDoneOpen;
        private Button _btnDoneSettings;
        private Button _btnDoneClose;
        private Icon _icoInstall;
        private TextBlock _txtInstallBtn;
        private RotateTransform _ringRotate;

        private InstalledInfo _installed;
        private InstalledInfo _legacy;
        private bool _busy;
        private DateTime _busyShownUtc = DateTime.MinValue;
        private string _confirmDir;
        private string _openDir;
        private bool _needsCleanup;
        private string _cleanupExe;
        private string _cleanupDir;
        private string _settingsExe;

        internal Window Window { get { return _win; } }

        internal SetupWindow(Application app, bool uninstallMode)
        {
            _app = app;
            _uninstallMode = uninstallMode;
            _defaultDir = InstallerEngine.DefaultInstallDir;

            string xaml = Program.LoadResource("SetupUI.xaml");
            _win = (Window)XamlReader.Parse(xaml);
            _win.WindowStartupLocation = WindowStartupLocation.CenterScreen;

            SetWindowIcon();
            SetLogo();
            SetBanner();

            _txtPath = (TextBox)N("TxtPath");
            _btnInstall = (Button)N("BtnInstall");
            _btnUninstall = (Button)N("BtnUninstall");
            _btnBrowse = (Button)N("BtnBrowse");
            _btnDefault = (Button)N("BtnDefault");
            _installedPanel = (Border)N("InstalledPanel");
            _optionsCard = (Border)N("OptionsCard");
            _uninstallInfoPanel = (Border)N("UninstallInfoPanel");
            _overlay = (Border)N("Overlay");
            _busyPanel = (FrameworkElement)N("BusyPanel");
            _confirmPanel = (FrameworkElement)N("ConfirmPanel");
            _donePanel = (FrameworkElement)N("DonePanel");
            _txtHeaderTitle = (TextBlock)N("TxtHeaderTitle");
            _txtHeaderSub = (TextBlock)N("TxtHeaderSub");
            _txtHint = (TextBlock)N("TxtHint");
            _txtInstalledInfo = (TextBlock)N("TxtInstalledInfo");
            _statusText = (TextBlock)N("StatusText");
            _statusDot = (System.Windows.Shapes.Ellipse)N("StatusDot");
            _txtBusyTitle = (TextBlock)N("TxtBusyTitle");
            _txtBusySub = (TextBlock)N("TxtBusySub");
            _txtConfirmPath = (TextBlock)N("TxtConfirmPath");
            _txtDoneTitle = (TextBlock)N("TxtDoneTitle");
            _txtDoneMsg = (TextBlock)N("TxtDoneMsg");
            _btnDoneOpen = (Button)N("BtnDoneOpen");
            _btnDoneSettings = (Button)N("BtnDoneSettings");
            _btnDoneClose = (Button)N("BtnDoneClose");
            _icoInstall = (Icon)N("IcoInstall");
            _txtInstallBtn = (TextBlock)N("TxtInstallBtn");
            _ringRotate = (RotateTransform)N("RingRotate");

            WireEvents();
            _installed = InstallerEngine.GetInstalled();
            _legacy = InstallerEngine.GetLegacyInstalled();
            if (_uninstallMode && _installed == null && _legacy != null) _installed = _legacy;

            if (_uninstallMode) InitUninstallMode();
            else InitInstallMode();
        }

        private object N(string name)
        {
            object value = _win.FindName(name);
            if (value == null) throw new InvalidOperationException("界面元素缺失: " + name);
            return value;
        }

        private void SetWindowIcon()
        {
            try
            {
                using (System.Drawing.Icon ico = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location))
                {
                    if (ico != null)
                        _win.Icon = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                            ico.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                }
            }
            catch { }
        }

        private void SetLogo()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("SetupLogo.png"))
                {
                    if (s == null) return;
                    BitmapImage bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.StreamSource = s;
                    bmp.DecodePixelWidth = 162;
                    bmp.EndInit();
                    bmp.Freeze();
                    ((Image)N("ImgAppIcon")).Source = bmp;
                }
            }
            catch { }
        }

        private void SetBanner()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("SetupBanner.png"))
                {
                    if (s == null) return;
                    BitmapImage bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.StreamSource = s;
                    bmp.EndInit();
                    bmp.Freeze();
                    ((Image)N("ImgSetupBanner")).Source = bmp;
                }
            }
            catch { }
        }

        private void WireEvents()
        {
            ((Button)N("BtnClose")).Click += delegate
            {
                if (!_busy) _win.Close();
            };

            ((Border)N("HeaderPanel")).MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { _win.DragMove(); } catch { }
                }
            };

            _btnBrowse.Click += delegate
            {
                using (System.Windows.Forms.FolderBrowserDialog dialog = new System.Windows.Forms.FolderBrowserDialog())
                {
                    dialog.Description = "请选择安装位置";
                    dialog.ShowNewFolderButton = true;
                    string current = _txtPath.Text.Trim();
                    try
                    {
                        if (Directory.Exists(current)) dialog.SelectedPath = current;
                        else
                        {
                            string parent = Path.GetDirectoryName(current);
                            if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent)) dialog.SelectedPath = parent;
                        }
                    }
                    catch { }

                    if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        string chosen = dialog.SelectedPath.TrimEnd('\\');
                        if (!chosen.EndsWith("ShutdownSentry", StringComparison.OrdinalIgnoreCase))
                            chosen = Path.Combine(chosen, "ShutdownSentry");
                        _txtPath.Text = chosen;
                    }
                }
            };

            _btnDefault.Click += delegate
            {
                _txtPath.Text = _defaultDir;
            };

            _btnInstall.Click += delegate
            {
                if (_busy) return;
                if (_uninstallMode) ShowConfirmUninstall();
                else StartInstall();
            };

            _btnUninstall.Click += delegate
            {
                if (_busy) return;
                ShowConfirmUninstall();
            };

            ((Button)N("BtnConfirmCancel")).Click += delegate
            {
                HideOverlay();
            };

            ((Button)N("BtnConfirmUninstall")).Click += delegate
            {
                StartUninstall();
            };

            _btnDoneOpen.Click += delegate
            {
                try
                {
                    if (!string.IsNullOrEmpty(_openDir) && Directory.Exists(_openDir))
                        Process.Start("explorer.exe", "\"" + _openDir + "\"");
                }
                catch { }
            };

            _btnDoneSettings.Click += delegate
            {
                OpenSettings();
            };

            _btnDoneClose.Click += delegate
            {
                _win.Close();
            };

            _win.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Escape && !_busy)
                {
                    if (_overlay.Visibility == Visibility.Visible) HideOverlay();
                    else _win.Close();
                }
            };

            _win.Closing += delegate(object sender, CancelEventArgs e)
            {
                if (_busy)
                {
                    e.Cancel = true;
                    return;
                }
                if (_needsCleanup)
                {
                    InstallerEngine.ScheduleSelfCleanup(_cleanupExe, _cleanupDir);
                    _needsCleanup = false;
                }
            };
        }

        private void InitInstallMode()
        {
            _win.Title = "关机守夜人 · 安装程序";
            _btnUninstall.Visibility = Visibility.Collapsed;
            string path = _defaultDir;
            if (_installed != null && !string.IsNullOrEmpty(_installed.InstallLocation))
                path = _installed.InstallLocation;
            _txtPath.Text = path;

            if (_installed != null)
            {
                _installedPanel.Visibility = Visibility.Visible;
                _txtInstalledInfo.Text = "已安装 v" + _installed.DisplayVersion + "  ·  " +
                                         _installed.InstallLocation + "\n可直接覆盖安装，原有设置与日志会保留。";
                SetStatus("已检测到安装，可直接覆盖安装，设置会保留", StatusKind.Ok);
                _txtHint.Visibility = Visibility.Collapsed;
            }
            else if (_legacy != null && !string.IsNullOrEmpty(_legacy.InstallLocation))
            {
                _installedPanel.Visibility = Visibility.Visible;
                string oldVersion = string.IsNullOrEmpty(_legacy.DisplayVersion) ? "" : " v" + _legacy.DisplayVersion;
                _txtInstalledInfo.Text = "检测到旧版安装" + oldVersion + "  ·  " + _legacy.InstallLocation +
                                         "\n点击「一键安装」将升级为「关机守夜人」，并自动迁移原有设置与日志。";
                SetStatus("检测到旧版安装，可直接升级到「关机守夜人」", StatusKind.Info);
                _txtHint.Visibility = Visibility.Collapsed;
            }
            else
            {
                SetStatus("准备就绪，点击「一键安装」即可完成部署", StatusKind.Ready);
            }
        }

        private void InitUninstallMode()
        {
            _win.Title = "关机守夜人 · 卸载程序";
            _txtHeaderTitle.Text = "卸载 关机守夜人";
            _txtHeaderSub.Text = "卸载向导 · 移除程序文件、计划任务与运行数据";
            _txtHint.Visibility = Visibility.Collapsed;
            _installedPanel.Visibility = Visibility.Collapsed;
            _optionsCard.Visibility = Visibility.Collapsed;
            _uninstallInfoPanel.Visibility = Visibility.Visible;
            _btnBrowse.Visibility = Visibility.Collapsed;
            _btnDefault.Visibility = Visibility.Collapsed;
            _btnUninstall.Visibility = Visibility.Collapsed;
            _txtPath.IsReadOnly = true;

            _txtPath.Style = null;
            _txtPath.Background = new SolidColorBrush(Color.FromRgb(0xF8, 0xFA, 0xFC));
            _txtPath.BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0));

            _btnInstall.Style = (Style)_win.FindResource("DangerPrimaryButton");
            _icoInstall.Kind = IconKind.Trash;
            _txtInstallBtn.Text = "一键卸载";
            AutomationProperties.SetName(_btnInstall, "一键卸载");

            if (_installed != null && !string.IsNullOrEmpty(_installed.InstallLocation))
            {
                _txtPath.Text = _installed.InstallLocation;
                _confirmDir = _installed.InstallLocation;
                if (Directory.Exists(_installed.InstallLocation))
                    SetStatus("已检测到安装，确认后点击「一键卸载」", StatusKind.Info);
                else
                    SetStatus("安装目录已不存在，可直接卸载以清理系统登记项", StatusKind.Warn);
            }
            else
            {
                _txtPath.Text = _defaultDir;
                _btnInstall.IsEnabled = false;
                SetStatus("未检测到已安装的「关机守夜人」", StatusKind.Warn);
            }
        }

        // ---------------- actions ----------------

        private void StartInstall()
        {
            string canonical, error;
            if (!InstallerEngine.ValidateInstallPath(_txtPath.Text, out canonical, out error))
            {
                SetStatus(error, StatusKind.Error);
                return;
            }

            _txtPath.Text = canonical;
            // 安装的默认结果必须是「装完即生效」：无论全新安装还是覆盖升级，都创建并启用开机自动检测。
            bool autoStart = true;
            bool logEnabled = true;
            string target = canonical;

            _busy = true;
            ShowBusy("正在安装...", autoStart ? "正在写入程序文件并创建开机自动检测任务" : "正在写入程序文件并保存运行选项");

            ThreadPool.QueueUserWorkItem(delegate
            {
                InstallResult result = InstallerEngine.Install(target, autoStart, logEnabled);
                _win.Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (result.Ok)
                    {
                        AfterBusyMinimum(delegate
                        {
                            _busy = false;
                            OnInstallSuccess(result, autoStart, logEnabled);
                        });
                    }
                    else
                    {
                        _busy = false;
                        FailAndReset("安装失败", result.Message);
                    }
                }));
            });
        }

        private void OnInstallSuccess(InstallResult result, bool autoStart, bool logEnabled)
        {
            _installed = InstallerEngine.GetInstalled();
            _openDir = result.Dir;
            SetStatus("安装完成，已写入系统。", StatusKind.Ok);

            string message = "已安装到：\n" + result.Dir + "\n\n" +
                "已自动开启开机检测，无需再手动设置；登录后自动检测连续异常关机，只有发现问题时才会提醒。\n" +
                "日志、主题色、延迟时间与提醒方式可在「设置」中调整。" +
                (_legacy != null ? "\n已从旧版升级，原有设置与日志已迁移。" : "");

            _settingsExe = Path.Combine(result.Dir, Program.SettingsExeName);
            ShowDone("安装完成", message, true, true);
        }

        private void ShowConfirmUninstall()
        {
            string error;
            string dir = ResolveUninstallDir(out error);
            if (dir == null)
            {
                SetStatus(error, StatusKind.Warn);
                return;
            }

            _confirmDir = dir;
            _txtConfirmPath.Text = "安装位置：" + dir;
            ShowPanel(_confirmPanel);
        }

        private string ResolveUninstallDir(out string error)
        {
            error = null;
            string dir = null;
            if (_installed != null && !string.IsNullOrEmpty(_installed.InstallLocation))
                dir = _installed.InstallLocation.TrimEnd('\\');
            else if (_legacy != null && !string.IsNullOrEmpty(_legacy.InstallLocation))
                dir = _legacy.InstallLocation.TrimEnd('\\');
            else
                dir = (_txtPath.Text ?? "").Trim().Trim('"').TrimEnd('\\');

            if (string.IsNullOrEmpty(dir))
            {
                error = "请先选择安装目录。";
                return null;
            }

            if (!Directory.Exists(dir))
            {
                if (_installed != null || _legacy != null)
                {
                    // 目录被手动删除时，仍允许清理计划任务与注册表
                    return dir;
                }
                error = "该目录不存在：" + dir;
                return null;
            }

            if (_installed == null &&
                !File.Exists(Path.Combine(dir, Program.AppExeName)) &&
                !File.Exists(Path.Combine(dir, "Uninstall.exe")))
            {
                error = "该目录不是本程序的安装目录，已取消卸载。";
                return null;
            }

            return dir;
        }

        private void StartUninstall()
        {
            string dir = _confirmDir;
            if (string.IsNullOrEmpty(dir)) return;

            _busy = true;
            ShowBusy("正在卸载...", "正在移除计划任务与系统登记项");

            ThreadPool.QueueUserWorkItem(delegate
            {
                UninstallResult result = InstallerEngine.Uninstall(dir);
                _win.Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (result.Ok)
                    {
                        AfterBusyMinimum(delegate
                        {
                            _busy = false;
                            OnUninstallSuccess(result);
                        });
                    }
                    else
                    {
                        _busy = false;
                        FailAndReset("卸载失败", result.Message);
                    }
                }));
            });
        }

        private void OnUninstallSuccess(UninstallResult result)
        {
            _installed = null;
            _needsCleanup = result.NeedsCleanup;
            _cleanupExe = result.CleanupExe;
            _cleanupDir = result.CleanupDir;
            SetStatus("卸载完成。", StatusKind.Ok);

            string message = result.Message;
            if (result.NeedsCleanup)
                message += "\n点击「完成」关闭窗口后，残留的卸载程序会自动清理。";

            ShowDone("卸载完成", message, false, false);
        }

        private void FailAndReset(string prefix, string message)
        {
            HideOverlay();
            SetStatus(prefix + "：" + message, StatusKind.Error);
            _btnInstall.IsEnabled = !_uninstallMode || _installed != null;
        }

        // ---------------- panels ----------------

        private void ShowBusy(string title, string subtitle)
        {
            _txtBusyTitle.Text = title;
            _txtBusySub.Text = subtitle;
            _busyShownUtc = DateTime.UtcNow;
            ShowPanel(_busyPanel);

            if (_ringRotate != null)
            {
                DoubleAnimation spin = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1.05));
                spin.RepeatBehavior = RepeatBehavior.Forever;
                _ringRotate.BeginAnimation(RotateTransform.AngleProperty, spin);
            }
        }

        /// <summary>让忙碌动画至少完整显示一小段，避免界面一闪而过。</summary>
        private void AfterBusyMinimum(Action action)
        {
            double elapsed = (DateTime.UtcNow - _busyShownUtc).TotalMilliseconds;
            int remaining = 900 - (int)elapsed;
            if (remaining <= 40)
            {
                action();
                return;
            }

            DispatcherTimer timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(remaining);
            timer.Tick += delegate
            {
                timer.Stop();
                action();
            };
            timer.Start();
        }

        private void ShowDone(string title, string message, bool canOpenFolder, bool canOpenSettings)
        {
            _txtDoneTitle.Text = title;
            _txtDoneMsg.Text = message;
            _btnDoneOpen.Visibility = canOpenFolder ? Visibility.Visible : Visibility.Collapsed;
            _btnDoneSettings.Visibility = canOpenSettings ? Visibility.Visible : Visibility.Collapsed;
            ShowPanel(_donePanel);
        }

        internal void ShowDonePreview()
        {
#if UNINSTALLER_ONLY
            _txtDoneTitle.Text = "卸载完成";
            _txtDoneMsg.Text = "卸载成功：程序文件、计划任务与系统登记项均已移除。";
            SetStatus("卸载完成。", StatusKind.Ok);
            _btnDoneOpen.Visibility = Visibility.Collapsed;
            _btnDoneSettings.Visibility = Visibility.Collapsed;
#else
            _openDir = InstallerEngine.DefaultInstallDir;
            _settingsExe = Path.Combine(_openDir, Program.SettingsExeName);
            _txtDoneTitle.Text = "安装完成";
            _txtDoneMsg.Text = "已安装到：\n" + _openDir + "\n\n" +
                "开机后将自动检测连续异常关机，只有检测到问题时才会弹窗提醒。\n" +
                "软件日志已开启，每次运行会自动清理 30 天前的记录。";
            _btnDoneOpen.Visibility = Visibility.Visible;
            _btnDoneSettings.Visibility = Visibility.Visible;
#endif
            _busyPanel.Visibility = Visibility.Collapsed;
            _confirmPanel.Visibility = Visibility.Collapsed;
            _donePanel.Visibility = Visibility.Visible;
            _overlay.Visibility = Visibility.Visible;
            _overlay.Opacity = 1;
            _donePanel.Opacity = 1;
            PrepareScreenshot();
        }

        internal void PrepareScreenshot()
        {
            FrameworkElement root = _win.FindName("RootCard") as FrameworkElement;
            if (root != null)
            {
                root.BeginAnimation(UIElement.OpacityProperty, null);
                root.Opacity = 1;
            }
            TranslateTransform transform = _win.FindName("CardTransform") as TranslateTransform;
            if (transform != null)
            {
                transform.BeginAnimation(TranslateTransform.YProperty, null);
                transform.Y = 0;
            }
        }

        internal void SaveScreenshot(string path)
        {
            _win.Dispatcher.Invoke(new Action(delegate { }), DispatcherPriority.ApplicationIdle);
            _win.UpdateLayout();
            int width = (int)Math.Ceiling(_win.ActualWidth);
            int height = (int)Math.Ceiling(_win.ActualHeight);
            if (width <= 0 || height <= 0)
                throw new InvalidOperationException("窗口尚未完成布局，无法截图");
            RenderTargetBitmap bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(_win);
            PngBitmapEncoder encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (FileStream stream = File.Create(path))
                encoder.Save(stream);
        }

        private void OpenSettings()
        {
            try
            {
                string exe = _settingsExe;
                if (string.IsNullOrEmpty(exe))
                {
                    InstalledInfo info = InstallerEngine.GetInstalled();
                    if (info != null && !string.IsNullOrEmpty(info.InstallLocation))
                        exe = Path.Combine(info.InstallLocation, Program.SettingsExeName);
                }

                if (!string.IsNullOrEmpty(exe) && File.Exists(exe))
                    Process.Start(exe);
            }
            catch { }
        }

        private void ShowPanel(FrameworkElement panel)
        {
            bool overlayWasVisible = _overlay.Visibility == Visibility.Visible;
            _busyPanel.Visibility = Visibility.Collapsed;
            _confirmPanel.Visibility = Visibility.Collapsed;
            _donePanel.Visibility = Visibility.Collapsed;
            panel.Visibility = Visibility.Visible;

            _overlay.Visibility = Visibility.Visible;
            if (!overlayWasVisible)
            {
                _overlay.Opacity = 0;
                DoubleAnimation fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160));
                _overlay.BeginAnimation(UIElement.OpacityProperty, fade);
            }

            panel.Opacity = 0;
            DoubleAnimation panelFade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180));
            panel.BeginAnimation(UIElement.OpacityProperty, panelFade);
        }

        private void HideOverlay()
        {
            _overlay.BeginAnimation(UIElement.OpacityProperty, null);
            _overlay.Opacity = 1;
            _overlay.Visibility = Visibility.Collapsed;
            if (_ringRotate != null) _ringRotate.BeginAnimation(RotateTransform.AngleProperty, null);
        }

        private void SetStatus(string text, StatusKind kind)
        {
            _statusText.Text = text;
            string color;
            switch (kind)
            {
                case StatusKind.Ok: color = "#16A34A"; break;
                case StatusKind.Info: color = "#3B82F6"; break;
                case StatusKind.Warn: color = "#F59E0B"; break;
                case StatusKind.Error: color = "#EF4444"; break;
                default: color = "#22C55E"; break;
            }
            _statusDot.Fill = (Brush)new BrushConverter().ConvertFromString(color);
        }
    }
}
