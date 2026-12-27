using System;
using System.Globalization;

namespace ShutdownSentry
{
    internal sealed class StyleInfo
    {
        public ReminderStyle Style;
        public string Name;
        public string Kicker;
        public string Title;
        public string AccentHex;
        public string SoftHex;
        public string Description;
        public string[] Messages;

        public StyleInfo(ReminderStyle style, string name, string kicker, string title,
            string accentHex, string softHex, string description, string[] messages)
        {
            Style = style;
            Name = name;
            Kicker = kicker;
            Title = title;
            AccentHex = accentHex;
            SoftHex = softHex;
            Description = description;
            Messages = messages;
        }
    }

    internal static class ReminderCatalog
    {
        internal static readonly string[] WrongHabits = new string[]
        {
            "直接长按电源键强制关机",
            "关机前不保存正在编辑的文件",
            "系统卡顿时直接拔掉电源",
            "长期使用不稳定的插座或电源"
        };

        internal static readonly string[] RightHabits = new string[]
        {
            "使用「开始菜单 → 电源 → 关机」",
            "关机前保存文件并关闭程序",
            "卡顿时先等待，或用任务管理器结束任务",
            "重要文件定期备份，并配备稳压电源"
        };

        private static readonly StyleInfo[] AllStyles = new StyleInfo[]
        {
            new StyleInfo(
                ReminderStyle.Gentle,
                "温柔",
                "温柔提醒",
                "电脑也需要被温柔对待",
                "#34D399",
                "#ECFDF5",
                "像朋友一样轻声提醒，适合日常使用。",
                new string[]
                {
                    "检测到最近连续 {count} 次异常关机。电脑刚刚经历了几次突然断电，别担心，它已经重新醒来了。下次记得先保存文件，再轻轻地和它说再见。",
                    "最近 {count} 次关机有点突然，电脑可能还没准备好。给它一点时间保存和收尾，它会更稳定、更长寿。",
                    "每一次正常关机，都是在保护你的文件和硬盘。忙碌的时候难免忘记，今天也请温柔地对待这台陪你工作的电脑。",
                    "意外断电就像突然熄灯，偶尔一次没关系，连续几次就要留意啦。先保存，再关机，让电脑安心休息。"
                }),
            new StyleInfo(
                ReminderStyle.Normal,
                "正常",
                "系统提醒",
                "检测到异常关机",
                "#60A5FA",
                "#EFF6FF",
                "客观说明问题与风险，适合大多数用户。",
                new string[]
                {
                    "检测到最近连续 {count} 次异常关机。频繁的意外断电或强制关机，可能损伤硬盘并造成系统文件损坏。",
                    "系统读取到多次非正常关机记录。为了保护文件与硬件，请在离开前保存工作，并通过开始菜单正常关机。",
                    "连续异常关机会增加数据丢失的风险。请检查电源连接和关机习惯，避免直接断电或长按电源键。",
                    "本次开机检测到异常关机记录。如果这种情况经常发生，建议检查电源供应、插座稳定性以及系统设置。"
                }),
            new StyleInfo(
                ReminderStyle.Strict,
                "严厉",
                "严重警告",
                "请立即停止强制关机",
                "#FB7185",
                "#FFF1F2",
                "用强烈的措辞强调后果，适合反复出现问题时。",
                new string[]
                {
                    "警告：检测到连续 {count} 次异常关机。强行断电正在损伤你的硬盘和系统文件，请立即停止这种操作。",
                    "你的电脑已经连续多次非正常关闭。每一次强制断电都可能让重要文件永久丢失，这不是可以忽略的小问题。",
                    "严重提醒：异常关机次数已超出安全范围。继续直接断电或长按电源键，可能导致系统无法启动。",
                    "系统完整性正在受到威胁。请立刻改掉强制关机的习惯，并检查电源设备；重要数据请尽快备份。"
                })
        };

        internal static StyleInfo[] All
        {
            get { return AllStyles; }
        }

        internal static StyleInfo Get(ReminderStyle style)
        {
            for (int i = 0; i < AllStyles.Length; i++)
            {
                if (AllStyles[i].Style == style)
                {
                    return AllStyles[i];
                }
            }
            return AllStyles[1];
        }

        internal static int GetIndex(ReminderStyle style)
        {
            for (int i = 0; i < AllStyles.Length; i++)
            {
                if (AllStyles[i].Style == style)
                {
                    return i;
                }
            }
            return 1;
        }

        internal static string FormatMessage(string template, int count)
        {
            if (template == null)
            {
                return "";
            }
            return template.Replace("{count}", count.ToString(CultureInfo.InvariantCulture));
        }

        internal static string GetMessage(ReminderStyle style, int index, int count)
        {
            StyleInfo info = Get(style);
            if (index < 0 || index >= info.Messages.Length)
            {
                index = 0;
            }
            return FormatMessage(info.Messages[index], count);
        }

        internal static string ResolveMessage(AppConfig config, int count)
        {
            if (config != null && config.UseCustomMessage &&
                !string.IsNullOrWhiteSpace(config.CustomMessage))
            {
                return FormatMessage(config.CustomMessage.Trim(), count);
            }
            return GetMessage(config == null ? ReminderStyle.Normal : config.Style,
                config == null ? 0 : config.MessageIndex, count);
        }

        internal static string ModeName(ReminderMode mode)
        {
            return mode == ReminderMode.Popup ? "弹窗提醒" : "全屏提醒";
        }

        internal static string StyleName(ReminderStyle style)
        {
            return Get(style).Name;
        }
    }
}
