using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace BinTimer
{
    /// <summary>
    /// 配置读写：%APPDATA%\BinTimer\config.ini（纯文本，可手工编辑）
    /// </summary>
    internal sealed class Config
    {
        public bool Enabled = true;              // 自动清理总开关
        public int CheckIntervalSec = 60;        // 检查周期（秒）

        public bool RuleSize = true;             // 规则一：占用容量
        public double SizeMB = 1024;             // 阈值（MB）

        public bool RuleCount = true;            // 规则二：文件数量
        public long Count = 1000;                // 阈值（项）

        public bool RuleTime = true;             // 规则三：距上次清理时间
        public double Hours = 168;               // 阈值（小时）

        public bool Notify = true;               // 清理后气泡提示
        public bool KeepRecent = true;           // 保护最近删除的文件（防误删）
        public int KeepHours = 2;                // 保护时长（小时）
        public bool SystemMode = false;          // 以 SYSTEM 权限清理（高级，避免安全软件拦截）
        public bool AutoUpdate = true;           // 启动后每天静默检查一次新版本
        public string Language = "zh";           // 界面语言：zh / en / ja / ko / pt / es / fr / it / ru
        public DateTime LastClean = DateTime.MinValue;
        public DateTime LastUpdateCheck = DateTime.MinValue;

        /// <summary>配置格式版本；老版本读取后经 Migrate 迁移并回写当前版本。</summary>
        public const int CurrentConfigVersion = 1;
        public int ConfigVersion = CurrentConfigVersion;

        // 取值范围：界面数字框和 Normalize() 共用这一份，避免两边各写一套之后悄悄漂移。
        public const int MinIntervalSec = 5;
        public const int MaxIntervalSec = 3600;
        public const double MinSizeMB = 1;
        public const double MaxSizeMB = 1024000;      // ~1 TB，和界面数字框上限一致
        public const long MinCount = 1;
        public const long MaxCount = 10000000;
        public const double MinHours = 1;
        public const double MaxHours = 8760;          // 1 年
        public const int MinKeepHours = 0;
        public const int MaxKeepHours = 720;          // 30 天

        public static string ConfigDir
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "BinTimer");
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                return dir;
            }
        }

        /// <summary>本次进程是不是第一次运行（读取时还没有 config.ini），用来决定要不要弹一次引导气泡。</summary>
        public static bool IsFirstRun { get; private set; }

        public static string ConfigPath
        {
            get { return Path.Combine(ConfigDir, "config.ini"); }
        }

        /// <summary>上一次清理的条目清单（清理后覆盖写入）。</summary>
        public static string PlanPath
        {
            get { return Path.Combine(ConfigDir, "lastplan.txt"); }
        }

        /// <summary>试运行清单。</summary>
        public static string PreviewPath
        {
            get { return Path.Combine(ConfigDir, "plan-preview.txt"); }
        }

        /// <summary>实际生效的保护时长；关闭保护时返回 0。</summary>
        public double EffectiveKeepHours
        {
            get { return KeepRecent ? Math.Max(0, KeepHours) : 0; }
        }

        public static Config Load()
        {
            Config c = new Config();
            try
            {
                if (!File.Exists(ConfigPath))
                {
                    // 全新安装：界面语言跟着系统走，别让英文用户先看到一屏中文
                    c.Language = Lang.SystemDefault();
                    c.LastClean = DateTime.Now;
                    IsFirstRun = true;
                    c.Save();
                    return c;
                }

                string[] lines = File.ReadAllLines(ConfigPath, Encoding.UTF8);
                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#") || line.StartsWith("["))
                    {
                        continue;
                    }
                    int idx = line.IndexOf('=');
                    if (idx <= 0)
                    {
                        continue;
                    }
                    string key = line.Substring(0, idx).Trim().ToLowerInvariant();
                    string val = line.Substring(idx + 1).Trim();

                    switch (key)
                    {
                        case "enabled": c.Enabled = ToBool(val, c.Enabled); break;
                        case "interval": c.CheckIntervalSec = ToInt(val, c.CheckIntervalSec); break;
                        case "rule_size": c.RuleSize = ToBool(val, c.RuleSize); break;
                        case "size_mb": c.SizeMB = ToDouble(val, c.SizeMB); break;
                        case "rule_count": c.RuleCount = ToBool(val, c.RuleCount); break;
                        case "count": c.Count = ToLong(val, c.Count); break;
                        case "rule_time": c.RuleTime = ToBool(val, c.RuleTime); break;
                        case "hours": c.Hours = ToDouble(val, c.Hours); break;
                        case "notify": c.Notify = ToBool(val, c.Notify); break;
                        case "keep_recent": c.KeepRecent = ToBool(val, c.KeepRecent); break;
                        case "keep_hours": c.KeepHours = ToInt(val, c.KeepHours); break;
                        // Save() 写的是 SystemMode=（无下划线），这里必须两种都认：
                        // 否则"以管理员身份清理"的开关存了却读不回来，重启就变回关闭。
                        case "system_mode":
                        case "systemmode": c.SystemMode = ToBool(val, c.SystemMode); break;
                        case "auto_update": c.AutoUpdate = ToBool(val, c.AutoUpdate); break;
                        case "language": c.Language = Lang.IsKnown(val.Trim().ToLowerInvariant()) ? val.Trim().ToLowerInvariant() : "zh"; break;
                        case "last_clean": c.LastClean = ToDate(val); break;
                        case "last_update_check": c.LastUpdateCheck = ToDate(val); break;
                        case "config_version": c.ConfigVersion = ToInt(val, CurrentConfigVersion); break;
                    }
                }
            }
            catch
            {
                // 配置损坏时回落到默认值，不影响主程序运行
            }

            if (c.ConfigVersion < CurrentConfigVersion)
            {
                Migrate(c, c.ConfigVersion);
                c.ConfigVersion = CurrentConfigVersion;
            }

            c.Normalize();
            if (c.NormalizeLog.Length > 0 && c.NormalizeLog != _lastClampNote)
            {
                // 明确留痕：用户手改的值被拉回边界时，能在 debug.log 里看到原因。
                // 一次运行里 Load 会被调用多次，同样的内容只记一条，免得刷屏。
                _lastClampNote = c.NormalizeLog;
                Log.Warn("config out of range, clamped: " + c.NormalizeLog);
            }

            // 安全兜底：没有上次清理时间（首次安装/配置被清空）时不立即触发，
            // 从当前时刻开始计时，避免装完就清空用户的回收站。
            if (c.LastClean == DateTime.MinValue)
            {
                c.LastClean = DateTime.Now;
                c.Save();
            }

            return c;
        }

        /// <summary>只改界面语言并落盘（其余配置从磁盘读回，不会被覆盖）。</summary>
        public static void SaveLanguage(string code)
        {
            try
            {
                Config c = Load();
                c.Language = Lang.IsKnown(code) ? code : "zh";
                c.Save();
            }
            catch
            {
            }
        }

        /// <summary>
        /// 落盘。返回是否真的写成功——写失败时必须让界面知道：
        /// 之前是静默吞掉、界面照样提示「保存成功」，用户重启后发现设置全回退，且查不到原因。
        /// </summary>
        public bool Save()
        {
            try
            {
                Normalize();
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("; " + Lang.T("cfgHeader"));
                sb.AppendLine("[General]");
                sb.AppendLine("Enabled=" + (Enabled ? "1" : "0"));
                sb.AppendLine("Interval=" + CheckIntervalSec.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("Notify=" + (Notify ? "1" : "0"));
                sb.AppendLine("SystemMode=" + (SystemMode ? "1" : "0"));
                sb.AppendLine("Auto_Update=" + (AutoUpdate ? "1" : "0"));
                sb.AppendLine("Language=" + (Lang.IsKnown(Language) ? Language : "zh"));
                sb.AppendLine("Config_Version=" + CurrentConfigVersion.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("[Rules]");
                sb.AppendLine("Rule_Size=" + (RuleSize ? "1" : "0"));
                sb.AppendLine("Size_MB=" + SizeMB.ToString("0.##", CultureInfo.InvariantCulture));
                sb.AppendLine("Rule_Count=" + (RuleCount ? "1" : "0"));
                sb.AppendLine("Count=" + Count.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("Rule_Time=" + (RuleTime ? "1" : "0"));
                sb.AppendLine("Hours=" + Hours.ToString("0.##", CultureInfo.InvariantCulture));
                sb.AppendLine("[Safety]");
                sb.AppendLine("Keep_Recent=" + (KeepRecent ? "1" : "0"));
                sb.AppendLine("Keep_Hours=" + KeepHours.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("[State]");
                sb.AppendLine("Last_Clean=" + (LastClean == DateTime.MinValue
                    ? ""
                    : LastClean.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)));
                sb.AppendLine("Last_Update_Check=" + (LastUpdateCheck == DateTime.MinValue
                    ? ""
                    : LastUpdateCheck.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)));

                // 先写临时文件再原子替换：直接覆盖时若在写入中途被结束进程或断电，
                // config.ini 会剩半截，下次启动整份配置回默认值（用户所有设置丢失）。
                string tmp = ConfigPath + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(true));
                if (File.Exists(ConfigPath))
                {
                    try
                    {
                        File.Replace(tmp, ConfigPath, null);
                    }
                    catch (IOException)
                    {
                        // 极少数文件系统不支持 Replace：退化成先删后改名，仍有极短窗口
                        File.Delete(ConfigPath);
                        File.Move(tmp, ConfigPath);
                    }
                }
                else
                {
                    File.Move(tmp, ConfigPath);
                }
                return true;
            }
            catch (Exception ex)
            {
                // 不弹窗打扰，但要留痕：真出问题时能一眼看出配置没写进去
                Log.Warn("config save failed: " + ex.Message);
                // 顺手把半成品临时文件清掉，别在用户目录里留一个 config.ini.tmp
                // 这一步失败也不该再抛：本来就在错误路径上，删不掉就留给下次覆盖
                try { File.Delete(ConfigPath + ".tmp"); }
                catch { }
                return false;
            }
        }

        /// <summary>老版本配置迁移钩子：按旧版本号补齐 / 纠正字段。当前版本暂无迁移项，保留给后续版本。</summary>
        private static void Migrate(Config c, int oldVersion)
        {
            // 示例：1 → 2 时把某字段换算成新单位、改名键名等。
        }

        /// <summary>把界面上的容量数值换算成 MB（GB 模式 ×1024）。界面与校验共用，避免两边各算一套。</summary>
        public static double SizeToMB(decimal value, bool inGb)
        {
            return inGb ? (double)value * 1024d : (double)value;
        }

        /// <summary>上一次 Normalize() 修正了哪些项（形如 "interval 99999→3600"），空串表示没改。</summary>
        public string NormalizeLog = "";

        /// <summary>本次运行里最后一条已写进日志的修正说明，用于去重。</summary>
        private static string _lastClampNote = "";

        /// <summary>
        /// 数值范围兜底：手改 config.ini（或旧版遗留值）时把明显不合理的值拉回边界，
        /// 避免一条规则被写成天文数字后等于失效。读取和保存前都会走一遍。
        /// 被改动的项记到 NormalizeLog，由调用方写进日志——否则用户会以为「我明明改过」。
        /// </summary>
        public void Normalize()
        {
            StringBuilder sb = new StringBuilder();

            int iv = Clamp(CheckIntervalSec, MinIntervalSec, MaxIntervalSec);
            if (iv != CheckIntervalSec) { sb.Append("interval " + CheckIntervalSec + ">" + iv + " "); CheckIntervalSec = iv; }

            double size = (double.IsNaN(SizeMB) || double.IsInfinity(SizeMB)) ? 1024 : SizeMB;
            size = ClampD(size, MinSizeMB, MaxSizeMB);
            if (size != SizeMB) { sb.Append("size_mb " + SizeMB.ToString("0.##", CultureInfo.InvariantCulture) + ">" + size.ToString("0.##", CultureInfo.InvariantCulture) + " "); SizeMB = size; }

            long cnt = ClampL(Count, MinCount, MaxCount);
            if (cnt != Count) { sb.Append("count " + Count + ">" + cnt + " "); Count = cnt; }

            double hrs = (double.IsNaN(Hours) || double.IsInfinity(Hours)) ? 168 : Hours;
            hrs = ClampD(hrs, MinHours, MaxHours);
            if (hrs != Hours) { sb.Append("hours " + Hours.ToString("0.##", CultureInfo.InvariantCulture) + ">" + hrs.ToString("0.##", CultureInfo.InvariantCulture) + " "); Hours = hrs; }

            int keep = Clamp(KeepHours, MinKeepHours, MaxKeepHours);
            if (keep != KeepHours) { sb.Append("keep_hours " + KeepHours + ">" + keep + " "); KeepHours = keep; }

            if (!Lang.IsKnown(Language)) { sb.Append("language " + Language + ">zh "); Language = "zh"; }

            // 未来时间戳等于静默失效：24 小时更新判断和“距上次清理超过 N 小时”都靠 now - 时间戳，
            // 时间戳跑到未来就永远是负数。旧版本把本地时间当 UTC 写回（ToLocalTime），
            // 每保存一次就 +8 小时，能堆出一个领先好几天的时间；时钟回拨也会造成同样结果。
            DateTime now = DateTime.Now;
            if (LastClean > now)
            {
                sb.Append("last_clean future>now ");
                LastClean = now;
            }
            if (LastUpdateCheck > now)
            {
                sb.Append("last_update_check future>cleared ");
                LastUpdateCheck = DateTime.MinValue;
            }

            NormalizeLog = sb.ToString().Trim();
        }

        private static bool ToBool(string s, bool def)
        {
            if (s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase) || s.Equals("yes", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (s == "0" || s.Equals("false", StringComparison.OrdinalIgnoreCase) || s.Equals("no", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            return def;
        }

        private static int ToInt(string s, int def)
        {
            int v;
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : def;
        }

        private static long ToLong(string s, long def)
        {
            long v;
            return long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : def;
        }

        private static double ToDouble(string s, double def)
        {
            double v;
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : def;
        }

        private static DateTime ToDate(string s)
        {
            DateTime v;
            if (DateTime.TryParseExact(s, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out v))
            {
                return v;
            }
            return DateTime.MinValue;
        }

        private static int Clamp(int v, int min, int max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        private static long ClampL(long v, long min, long max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        private static double ClampD(double v, double min, double max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }
}
