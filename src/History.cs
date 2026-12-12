using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace BinTimer
{
    /// <summary>
    /// 清理记录：一行一条，制表符分隔，存在 %APPDATA%\BinTimer\history.log。
    /// 字段：时间 / 释放字节 / 清除项目数 / 是否手动 / 剩余项目数 / 原因代码 / 原因参数 / 保留项数 / 是否 SYSTEM。
    /// 原因存“代码”而不是成品文字，切语言时同一条历史会用当前语言重新渲染；
    /// 老版本写的是中文成品文字，读取时按关键字翻译（见 TranslateLegacy）。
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
            public long Kept;
            public bool System;
            /// <summary>原因代码：size / count / time / manual / auto / sysfail / blocked / other。</summary>
            public string Code;
            /// <summary>原因参数：目前只有“被拦截”会带安全软件名。</summary>
            public string Arg;
            /// <summary>老记录里的成品文字（代码为空时原样显示）。</summary>
            public string Legacy;
        }

        // 原因代码
        public const string CodeSize = "size";
        public const string CodeCount = "count";
        public const string CodeTime = "time";
        public const string CodeManual = "manual";
        public const string CodeAuto = "auto";
        public const string CodeSysFail = "sysfail";
        public const string CodeBlocked = "blocked";

        private const int MaxEntries = 500;

        public static string FilePath
        {
            get { return Path.Combine(Config.ConfigDir, "history.log"); }
        }

        /// <summary>追加一条记录（失败静默，绝不影响主流程）。</summary>
        public static void Add(long freed, long count, bool manual, string code, string arg,
                               long kept, bool system, long remaining)
        {
            try
            {
                if (freed < 0) freed = 0;
                if (count < 0) count = 0;
                if (remaining < 0) remaining = 0;
                if (kept < 0) kept = 0;

                Directory.CreateDirectory(Config.ConfigDir);

                string line = string.Format(CultureInfo.InvariantCulture,
                    "{0:yyyy-MM-dd HH:mm:ss}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}\t{8}",
                    DateTime.Now, freed, count, manual ? 1 : 0, remaining,
                    Sanitize(code), Sanitize(arg), kept, system ? 1 : 0);

                List<string> lines = ReadAllLines();
                lines.Add(line);
                if (lines.Count > MaxEntries)
                {
                    lines.RemoveRange(0, lines.Count - MaxEntries);
                }

                // 先写临时文件再原子替换。直接覆盖原文件时，如果正好被结束进程
                // （更新替换 exe、断电、任务管理器强杀），history.log 会剩半截甚至变空，历史全丢。
                string tmp = FilePath + ".tmp";
                File.WriteAllLines(tmp, lines.ToArray(), new UTF8Encoding(false));
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
                else File.Move(tmp, FilePath);
            }
            catch
            {
                try
                {
                    string tmp = FilePath + ".tmp";
                    if (File.Exists(tmp)) File.Delete(tmp);
                }
                catch
                {
                }
            }
        }

        /// <summary>把一条记录的原因翻成当前语言的文字（列表里用）。</summary>
        public static string Describe(Entry e)
        {
            if (e == null) return "";
            string text;
            switch (e.Code)
            {
                case CodeSize: text = Lang.T("reasonSize"); break;
                case CodeCount: text = Lang.T("reasonCount"); break;
                case CodeTime: text = Lang.T("reasonTime"); break;
                case CodeManual: text = Lang.T("reasonManual"); break;
                case CodeAuto: text = Lang.T("reasonAuto"); break;
                case CodeSysFail: text = Lang.T("reasonSysFail"); break;
                case CodeBlocked:
                    text = Lang.F("reasonBlocked",
                        string.IsNullOrEmpty(e.Arg) ? Lang.T("security") : e.Arg);
                    break;
                default: text = e.Legacy; break;
            }
            if (e.System && e.Code != CodeSysFail) text += Lang.T("reasonSysTag");
            return text;
        }

        /// <summary>是否为“被拦截”类记录（列表里标警示色）。</summary>
        public static bool IsBlocked(Entry e)
        {
            if (e == null) return false;
            if (e.Code == CodeBlocked) return true;
            if (e.Code.Length > 0) return false;
            string raw = e.Legacy;
            return raw != null && (raw.StartsWith("被拦截", StringComparison.Ordinal)
                || raw.StartsWith("Blocked by", StringComparison.OrdinalIgnoreCase));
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

                if (p.Length >= 8)
                {
                    e.Code = p[5].Trim();
                    e.Arg = p[6].Trim();
                    e.Kept = long.TryParse(p[7].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : 0;
                    e.System = p.Length > 8 && p[8].Trim() == "1";
                    e.Legacy = "";
                }
                else
                {
                    // 老记录：第 6 栏是中文成品文字，拆成“代码 + 参数 + 保留数”
                    TranslateLegacy(p.Length > 5 ? p[5].Trim() : "", e);
                }

                if (e.Code == null) e.Code = "";
                if (e.Arg == null) e.Arg = "";
                if (e.Legacy == null) e.Legacy = "";
                return e;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 解析老版本的成品文字原因，例如「容量达到上限·保留66项」「容量达到上限·SYSTEM」
        /// 「被拦截：360安全卫士」「Blocked by X · kept 66」。
        /// 认不出来的原样保留在 Legacy 里，按当时的语言显示。
        /// internal 而不是 private：单测直接喂老文案，不必先造一个 history.log。
        /// </summary>
        internal static void TranslateLegacy(string raw, Entry e)
        {
            e.Code = "";
            e.Arg = "";
            e.Kept = 0;
            e.System = false;
            e.Legacy = "";

            if (string.IsNullOrEmpty(raw))
            {
                e.Code = e.Manual ? CodeManual : CodeAuto;
                return;
            }

            string text = raw;

            // 保留项数：·保留66项 / ·kept 66 / · kept 66（后面可能还带 项 / item(s)）
            int at = text.IndexOf("·保留", StringComparison.Ordinal);
            int markerLen = "·保留".Length;
            if (at < 0)
            {
                at = text.IndexOf("·kept", StringComparison.OrdinalIgnoreCase);
                markerLen = "·kept".Length;
            }
            if (at < 0)
            {
                at = text.IndexOf("· kept", StringComparison.OrdinalIgnoreCase);
                markerLen = "· kept".Length;
            }
            if (at >= 0)
            {
                string digits = "";
                foreach (char ch in text.Substring(at + markerLen))
                {
                    if (ch >= '0' && ch <= '9') digits += ch;
                    else if (digits.Length > 0) break;
                }
                long k;
                if (long.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out k)) e.Kept = k;
                text = text.Substring(0, at);
            }

            int sysAt = text.IndexOf("·SYSTEM", StringComparison.OrdinalIgnoreCase);
            if (sysAt >= 0)
            {
                e.System = true;
                text = text.Substring(0, sysAt);
            }
            text = text.Trim();

            if (text == "容量达到上限" || string.Equals(text, "size limit", StringComparison.OrdinalIgnoreCase))
            {
                e.Code = CodeSize;
            }
            else if (text == "文件数量达到上限" || string.Equals(text, "item limit", StringComparison.OrdinalIgnoreCase))
            {
                e.Code = CodeCount;
            }
            else if (text == "距上次清理已到时间" || string.Equals(text, "time limit", StringComparison.OrdinalIgnoreCase))
            {
                e.Code = CodeTime;
            }
            else if (text == "手动清理" || string.Equals(text, "manual clean", StringComparison.OrdinalIgnoreCase))
            {
                e.Code = CodeManual;
            }
            else if (text == "自动清理" || string.Equals(text, "auto clean", StringComparison.OrdinalIgnoreCase))
            {
                e.Code = CodeAuto;
            }
            else if (text == "SYSTEM 清理失败" || string.Equals(text, "SYSTEM clean failed", StringComparison.OrdinalIgnoreCase))
            {
                e.Code = CodeSysFail;
            }
            else if (text.StartsWith("被拦截", StringComparison.Ordinal))
            {
                e.Code = CodeBlocked;
                e.Arg = text.Substring("被拦截".Length).TrimStart('：', ':', ' ');
            }
            else if (text.StartsWith("Blocked by", StringComparison.OrdinalIgnoreCase))
            {
                e.Code = CodeBlocked;
                e.Arg = text.Substring("Blocked by".Length).Trim();
            }
            else
            {
                e.Legacy = text.Length > 0 ? text : (e.Manual ? "手动清理" : "自动清理");
                return;
            }
        }
        private static string Sanitize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
        }
    }
}
