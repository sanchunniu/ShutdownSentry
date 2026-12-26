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

        public ShutdownEvent(int id, DateTime time)
        {
            Id = id;
            Time = time;
        }
    }

    internal sealed class DetectionResult
    {
        public bool ShouldAlert;
        public int Count;
        public DateTime? NewestAbnormal;
        public string Summary;
    }

    internal static class Detector
    {
        internal const int Threshold = 2;
        internal const int MergeSeconds = 60;
        internal const int MaxEventsToRead = 120;

        internal static DetectionResult Evaluate(IList<ShutdownEvent> events)
        {
            DetectionResult result = new DetectionResult();
            if (events == null || events.Count == 0)
            {
                result.Count = 0;
                result.ShouldAlert = false;
                result.Summary = "没有读取到关机记录";
                return result;
            }

            List<ShutdownEvent> sorted = new List<ShutdownEvent>(events);
            sorted.Sort(delegate(ShutdownEvent left, ShutdownEvent right)
            {
                return right.Time.CompareTo(left.Time);
            });

            int count = 0;
            DateTime? newest = null;
            DateTime? lastCounted = null;

            for (int i = 0; i < sorted.Count; i++)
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

            result.Count = count;
            result.NewestAbnormal = newest;
            result.ShouldAlert = count >= Threshold;
            if (newest.HasValue)
            {
                result.Summary = string.Format(
                    CultureInfo.InvariantCulture,
                    "连续异常关机 {0} 次，最近一次 {1:yyyy-MM-dd HH:mm:ss}",
                    count,
                    newest.Value);
            }
            else
            {
                result.Summary = string.Format(
                    CultureInfo.InvariantCulture,
                    "连续异常关机 {0} 次",
                    count);
            }
            return result;
        }

        internal static DetectionResult Check()
        {
            return Evaluate(ReadEvents());
        }

        internal static IList<ShutdownEvent> ReadEvents()
        {
            List<ShutdownEvent> events = new List<ShutdownEvent>();
            string query = "*[System[(EventID=6006 or EventID=6008 or EventID=41)]]";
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
                            events.Add(new ShutdownEvent(record.Id, record.TimeCreated.Value));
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

            allPassed &= CheckCase(report, ref caseNumber, "正常关机 6006 归零",
                new ShutdownEvent[] { E(6006, 10, 0, 0) }, 0, false);
            allPassed &= CheckCase(report, ref caseNumber, "单条 41 不触发",
                new ShutdownEvent[] { E(41, 10, 0, 0) }, 1, false);
            allPassed &= CheckCase(report, ref caseNumber, "两条 41 间隔一小时触发",
                new ShutdownEvent[] { E(41, 10, 0, 0), E(41, 11, 0, 0) }, 2, true);
            allPassed &= CheckCase(report, ref caseNumber, "60 秒内合并为一次",
                new ShutdownEvent[] { E(41, 10, 0, 0), E(6008, 10, 0, 30) }, 1, false);
            allPassed &= CheckCase(report, ref caseNumber, "合并后跨 60 秒继续计数",
                new ShutdownEvent[] { E(41, 10, 0, 0), E(6008, 10, 0, 30), E(41, 11, 0, 0) }, 2, true);
            allPassed &= CheckCase(report, ref caseNumber, "最新 6006 使历史异常失效",
                new ShutdownEvent[] { E(41, 10, 0, 0), E(6008, 11, 0, 0), E(6006, 12, 0, 0) }, 0, false);
            allPassed &= CheckCase(report, ref caseNumber, "6006 之前的异常不再回看",
                new ShutdownEvent[] { E(6006, 12, 0, 0), E(41, 10, 0, 0), E(41, 9, 0, 0) }, 0, false);
            allPassed &= CheckCase(report, ref caseNumber, "三条连续异常计数为三",
                new ShutdownEvent[] { E(41, 9, 0, 0), E(41, 10, 0, 0), E(41, 11, 0, 0) }, 3, true);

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
    }
}
