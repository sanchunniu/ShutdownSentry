using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.IO;
using System.Text;

namespace ShutdownSentry
{
    internal sealed class ShutdownEvent
    {
        public int Id;
        public DateTime Time;
        public long RecordId;

        public ShutdownEvent(int id, DateTime time)
            : this(id, time, 0)
        {
        }

        public ShutdownEvent(int id, DateTime time, long recordId)
        {
            Id = id;
            Time = time;
            RecordId = recordId;
        }
    }

    internal sealed class DetectionResult
    {
        public bool ShouldAlert;
        public int Count;
        public DateTime? NewestAbnormal;
        public string Summary;
        public string Diagnostic;
    }

    internal static class Detector
    {
        internal const int Threshold = 2;
        internal const int MergeSeconds = 60;
        internal const int MaxEventsToRead = 300;

        // 一次启动内的 41 / 6008 都指向同一个上一次关机，只算一次。
        // 6006 只是「事件日志服务停止」，并不代表随后一定正常完成关机：
        // 如果在它之后的下一次启动里出现 41 / 6008，这次关机仍必须判为异常。
        private sealed class BootSession
        {
            public bool HasAbnormal;
            public bool HasCleanStop;
            public DateTime? NewestAbnormal;
        }

        private static bool IsBootStart(int id)
        {
            // 只用 EventLog 服务的 6005 / 6009 作为启动边界。
            // EventID 12 被多个不同来源复用，不能只凭数字当作系统启动，否则会混入无关事件。
            return id == 6005 || id == 6009;
        }

        internal static DetectionResult Evaluate(IList<ShutdownEvent> events)
        {
            DetectionResult result = new DetectionResult();
            if (events == null || events.Count == 0)
            {
                result.Count = 0;
                result.ShouldAlert = false;
                result.Summary = "没有读取到关机记录";
                result.Diagnostic = "关机相关事件 0 条";
                return result;
            }

            List<ShutdownEvent> sorted = new List<ShutdownEvent>(events);
            bool useRecordIds = false;
            bool hasBootMarker = false;
            for (int i = 0; i < sorted.Count; i++)
            {
                if (sorted[i].RecordId > 0) useRecordIds = true;
                if (IsBootStart(sorted[i].Id)) hasBootMarker = true;
            }

            // 记录编号由事件日志写入时单调递增，不受虚拟机时钟回拨 / 校时影响。
            // 纯合成的测试数据没有记录编号时才按时间排序。
            sorted.Sort(delegate(ShutdownEvent left, ShutdownEvent right)
            {
                int compare = useRecordIds ? left.RecordId.CompareTo(right.RecordId) : 0;
                if (compare == 0) compare = left.Time.CompareTo(right.Time);
                if (compare == 0) compare = left.Id.CompareTo(right.Id);
                return compare;
            });

            if (!hasBootMarker)
            {
                return EvaluateWithoutBootMarkers(sorted, result);
            }

            List<BootSession> sessions = new List<BootSession>();
            BootSession current = null;
            for (int i = 0; i < sorted.Count; i++)
            {
                ShutdownEvent item = sorted[i];

                if (IsBootStart(item.Id))
                {
                    // 同一次启动可能连续写入 6005、6009；在出现结束或异常标记前的启动标记属于同一会话。
                    if (current == null || current.HasAbnormal || current.HasCleanStop)
                    {
                        current = new BootSession();
                        sessions.Add(current);
                    }
                    continue;
                }

                if (item.Id == 41 || item.Id == 6008)
                {
                    if (current == null || current.HasCleanStop)
                    {
                        // 日志被截断、缺少本次启动标记时，也能把异常启动单独归入新会话。
                        current = new BootSession();
                        sessions.Add(current);
                    }
                    current.HasAbnormal = true;
                    if (!current.NewestAbnormal.HasValue || item.Time > current.NewestAbnormal.Value)
                    {
                        current.NewestAbnormal = item.Time;
                    }
                }
                else if (item.Id == 6006)
                {
                    if (current == null)
                    {
                        current = new BootSession();
                        sessions.Add(current);
                    }
                    current.HasCleanStop = true;
                }
            }

            // 最新会话是当前正在运行的系统，它的 41 / 6008 是「上一次关机」的证据。
            // 每个更早的会话是否异常，要看它的下一次启动里有没有 41 / 6008。
            int count = 0;
            DateTime? newest = null;
            for (int k = sessions.Count - 2; k >= 0; k--)
            {
                BootSession nextBoot = sessions[k + 1];
                if (nextBoot.HasAbnormal)
                {
                    count++;
                    if (nextBoot.NewestAbnormal.HasValue &&
                        (!newest.HasValue || nextBoot.NewestAbnormal.Value > newest.Value))
                    {
                        newest = nextBoot.NewestAbnormal.Value;
                    }
                    continue;
                }

                // 下一次启动没有报告异常，说明这个会话是正常关闭（或没有明确异常结论）。
                // 连续计数到此为止，不继续向前回看，避免旧记录误报；历史异常仍保留在日志里供排查。
                break;
            }

            result.Count = count;
            result.NewestAbnormal = newest;
            result.ShouldAlert = count >= Threshold;
            result.Summary = BuildSummary(count, newest);
            result.Diagnostic = BuildDiagnostic(sorted, sessions.Count);
            return result;
        }

        private static string BuildSummary(int count, DateTime? newest)
        {
            if (newest.HasValue)
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "连续异常关机 {0} 次，最近一次 {1:yyyy-MM-dd HH:mm:ss}",
                    count,
                    newest.Value);
            }
            return string.Format(
                CultureInfo.InvariantCulture,
                "连续异常关机 {0} 次",
                count);
        }

        private static string BuildDiagnostic(List<ShutdownEvent> sorted, int sessionCount)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendFormat(
                CultureInfo.InvariantCulture,
                "关机相关事件 {0} 条，启动会话 {1} 个；最近事件(新→旧)：",
                sorted.Count,
                sessionCount);
            int shown = 0;
            for (int i = sorted.Count - 1; i >= 0 && shown < 12; i--)
            {
                if (shown > 0) builder.Append(" | ");
                ShutdownEvent item = sorted[i];
                builder.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "{0:MM-dd HH:mm:ss} ID={1} #{2}",
                    item.Time,
                    item.Id,
                    item.RecordId);
                shown++;
            }
            return builder.ToString();
        }

        // 仅用于没有启动标记的旧数据 / 合成数据兼容：按时间从新到旧，60 秒内去重，遇 6006 归零。
        private static DetectionResult EvaluateWithoutBootMarkers(List<ShutdownEvent> sorted, DetectionResult result)
        {
            int count = 0;
            DateTime? newest = null;
            DateTime? lastCounted = null;

            for (int i = sorted.Count - 1; i >= 0; i--)
            {
                ShutdownEvent item = sorted[i];
                if (item.Id == 6006)
                {
                    count = 0;
                    newest = null;
                    break;
                }
                if (item.Id != 6008 && item.Id != 41)
                {
                    continue;
                }

                if (!newest.HasValue || item.Time > newest.Value)
                {
                    newest = item.Time;
                }

                if (lastCounted.HasValue)
                {
                    double gap = (lastCounted.Value - item.Time).TotalSeconds;
                    if (gap >= 0 && gap < MergeSeconds)
                    {
                        continue;
                    }
                }

                count++;
                lastCounted = item.Time;
            }

            if (count == 0)
            {
                newest = null;
            }

            DetectionResult summary = new DetectionResult();
            summary.Count = count;
            summary.NewestAbnormal = newest;
            summary.ShouldAlert = count >= Threshold;
            summary.Summary = BuildSummary(count, newest);
            summary.Diagnostic = BuildDiagnostic(sorted, 0);
            return summary;
        }

        internal static DetectionResult Check()
        {
            return Evaluate(ReadEvents());
        }

        internal static IList<ShutdownEvent> ReadEvents()
        {
            List<ShutdownEvent> events = new List<ShutdownEvent>();
            // 6006 正常停止候选；41 / 6008 异常关机；6005 / 6009 启动会话边界。
            string query = "*[System[(EventID=6006 or EventID=6008 or EventID=41 or EventID=6005 or EventID=6009)]]";
            EventLogQuery logQuery = new EventLogQuery("System", PathType.LogName, query);
            logQuery.ReverseDirection = true;

            using (EventLogReader reader = new EventLogReader(logQuery))
            {
                int read = 0;
                while (read < MaxEventsToRead)
                {
                    EventRecord record = reader.ReadEvent();
                    if (record == null)
                    {
                        break;
                    }
                    using (record)
                    {
                        if (record.TimeCreated.HasValue)
                        {
                            long recordId = record.RecordId.HasValue ? record.RecordId.Value : 0;
                            events.Add(new ShutdownEvent(record.Id, record.TimeCreated.Value, recordId));
                        }
                    }
                    read++;
                }
            }
            return events;
        }

        internal static bool RunSelfTest()
        {
            StringBuilder report = new StringBuilder();
            bool allPassed = true;
            int caseNumber = 0;

            // 无启动标记的旧兼容路径。
            allPassed &= CheckCase(report, ref caseNumber, "无启动标记：单条 41 不触发",
                new ShutdownEvent[] { E(41, 10, 0, 0) }, 1, false);
            allPassed &= CheckCase(report, ref caseNumber, "无启动标记：60 秒内合并为一次",
                new ShutdownEvent[] { E(41, 10, 0, 0), E(6008, 10, 0, 30) }, 1, false);
            allPassed &= CheckCase(report, ref caseNumber, "无启动标记：更新 6006 使历史异常失效",
                new ShutdownEvent[] { E(41, 10, 0, 0), E(6008, 11, 0, 0), E(6006, 12, 0, 0) }, 0, false);

            // 真实日志启动会话路径。
            allPassed &= CheckCase(report, ref caseNumber, "正常关机后新启动：归零",
                new ShutdownEvent[] { E(6005, 9, 0, 0), E(6006, 9, 5, 0), E(6005, 10, 0, 0) }, 0, false);
            allPassed &= CheckCase(report, ref caseNumber, "一次强制断电（41+6008）只计一次",
                new ShutdownEvent[] { E(6005, 9, 0, 0), E(6006, 9, 5, 0), E(6005, 10, 0, 0), E(41, 10, 0, 10), E(6008, 10, 0, 20) }, 1, false);
            allPassed &= CheckCase(report, ref caseNumber, "一次启动内两条异常相隔十分钟仍只计一次",
                new ShutdownEvent[] { E(6005, 9, 0, 0), E(6006, 9, 5, 0), E(6005, 10, 0, 0), E(41, 10, 0, 10), E(6008, 10, 10, 20) }, 1, false);
            allPassed &= CheckCase(report, ref caseNumber, "两次连续强制断电：触发",
                new ShutdownEvent[] { E(6005, 9, 0, 0), E(6006, 9, 5, 0), E(6005, 10, 0, 0), E(41, 10, 0, 10), E(6008, 10, 0, 20), E(6005, 11, 0, 0), E(41, 11, 0, 10), E(6008, 11, 0, 20) }, 2, true);
            allPassed &= CheckCase(report, ref caseNumber, "三次连续强制断电：计数为三",
                new ShutdownEvent[] { E(6005, 9, 0, 0), E(6006, 9, 5, 0), E(6005, 10, 0, 0), E(41, 10, 0, 10), E(6008, 10, 0, 20), E(6005, 11, 0, 0), E(41, 11, 0, 10), E(6008, 11, 0, 20), E(6005, 12, 0, 0), E(41, 12, 0, 10), E(6008, 12, 0, 20) }, 3, true);
            allPassed &= CheckCase(report, ref caseNumber, "关机时已记录6006但仍被下一次41判定异常：不回零",
                new ShutdownEvent[] { E(6005, 9, 0, 0), E(6006, 9, 5, 0), E(6005, 10, 0, 0), E(41, 10, 0, 10), E(6008, 10, 0, 20), E(6006, 10, 5, 0), E(6005, 11, 0, 0), E(41, 11, 0, 10), E(6008, 11, 0, 20), E(6006, 11, 5, 0), E(6005, 12, 0, 0), E(41, 12, 0, 10), E(6008, 12, 0, 20) }, 3, true);
            allPassed &= CheckCase(report, ref caseNumber, "两次强断电各留下6006：依然触发",
                new ShutdownEvent[] { E(6005, 9, 0, 0), E(6006, 9, 5, 0), E(6005, 10, 0, 0), E(41, 10, 0, 10), E(6008, 10, 0, 20), E(6006, 10, 5, 0), E(6005, 11, 0, 0), E(41, 11, 0, 10), E(6008, 11, 0, 20) }, 2, true);
            allPassed &= CheckCase(report, ref caseNumber, "异常后成功正常关机：归零",
                new ShutdownEvent[] { E(6005, 9, 0, 0), E(6006, 9, 5, 0), E(6005, 10, 0, 0), E(41, 10, 0, 10), E(6008, 10, 0, 20), E(6006, 10, 30, 0), E(6005, 11, 0, 0) }, 0, false);
            allPassed &= CheckCase(report, ref caseNumber, "只记6008的连续强断电：计数为二",
                new ShutdownEvent[] { E(6005, 9, 0, 0), E(6006, 9, 5, 0), E(6005, 10, 0, 0), E(6008, 10, 0, 20), E(6005, 11, 0, 0), E(6008, 11, 0, 20) }, 2, true);
            allPassed &= CheckCase(report, ref caseNumber, "同一次启动重复的6005/6009不拆分会话",
                new ShutdownEvent[] { E(6005, 9, 0, 1), E(6009, 9, 0, 2), E(6006, 9, 5, 0), E(6005, 10, 0, 1), E(6009, 10, 0, 2), E(41, 10, 0, 10), E(6008, 10, 0, 20), E(6005, 11, 0, 1), E(41, 11, 0, 10), E(6008, 11, 0, 20) }, 2, true);
            allPassed &= CheckCase(report, ref caseNumber, "异常后正常关机再连续两次：只算新的两次",
                new ShutdownEvent[] {
                    E(6005, 8, 0, 0), E(6006, 8, 5, 0),
                    E(6005, 9, 0, 0), E(41, 9, 0, 10), E(6008, 9, 0, 20), E(6006, 9, 10, 0),
                    E(6005, 10, 0, 0), E(6006, 10, 5, 0),
                    E(6005, 11, 0, 0), E(6006, 11, 5, 0),
                    E(6005, 12, 0, 0), E(41, 12, 0, 10), E(6008, 12, 0, 20), E(6006, 12, 10, 0),
                    E(6005, 13, 0, 0), E(41, 13, 0, 10), E(6008, 13, 0, 20)
                }, 2, true);
            allPassed &= CheckCase(report, ref caseNumber, "记录编号顺序优先于被校时打乱的时钟",
                new ShutdownEvent[] {
                    R(6005, 10, 5, 0, 100), R(6006, 10, 6, 0, 110),
                    R(6005, 10, 0, 0, 200), R(41, 10, 0, 1, 210), R(6008, 10, 0, 2, 211),
                    R(6005, 10, 0, 30, 300), R(41, 10, 0, 31, 310), R(6008, 10, 0, 32, 311)
                }, 2, true);

            string path = Path.Combine(Path.GetTempPath(), "ShutdownSentry-selftest.txt");
            string header = allPassed ? "SELFTEST PASS" : "SELFTEST FAIL";
            report.Insert(0, header + "\r\n" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "\r\n\r\n");
            try
            {
                File.WriteAllText(path, report.ToString(), new UTF8Encoding(false));
            }
            catch
            {
            }
            return allPassed;
        }

        private static bool CheckCase(StringBuilder report, ref int number, string name,
            ShutdownEvent[] events, int expectedCount, bool expectedAlert)
        {
            number++;
            DetectionResult result = Evaluate(events);
            bool passed = result.Count == expectedCount && result.ShouldAlert == expectedAlert;
            report.AppendLine(string.Format(
                CultureInfo.InvariantCulture,
                "[{0}] {1}: 期望 count={2}, alert={3}；实际 count={4}, alert={5}",
                passed ? "PASS" : "FAIL",
                name,
                expectedCount,
                expectedAlert,
                result.Count,
                result.ShouldAlert));
            return passed;
        }

        private static ShutdownEvent E(int id, int hour, int minute, int second)
        {
            return new ShutdownEvent(id, new DateTime(2026, 1, 1, hour, minute, second));
        }

        private static ShutdownEvent R(int id, int hour, int minute, int second, long recordId)
        {
            return new ShutdownEvent(id, new DateTime(2026, 1, 1, hour, minute, second), recordId);
        }
    }
}
