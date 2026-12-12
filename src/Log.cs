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

        /// <summary>记录一条异常（含类型与堆栈）。</summary>
        public static void Error(Exception ex)
        {
            if (ex == null) return;
            Write("ERROR", ex.GetType().Name + ": " + ex.Message + Environment.NewLine + ex.StackTrace);
        }

        private static void Write(string level, string message)
        {
            try
            {
                Directory.CreateDirectory(Config.ConfigDir);
                string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\t" + level + "\t" +
                              (message ?? "").Replace("\r", " ").Replace("\n", " | ") + Environment.NewLine;

                if (File.Exists(FilePath))
                {
                    FileInfo fi = new FileInfo(FilePath);
                    if (fi.Length > MaxBytes)
                    {
                        string[] all = File.ReadAllLines(FilePath, Encoding.UTF8);
                        int keep = Math.Max(0, all.Length / 2);
                        string[] tail = new string[all.Length - keep];
                        Array.Copy(all, keep, tail, 0, tail.Length);
                        File.WriteAllLines(FilePath, tail, new UTF8Encoding(false));
                    }
                }

                File.AppendAllText(FilePath, line, new UTF8Encoding(false));
            }
            catch
            {
                // 日志写失败不影响程序运行
            }
        }
    }
}
