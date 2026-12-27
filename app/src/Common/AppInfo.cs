using System;
using System.Reflection;

[assembly: AssemblyTitle("关机守夜人")]
[assembly: AssemblyDescription("关机守夜人 · 异常关机提醒与设置")]
[assembly: AssemblyProduct("关机守夜人")]
[assembly: AssemblyCompany("三春牛-创客")]
[assembly: AssemblyVersion("2.6.0.0")]
[assembly: AssemblyFileVersion("2.6.0.0")]

namespace ShutdownSentry
{
    internal static class AppInfo
    {
        internal const string ProductName = "关机守夜人";
        internal const string ProductVersion = "2.6.0";
        internal const string Author = "三春牛-创客";
        internal const string ReleaseDate = "2026-12-27";
        internal const string GitHubUrl = "https://github.com/sanchunniu/ShutdownSentry";
        internal const string ConfigFolderName = "ShutdownSentry";
        internal const string AppExeName = "ShutdownSentry.exe";
        internal const string SettingsExeName = "ShutdownSentrySettings.exe";
        internal const string TaskName = "ShutdownSentry";
        internal const string RegRunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        internal const string RegRunValue = "ShutdownSentry";
    }
}
