using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace BinTimer
{
    /// <summary>一次清理的结果，含失败归类（权限被拒 / 占用 / 被安全软件拦截）。</summary>
    internal sealed class CleanResult
    {
        public bool Attempted;
        public long Deleted;        // 成功删除的条目数
        public long Denied;         // 访问被拒绝的次数
        public long Busy;           // 被占用等其它失败次数
        public bool Aborted;        // 判定为整体被拦截后提前中止
        public bool Blocked;        // 是否判定为被安全软件拦截
        public string Blocker;      // 拦截者名称（可空）
        public string FirstError;   // 第一条错误信息
        public int ElapsedMs;
        public long Protected;      // 因“最近删除保护”而保留的条目数

        public bool SystemMode;     // 本次是否走了 SYSTEM 权限通道
        public bool SystemOk;       // SYSTEM 通道是否执行成功

        // 单个 SID 目录内的进度，用于“一条都删不掉就提前收手”
        internal long DirDeleted;
        internal long DirDenied;
        internal bool DirBlocked;

        /// <summary>SYSTEM 通道的结果包装（实际删了多少由清理前后统计差值得出）。</summary>
        public static CleanResult ForSystem(bool ok, string message, int elapsedMs)
        {
            CleanResult r = new CleanResult();
            r.Attempted = true;
            r.SystemMode = true;
            r.SystemOk = ok;
            r.ElapsedMs = elapsedMs;
            if (!ok) r.FirstError = message;
            return r;
        }
    }

    /// <summary>
    /// 回收站查询与清空。
    /// 查询走 SHQueryRecycleBin（一次调用拿到全部驱动器合计值）；
    /// 清空走文件系统直删 $Recycle.Bin\&lt;SID&gt; 下的内容：静默、不弹框，
    /// 无权限的项目跳过并计数，若全部被拒则判定为被安全软件拦截并给出名称。
    /// </summary>
    internal static class RecycleBin
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct SHQUERYRBINFO
        {
            public int cbSize;
            public long i64Size;
            public long i64NumItems;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHQueryRecycleBin(string pszRootPath, ref SHQUERYRBINFO pSHQueryRBInfo);

        [DllImport("psapi.dll")]
        private static extern bool EmptyWorkingSet(IntPtr hProcess);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        private const string BinFolderName = "$Recycle.Bin";
        private const int AbortAfterDenied = 8;

        // ---------------- 查询 ----------------

        public static void Query(out long totalBytes, out long totalItems)
        {
            totalBytes = 0;
            totalItems = 0;
            try
            {
                SHQUERYRBINFO info = new SHQUERYRBINFO();
                info.cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO));
                int hr = SHQueryRecycleBin(null, ref info);
                if (hr == 0 && info.i64NumItems > 0)
                {
                    totalBytes = info.i64Size;
                    totalItems = info.i64NumItems;
                }
            }
            catch
            {
            }
        }

        /// <summary>廉价变化指纹：只看各驱动器 $Recycle.Bin\&lt;SID&gt; 的最后写入时间。</summary>
        public static string GetSignature()
        {
            StringBuilder sb = new StringBuilder(64);
            try
            {
                foreach (string binRoot in EnumerateBinRoots())
                {
                    string[] sidDirs;
                    try { sidDirs = Directory.GetDirectories(binRoot); }
                    catch (Exception ex)
                    {
                        // 读不到某个盘的回收站根目录：跳过它，但记下来，
                        // 否则"统计少了一个盘"这件事在日志里完全没有痕迹
                        Log.Warn("list recycle bin root failed (" + binRoot + "): " + ex.Message);
                        continue;
                    }

                    foreach (string sidDir in sidDirs)
                    {
                        try
                        {
                            sb.Append(sidDir).Append('|')
                              .Append(Directory.GetLastWriteTimeUtc(sidDir).Ticks)
                              .Append(';');
                        }
                        catch
                        {
                        }
                    }
                }
            }
            catch
            {
            }
            return sb.ToString();
        }

        // ---------------- 清空 ----------------

        /// <summary>
        /// 静默清空所有驱动器回收站。无声、无进度条、无确认框、无错误弹窗。
        /// keepHours &gt; 0 时，最近这么多小时内被删除的条目会被保留（防误删）。
        /// 被占用 / 无权限的项目直接跳过；若一条都删不掉则判定为被安全软件拦截并提前中止。
        /// planPath 非空时，把本次真正删掉的条目写成清单留痕。
        /// </summary>
        public static CleanResult EmptySilent(double keepHours, string planPath)
        {
            CleanResult r = new CleanResult();
            CleanPlan plan = new CleanPlan();
            Stopwatch sw = Stopwatch.StartNew();
            DateTime cutoff = keepHours > 0 ? DateTime.UtcNow.AddHours(-keepHours) : DateTime.MinValue;

            int sidTotal = 0;
            int sidBlocked = 0;
            foreach (string binRoot in EnumerateBinRoots())
            {
                string[] sidDirs;
                try { sidDirs = Directory.GetDirectories(binRoot); }
                catch (Exception ex)
                {
                    Log.Warn("list recycle bin root failed (" + binRoot + "): " + ex.Message);
                    continue;
                }

                foreach (string sidDir in sidDirs)
                {
                    sidTotal++;
                    r.Attempted = true;
                    r.DirDeleted = 0;
                    r.DirDenied = 0;
                    r.DirBlocked = false;

                    ClearSidDir(sidDir, cutoff, r, plan);

                    // 单个 SID 目录连续 8 次被拒（典型：管理员运行时撞上别的账户的回收站）时，
                    // 以前是 break 掉整次清理并报"被安全软件拦截"，用户自己的条目反而一条没清。
                    // 现在只跳过这一个目录，继续清其余目录；只有全部目录都删不动，才算整体被拦。
                    if (r.DirBlocked) { sidBlocked++; r.DirBlocked = false; }
                }
            }
            r.Aborted = sidTotal > 0 && sidBlocked == sidTotal;

            sw.Stop();
            r.ElapsedMs = (int)sw.ElapsedMilliseconds;
            r.Protected = plan.Protected;

            if (r.Deleted == 0 && r.Denied > 0)
            {
                r.Blocked = true;
                r.Blocker = DetectBlocker();
            }

            WriteText(planPath, PlanText(plan, keepHours, false));
            return r;
        }

        // ---------------- 回收站条目信息（$I 文件） ----------------

        internal sealed class ItemInfo
        {
            public long Size;
            public DateTime DeletedUtc;
            public string OriginalPath;
        }

        /// <summary>本次清理的条目清单（用于 %APPDATA%\BinTimer\lastplan.txt）。</summary>
        internal sealed class CleanPlan
        {
            public readonly List<string> Lines = new List<string>();
            public long TotalBytes;
            public long TotalItems;
            public long Protected;
            /// <summary>缺少 $I 配对、读不到删除时间的「半删残留」条目数。</summary>
            public long Unknown;

            public void Add(ItemInfo info, long fallbackSize)
            {
                long size = info != null ? info.Size : fallbackSize;
                DateTime when = info != null ? info.DeletedUtc.ToLocalTime() : DateTime.Now;
                string name = (info != null && !string.IsNullOrEmpty(info.OriginalPath))
                    ? info.OriginalPath : Lang.T("nameUnknown");
                TotalBytes += size;
                TotalItems++;
                if (Lines.Count < 3000)
                {
                    Lines.Add(when.ToString("MM-dd HH:mm:ss") + "\t" + FormatSize(size) + "\t" + name);
                }
            }

            /// <summary>记录一条读不到删除时间的半删残留（$R 无配对 $I）。</summary>
            public void AddUnknown(long fallbackSize)
            {
                TotalBytes += fallbackSize;
                TotalItems++;
                Unknown++;
                if (Lines.Count < 3000)
                {
                    Lines.Add(DateTime.Now.ToString("MM-dd HH:mm:ss") + "\t" + FormatSize(fallbackSize) +
                        "\t" + Lang.T("nameUnknown") + Lang.T("noDeleteTime"));
                }
            }
        }

        /// <summary>读 $I 文件头：偏移 8 = 原大小，偏移 16 = 删除时间（FILETIME），之后是原路径。</summary>
        private static ItemInfo TryReadInfo(string iPath)
        {
            try
            {
                byte[] buf = new byte[2048];
                int len;
                using (FileStream fs = new FileStream(LongPath(iPath), FileMode.Open,
                    FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    len = fs.Read(buf, 0, buf.Length);
                }

                InfoHeader h = InfoHeaderParser.Parse(buf, len);
                if (h == null) return null;

                ItemInfo info = new ItemInfo();
                info.Size = h.Size;
                info.DeletedUtc = h.DeletedUtc;
                info.OriginalPath = h.OriginalPath;
                return info;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>扫描一个 SID 目录下的 $I 文件，得到 后缀 → 条目信息。</summary>
        private static Dictionary<string, ItemInfo> ReadInfos(string sidDir)
        {
            Dictionary<string, ItemInfo> map = new Dictionary<string, ItemInfo>(StringComparer.OrdinalIgnoreCase);
            string[] files;
            try { files = Directory.GetFiles(sidDir, "$I*"); }
            catch { return map; }

            foreach (string f in files)
            {
                string name = Path.GetFileName(f);
                if (name.Length <= 2) continue;
                ItemInfo info = TryReadInfo(f);
                if (info != null) map[name.Substring(2)] = info;
            }
            return map;
        }

        /// <summary>清空单个 SID 目录的顶层：$I/$R 成对处理，受保护的一对整体跳过。</summary>
        private static void ClearSidDir(string sidDir, DateTime cutoff, CleanResult r, CleanPlan plan)
        {
            Dictionary<string, ItemInfo> infos = ReadInfos(sidDir);

            string[] files = null;
            try { files = Directory.GetFiles(sidDir); }
            catch (Exception ex) { Log.Warn("list recycle bin entry dir failed (" + sidDir + "): " + ex.Message); }

            HashSet<string> guarded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (cutoff != DateTime.MinValue)
            {
                foreach (KeyValuePair<string, ItemInfo> kv in infos)
                {
                    if (kv.Value != null && kv.Value.DeletedUtc >= cutoff) guarded.Add(kv.Key);
                }

                // $I 缺失或解析失败（第三方工具写进回收站、跨系统拷来的目录、文件损坏）时，
                // 这个条目根本不会出现在 infos 里。以前它就等于"没有删除时间"，于是被判成
                // 不在保护期直接删掉——元数据读不到就失去保护，是 fail-open，方向错了。
                // 现在退回用 $R 数据本体的最后写入时间做近似；连时间都不可信就按受保护处理。
                // 代价是这一轮少删几条，下一轮它们仍然会被正常清掉。
                if (files != null)
                {
                    foreach (string f in files)
                    {
                        string name = Path.GetFileName(f);
                        if (name.Length <= 2) continue;
                        if (!name.StartsWith("$R", StringComparison.OrdinalIgnoreCase)) continue;

                        string suffix = name.Substring(2);
                        if (guarded.Contains(suffix)) continue;
                        if (infos.ContainsKey(suffix)) continue;   // 有 $I 的已按真实删除时间判过

                        DateTime approx;
                        try { approx = File.GetLastWriteTimeUtc(f); }
                        catch (Exception ex)
                        {
                            Log.Warn("stat recycle bin data failed (" + f + "): " + ex.Message);
                            guarded.Add(suffix);
                            continue;
                        }

                        if (Policy.IsProtectedWithoutInfo(approx, cutoff)) guarded.Add(suffix);
                    }
                }
            }

            if (files != null)
            {
                foreach (string f in files)
                {
                    if (r.DirBlocked) return;
                    if (IsDesktopIni(f)) continue;

                    string name = Path.GetFileName(f);
                    string suffix = name.Length > 2 ? name.Substring(2) : "";
                    bool isR = name.StartsWith("$R", StringComparison.OrdinalIgnoreCase);
                    bool isI = name.StartsWith("$I", StringComparison.OrdinalIgnoreCase);

                    if ((isR || isI) && guarded.Contains(suffix))
                    {
                        if (isR) plan.Protected++;      // 只按数据本体计一次
                        continue;
                    }

                    long size = 0;
                    try { size = new FileInfo(f).Length; }
                    catch { }

                    if (TryDeleteFile(f, r))
                    {
                        r.Deleted++;
                        r.DirDeleted++;
                        if (isR)
                        {
                            ItemInfo info;
                            infos.TryGetValue(suffix, out info);
                            plan.Add(info, size);
                        }
                    }
                    else if (r.DirDeleted == 0 && r.DirDenied >= AbortAfterDenied)
                    {
                        r.DirBlocked = true;
                        return;
                    }
                }
            }

            string[] subDirs = null;
            try { subDirs = Directory.GetDirectories(sidDir); }
            catch { }

            if (subDirs != null)
            {
                foreach (string sub in subDirs)
                {
                    if (r.DirBlocked) return;

                    string name = Path.GetFileName(sub);
                    string suffix = name.Length > 2 ? name.Substring(2) : "";
                    bool isR = name.StartsWith("$R", StringComparison.OrdinalIgnoreCase);

                    if (isR && guarded.Contains(suffix))
                    {
                        plan.Protected++;
                        continue;
                    }

                    bool isLink = false;
                    try { isLink = (File.GetAttributes(sub) & FileAttributes.ReparsePoint) != 0; }
                    catch { }

                    if (!isLink) ClearTree(sub, r);

                    if (TryDeleteDirectory(sub, r))
                    {
                        r.Deleted++;
                        r.DirDeleted++;
                        if (isR)
                        {
                            ItemInfo info;
                            infos.TryGetValue(suffix, out info);
                            plan.Add(info, 0);
                        }
                    }
                    else if (r.DirDeleted == 0 && r.DirDenied >= AbortAfterDenied)
                    {
                        r.DirBlocked = true;
                        return;
                    }
                }
            }
        }

        // ---------------- 清单文本 / 试运行 ----------------

        private static string PlanText(CleanPlan plan, double keepHours, bool dryRun)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(Lang.T(dryRun ? "planDry" : "planClean"));
            sb.AppendLine(Lang.F("planTime", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));

            StringBuilder head = new StringBuilder();
            head.Append(Lang.F("planHead", FormatSize(plan.TotalBytes), plan.TotalItems));
            if (plan.Protected > 0)
            {
                head.Append(Lang.F("planKept", plan.Protected, keepHours.ToString("0.#")));
            }
            if (plan.Unknown > 0)
            {
                head.Append(Lang.F("planUnknown", plan.Unknown));
            }
            sb.AppendLine(head.ToString());
            sb.AppendLine(new string('-', 46));
            if (plan.Lines.Count == 0)
            {
                sb.AppendLine(Lang.T("planEmpty"));
            }
            else
            {
                foreach (string line in plan.Lines) sb.AppendLine(line);
                if (plan.TotalItems > plan.Lines.Count)
                {
                    sb.AppendLine(Lang.F("planMore", plan.TotalItems - plan.Lines.Count));
                }
            }
            return sb.ToString();
        }

        /// <summary>试运行：只枚举不删除，返回清单文本。</summary>
        public static string Preview(double keepHours)
        {
            CleanPlan plan = new CleanPlan();
            DateTime cutoff = keepHours > 0 ? DateTime.UtcNow.AddHours(-keepHours) : DateTime.MinValue;

            foreach (string binRoot in EnumerateBinRoots())
            {
                string[] sidDirs;
                try { sidDirs = Directory.GetDirectories(binRoot); }
                catch (Exception ex)
                {
                    Log.Warn("list recycle bin root failed (" + binRoot + "): " + ex.Message);
                    continue;
                }

                foreach (string sidDir in sidDirs)
                {
                    Dictionary<string, ItemInfo> infos = ReadInfos(sidDir);
                    foreach (KeyValuePair<string, ItemInfo> kv in infos)
                    {
                        ItemInfo info = kv.Value;
                        if (info == null) continue;

                        // 只统计数据本体（$R）还在的条目，与真正清理时的颗粒度保持一致
                        string rPath = Path.Combine(sidDir, "$R" + kv.Key);
                        bool hasData = false;
                        try { hasData = File.Exists(rPath) || Directory.Exists(rPath); }
                        catch { }
                        if (!hasData) continue;

                        if (cutoff != DateTime.MinValue && info.DeletedUtc >= cutoff)
                        {
                            plan.Protected++;
                            continue;
                        }
                        plan.Add(info, info.Size);
                    }

                    // 半删残留：$R 存在但没有配对 $I、读不到删除时间的条目，单独标注
                    string[] rFiles;
                    try { rFiles = Directory.GetFiles(sidDir, "$R*"); }
                    catch { rFiles = null; }
                    if (rFiles != null)
                    {
                        foreach (string r in rFiles)
                        {
                            string rn = Path.GetFileName(r);
                            string suffix = rn.Length > 2 ? rn.Substring(2) : "";
                            if (infos.ContainsKey(suffix)) continue;
                            long size = 0;
                            try { size = new FileInfo(r).Length; }
                            catch { }
                            plan.AddUnknown(size);
                        }
                    }
                }
            }
            return PlanText(plan, keepHours, true);
        }

        private static void WriteText(string path, string text)
        {
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(path, text, new UTF8Encoding(true));
            }
            catch
            {
            }
        }

        /// <summary>递归清空目录内容（保留目录本身）。</summary>
        internal static long ClearTree(string dir, CleanResult r)
        {
            long removed = 0;
            if (r != null && r.Aborted) return 0;

            string[] files = null;
            try { files = Directory.GetFiles(dir); }
            catch (Exception ex) { Log.Warn("list recycle bin dir failed (" + dir + "): " + ex.Message); }

            if (files != null)
            {
                foreach (string f in files)
                {
                    if (r != null && r.DirBlocked) return removed;
                    if (IsDesktopIni(f)) continue;

                    bool ok = TryDeleteFile(f, r);
                    if (ok)
                    {
                        removed++;
                        if (r != null) { r.Deleted++; r.DirDeleted++; }
                    }
                    else if (r != null && r.DirDeleted == 0 && r.DirDenied >= AbortAfterDenied)
                    {
                        r.DirBlocked = true;
                        return removed;
                    }
                }
            }

            string[] subDirs = null;
            try { subDirs = Directory.GetDirectories(dir); }
            catch { }

            if (subDirs != null)
            {
                foreach (string sub in subDirs)
                {
                    if (r != null && r.DirBlocked) return removed;

                    bool isLink = false;
                    try { isLink = (File.GetAttributes(sub) & FileAttributes.ReparsePoint) != 0; }
                    catch { }

                    if (!isLink)
                    {
                        removed += ClearTree(sub, r);
                    }

                    bool ok = TryDeleteDirectory(sub, r);
                    if (ok)
                    {
                        removed++;
                        if (r != null) { r.Deleted++; r.DirDeleted++; }
                    }
                    else if (r != null && r.DirDeleted == 0 && r.DirDenied >= AbortAfterDenied)
                    {
                        r.DirBlocked = true;
                        return removed;
                    }
                }
            }

            return removed;
        }

        private static bool TryDeleteFile(string path, CleanResult r)
        {
            try
            {
                FileAttributes attrs = File.GetAttributes(path);
                if ((attrs & (FileAttributes.ReadOnly | FileAttributes.Hidden | FileAttributes.System)) != 0)
                {
                    File.SetAttributes(path, FileAttributes.Normal);
                }
            }
            catch
            {
            }

            try
            {
                File.Delete(LongPath(path));
                return true;
            }
            catch (UnauthorizedAccessException ex)
            {
                if (r != null) { r.Denied++; r.DirDenied++; if (r.FirstError == null) r.FirstError = ex.Message; }
                return false;
            }
            catch (IOException ex)
            {
                if (r != null) { r.Busy++; if (r.FirstError == null) r.FirstError = ex.Message; }
                return false;
            }
            catch (Exception ex)
            {
                if (r != null) { r.Busy++; if (r.FirstError == null) r.FirstError = ex.Message; }
                return false;
            }
        }

        private static bool TryDeleteDirectory(string path, CleanResult r)
        {
            try
            {
                FileAttributes attrs = File.GetAttributes(path);
                if ((attrs & (FileAttributes.ReadOnly | FileAttributes.Hidden | FileAttributes.System)) != 0)
                {
                    File.SetAttributes(path, FileAttributes.Normal);
                }
            }
            catch
            {
            }

            try
            {
                Directory.Delete(LongPath(path), false);
                return true;
            }
            catch (UnauthorizedAccessException ex)
            {
                if (r != null) { r.Denied++; r.DirDenied++; if (r.FirstError == null) r.FirstError = ex.Message; }
                return false;
            }
            catch (IOException ex)
            {
                if (r != null) { r.Busy++; if (r.FirstError == null) r.FirstError = ex.Message; }
                return false;
            }
            catch (Exception ex)
            {
                if (r != null) { r.Busy++; if (r.FirstError == null) r.FirstError = ex.Message; }
                return false;
            }
        }

        private static bool IsDesktopIni(string path)
        {
            try
            {
                string name = Path.GetFileName(path);
                return string.Equals(name, "desktop.ini", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static IEnumerable<string> EnumerateBinRoots()
        {
            DriveInfo[] drives;
            try { drives = DriveInfo.GetDrives(); }
            catch { yield break; }

            foreach (DriveInfo di in drives)
            {
                string path = null;
                try
                {
                    if (!di.IsReady) continue;
                    path = Path.Combine(di.RootDirectory.FullName, BinFolderName);
                }
                catch
                {
                    continue;
                }

                bool exists = false;
                try { exists = Directory.Exists(path); }
                catch { }

                if (exists) yield return path;
            }
        }

        /// <summary>超长路径加 \\?\ 前缀，避免 260 字符限制。</summary>
        private static string LongPath(string path)
        {
            if (path.StartsWith(@"\\?\", StringComparison.Ordinal)) return path;
            if (path.Length < 240) return path;
            if (path.StartsWith(@"\\", StringComparison.Ordinal)) return @"\\?\UNC\" + path.Substring(2);
            return @"\\?\" + path;
        }

        /// <summary>猜测是哪个安全软件拦住了删除（仅用于给出提示文案）。</summary>
        public static string DetectBlocker()
        {
            if (Proc("ZhuDongFangYu") || Proc("360tray") || Proc("360Safe")) return Lang.T("av360");
            if (Proc("QQPCTray") || Proc("QQPCRTP") || Proc("QMDL")) return Lang.T("avTencent");
            if (Proc("HipsTray") || Proc("HipsDaemon") || Proc("wsctrl")) return Lang.T("avHuorong");
            if (Proc("kxetray") || Proc("kxescore")) return Lang.T("avKingsoft");
            if (Proc("MsMpEng")) return "Windows Defender";
            return null;
        }

        private static bool Proc(string name)
        {
            try { return Process.GetProcessesByName(name).Length > 0; }
            catch { return false; }
        }

        /// <summary>把闲置内存还给系统，让常驻内存降到最低。</summary>
        public static void TrimWorkingSet()
        {
            try { EmptyWorkingSet(GetCurrentProcess()); }
            catch { }
        }

        public static string FormatSize(double bytes)
        {
            if (bytes < 1024) return bytes.ToString("0") + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024d).ToString("0.0") + " KB";
            if (bytes < 1024d * 1024 * 1024) return (bytes / 1024d / 1024).ToString("0.0") + " MB";
            return (bytes / 1024d / 1024 / 1024).ToString("0.00") + " GB";
        }

        public static string FormatCount(long n)
        {
            return n.ToString("#,##0") + " " + Lang.T("unitItems");
        }
    }
}
