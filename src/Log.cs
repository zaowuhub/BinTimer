using System;
using System.IO;
using System.Text;

namespace BinTimer
{
    /// <summary>
    /// 调试日志：把告警和异常追加到 %APPDATA%\BinTimer\debug.log，
    /// 便于排查「被占用 / 无权限 / 更新失败」等问题；正常清理记录走 History，不混在这里。
    /// 所有写入失败都静默，绝不影响主流程。文件上限 256 KB，超出只保留尾部。
    /// </summary>
    internal static class Log
    {
        private const long MaxBytes = 256 * 1024;

        public static string FilePath
        {
            get { return Path.Combine(Config.ConfigDir, "debug.log"); }
        }

        /// <summary>记录一条告警。</summary>
        public static void Warn(string message)
        {
            Write("WARN", message);
        }

        /// <summary>记录一条普通信息（正常流程的关键节点，例如导出诊断包成功）。</summary>
        public static void Info(string message)
        {
            Write("INFO", message);
        }

        /// <summary>记录一条异常（含类型与堆栈）。</summary>
        public static void Error(Exception ex)
        {
            if (ex == null) return;
            Write("ERROR", ex.GetType().Name + ": " + ex.Message + Environment.NewLine + ex.StackTrace);
        }

        private static void Write(string level, string message)
        {
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\t" + level + "\t" +
                          (message ?? "").Replace("\r", " ").Replace("\n", " | ") + Environment.NewLine;

            // 托盘进程、更新子进程、管理员中间层可能同时写同一个文件：
            // 只靠 FileShare 不够——两个进程各自 seek 到末尾再写，会互相覆盖（实测 500 行只落地 493 行，
            // 还有一行被拼坏）。用本机命名互斥体把「截断检查 + 追加」整段串行化。
            bool owned = false;
            System.Threading.Mutex gate = null;
            try
            {
                Directory.CreateDirectory(Config.ConfigDir);
                gate = new System.Threading.Mutex(false, @"Local\BinTimer.DebugLog");
                try { owned = gate.WaitOne(300); }
                catch (System.Threading.AbandonedMutexException) { owned = true; }
                if (!owned) return;   // 等不到锁就放弃这一条，绝不阻塞主流程

                Trim();
                EnsureBom();
                AppendLine(line);
            }
            catch
            {
                // 日志写失败不影响程序运行
            }
            finally
            {
                if (owned)
                {
                    try { gate.ReleaseMutex(); }
                    catch { }
                }
                if (gate != null)
                {
                    try { gate.Dispose(); }
                    catch { }
                }
            }
        }

        /// <summary>超过 256 KB 就只保留后半段（在写锁内调用）。</summary>
        private static void Trim()
        {
            if (!File.Exists(FilePath)) return;
            FileInfo fi = new FileInfo(FilePath);
            if (fi.Length <= MaxBytes) return;

            string[] all = File.ReadAllLines(FilePath, Encoding.UTF8);
            int keep = Math.Max(0, all.Length / 2);
            string[] tail = new string[all.Length - keep];
            Array.Copy(all, keep, tail, 0, tail.Length);
            // 重写时保留 BOM，免得记事本/PowerShell 5.1 又把中文当 ANSI 读成乱码
            File.WriteAllLines(FilePath, tail, new UTF8Encoding(true));
        }

        /// <summary>
        /// 老日志是不带 BOM 的 UTF-8：记事本还行，PowerShell 5.1 的 Get-Content 会按 ANSI 解成乱码。
        /// 这里一次性补上 BOM（内容按 UTF-8 重新写一遍），之后追加就一直带着。
        /// </summary>
        private static void EnsureBom()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                FileInfo fi = new FileInfo(FilePath);
                if (fi.Length < 3) return;

                using (FileStream fs = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (fs.ReadByte() == 0xEF && fs.ReadByte() == 0xBB && fs.ReadByte() == 0xBF) return;
                }

                File.WriteAllText(FilePath, File.ReadAllText(FilePath, Encoding.UTF8), new UTF8Encoding(true));
            }
            catch
            {
                // 迁移失败就继续用无 BOM 写，不影响功能
            }
        }

        private static void AppendLine(string line)
        {
            for (int attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    // 文件头带 BOM：Windows 记事本和 PowerShell 5.1 的 Get-Content 才会按 UTF-8 读，
                    // 否则中文告警会显示成乱码（排障时正好要读的就是这些中文行）。
                    bool fresh = !File.Exists(FilePath) || new FileInfo(FilePath).Length == 0;
                    using (FileStream fs = new FileStream(FilePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
                    using (StreamWriter w = new StreamWriter(fs, new UTF8Encoding(fresh)))
                    {
                        w.Write(line);
                    }
                    return;
                }
                catch (IOException)
                {
                    System.Threading.Thread.Sleep(40);
                }
            }
        }
    }
}
