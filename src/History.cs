using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace BinTimer
{
    /// <summary>
    /// 清理记录：一行一条，制表符分隔，存在 %APPDATA%\BinTimer\history.log。
    /// 字段：时间 / 释放字节 / 清除项目数 / 是否手动 / 剩余项目数 / 原因。
    /// 只保留最近 500 条，避免文件无上限增长占用磁盘。
    /// </summary>
    internal static class History
    {
        internal sealed class Entry
        {
            public DateTime Time;
            public long Freed;
            public long Count;
            public bool Manual;
            public long Remaining;
            public string Reason;
        }

        private const int MaxEntries = 500;

        public static string FilePath
        {
            get { return Path.Combine(Config.ConfigDir, "history.log"); }
        }

        /// <summary>追加一条记录（失败静默，绝不影响主流程）。</summary>
        public static void Add(long freed, long count, bool manual, string reason, long remaining)
        {
            try
            {
                if (freed < 0) freed = 0;
                if (count < 0) count = 0;
                if (remaining < 0) remaining = 0;

                Directory.CreateDirectory(Config.ConfigDir);

                string line = string.Format(CultureInfo.InvariantCulture,
                    "{0:yyyy-MM-dd HH:mm:ss}\t{1}\t{2}\t{3}\t{4}\t{5}",
                    DateTime.Now, freed, count, manual ? 1 : 0, remaining, Sanitize(reason));

                List<string> lines = ReadAllLines();
                lines.Add(line);
                if (lines.Count > MaxEntries)
                {
                    lines.RemoveRange(0, lines.Count - MaxEntries);
                }
                File.WriteAllLines(FilePath, lines.ToArray(), new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        /// <summary>读取最近 max 条记录，按时间倒序（最新在前）。</summary>
        public static List<Entry> Load(int max)
        {
            List<Entry> result = new List<Entry>();
            List<string> lines = ReadAllLines();

            for (int i = lines.Count - 1; i >= 0; i--)
            {
                Entry e = Parse(lines[i]);
                if (e == null) continue;
                result.Add(e);
                if (max > 0 && result.Count >= max) break;
            }
            return result;
        }

        public static void Clear()
        {
            try
            {
                if (File.Exists(FilePath)) File.Delete(FilePath);
            }
            catch
            {
            }
        }

        public static int Count()
        {
            return ReadAllLines().Count;
        }

        // ---------------- 内部 ----------------

        private static List<string> ReadAllLines()
        {
            List<string> lines = new List<string>();
            try
            {
                if (!File.Exists(FilePath)) return lines;
                string[] raw = File.ReadAllLines(FilePath, Encoding.UTF8);
                foreach (string s in raw)
                {
                    if (!string.IsNullOrEmpty(s) && s.Trim().Length > 0) lines.Add(s);
                }
            }
            catch
            {
            }
            return lines;
        }

        private static Entry Parse(string line)
        {
            try
            {
                string[] p = line.Split('\t');
                if (p.Length < 3) return null;

                Entry e = new Entry();
                DateTime t;
                if (!DateTime.TryParseExact(p[0], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out t))
                {
                    if (!DateTime.TryParse(p[0], CultureInfo.CurrentCulture, DateTimeStyles.None, out t)) return null;
                }
                e.Time = t;

                long v;
                e.Freed = long.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : 0;
                e.Count = long.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : 0;
                e.Manual = p.Length > 3 && p[3].Trim() == "1";
                e.Remaining = p.Length > 4 && long.TryParse(p[4], NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out v) ? v : 0;
                e.Reason = p.Length > 5 ? p[5].Trim() : (e.Manual ? "手动清理" : "自动清理");
                if (e.Reason.Length == 0) e.Reason = e.Manual ? "手动清理" : "自动清理";
                return e;
            }
            catch
            {
                return null;
            }
        }

        private static string Sanitize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
        }
    }
}
