using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace ShutdownSentry
{
    internal static class TaskHelper
    {
        internal static bool Exists()
        {
            try
            {
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = "schtasks.exe";
                info.Arguments = "/Query /TN \"\\" + AppInfo.TaskName + "\"";
                info.UseShellExecute = false;
                info.CreateNoWindow = true;
                using (Process process = Process.Start(info))
                {
                    if (process == null)
                    {
                        return false;
                    }
                    if (!process.WaitForExit(2500))
                    {
                        try
                        {
                            process.Kill();
                        }
                        catch
                        {
                        }
                        return false;
                    }
                    return process.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        internal static bool DataWritable()
        {
            try
            {
                ConfigPaths.EnsureRoot();
                string probe = Path.Combine(ConfigPaths.Root, ".write-test");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
        }

        internal static string ReminderExePath()
        {
            try
            {
                string dir = Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName);
                return Path.Combine(dir, AppInfo.AppExeName);
            }
            catch
            {
                return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AppInfo.AppExeName);
            }
        }

        /// <summary>Adds or removes the current user's logon task (no administrator rights required).</summary>
        internal static bool SetEnabled(bool enabled, out string error)
        {
            error = "";
            bool exists = Exists();
            if (!enabled)
            {
                if (!exists) return true;
            }
            else if (!exists)
            {
                string exe = ReminderExePath();
                if (!File.Exists(exe))
                {
                    error = "找不到提醒程序：" + exe;
                    return false;
                }
            }
            else
            {
                return true;
            }
            try
            {
                if (enabled)
                {
                    string exe = ReminderExePath();
                    string tmp = Path.Combine(Path.GetTempPath(),
                        "ShutdownSentryUserTask_" + Guid.NewGuid().ToString("N") + ".xml");
                    string xml;
                    try
                    {
                        File.WriteAllText(tmp, BuildUserTaskXml(exe), Encoding.Unicode);
                        xml = RunSchtasks("/Create /TN \"\\" + AppInfo.TaskName + "\" /XML \"" + tmp + "\" /F");
                    }
                    finally
                    {
                        try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                    }
                    if (!Exists())
                    {
                        // 老系统不支持 XML 创建时的后备方案
                        xml = RunSchtasks("/Create /F /TN \"\\" + AppInfo.TaskName + "\" /TR \"\\\"" + exe + "\\\" --check\" /SC ONLOGON /RL LIMITED");
                    }
                    if (!Exists())
                    {
                        error = string.IsNullOrEmpty(xml) ? "计划任务未能创建，请检查任务计划程序" : xml;
                        return false;
                    }
                    return true;
                }
                else
                {
                    RunSchtasks("/Delete /TN \"\\" + AppInfo.TaskName + "\" /F");
                    if (Exists())
                    {
                        error = "计划任务未能删除，请检查任务计划程序";
                        return false;
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static string RunSchtasks(string arguments)
        {
            ProcessStartInfo info = new ProcessStartInfo();
            info.FileName = "schtasks.exe";
            info.Arguments = arguments;
            info.UseShellExecute = false;
            info.CreateNoWindow = true;
            info.RedirectStandardOutput = true;
            info.RedirectStandardError = true;
            using (Process process = Process.Start(info))
            {
                if (process == null) return "无法启动计划任务工具";
                string output = process.StandardOutput.ReadToEnd();
                string err = process.StandardError.ReadToEnd();
                if (!process.WaitForExit(8000))
                {
                    try { process.Kill(); } catch { }
                    return "计划任务操作超时";
                }
                return (process.ExitCode == 0 ? "" : (err + " " + output).Trim());
            }
        }

        private static string BuildUserTaskXml(string exe)
        {
            string user = XmlEscape((Environment.UserDomainName ?? Environment.MachineName) + "\\" + Environment.UserName);
            string command = XmlEscape(exe);
            string dir = XmlEscape(Path.GetDirectoryName(exe));
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-16\"?>");
            sb.AppendLine("<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">");
            sb.AppendLine("  <RegistrationInfo>");
            sb.AppendLine("    <Description>关机守夜人：登录后检测连续异常关机</Description>");
            sb.AppendLine("    <Author>" + user + "</Author>");
            sb.AppendLine("  </RegistrationInfo>");
            sb.AppendLine("  <Triggers>");
            sb.AppendLine("    <LogonTrigger>");
            sb.AppendLine("      <Enabled>true</Enabled>");
            sb.AppendLine("      <UserId>" + user + "</UserId>");
            sb.AppendLine("    </LogonTrigger>");
            sb.AppendLine("  </Triggers>");
            sb.AppendLine("  <Principals>");
            sb.AppendLine("    <Principal id=\"Author\">");
            sb.AppendLine("      <UserId>" + user + "</UserId>");
            sb.AppendLine("      <LogonType>InteractiveToken</LogonType>");
            sb.AppendLine("      <RunLevel>LeastPrivilege</RunLevel>");
            sb.AppendLine("    </Principal>");
            sb.AppendLine("  </Principals>");
            sb.AppendLine("  <Settings>");
            sb.AppendLine("    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>");
            sb.AppendLine("    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>");
            sb.AppendLine("    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>");
            sb.AppendLine("    <AllowHardTerminate>true</AllowHardTerminate>");
            sb.AppendLine("    <StartWhenAvailable>true</StartWhenAvailable>");
            sb.AppendLine("    <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>");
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
            sb.AppendLine("      <WorkingDirectory>" + dir + "</WorkingDirectory>");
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
    }
}
