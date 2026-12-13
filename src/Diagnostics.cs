using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Windows.Forms;

namespace BinTimer
{
    /// <summary>
    /// 导出诊断包：把版本信息、配置、清理记录、调试日志打成一个 zip，方便反馈问题时直接附上。
    /// 只读用户自己的文件，不联网、不改任何设置。
    /// </summary>
    internal static class Diagnostics
    {
        /// <summary>成功返回 zip 的完整路径；失败返回 null 并带出错误信息。</summary>
        public static string Export(out string error)
        {
            error = null;
            string tempDir = null;
            try
            {
                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                tempDir = Path.Combine(Path.GetTempPath(), "BinTimer-diag-" + stamp);
                Directory.CreateDirectory(tempDir);

                File.WriteAllText(Path.Combine(tempDir, "system.txt"), SystemInfo(), new UTF8Encoding(false));

                string[] files = { "config.ini", "history.log", "debug.log", "lastplan.txt", "plan-preview.txt", "sysclean.log", "update-check.txt", "update-apply.log" };
                foreach (string name in files)
                {
                    string src = Path.Combine(Config.ConfigDir, name);
                    if (!File.Exists(src)) continue;
                    try { File.Copy(src, Path.Combine(tempDir, name), true); }
                    catch (Exception ex) { Log.Warn("diagnostics copy " + name + ": " + ex.Message); }
                }

                // 桌面可能被组策略 / OneDrive 重定向到不可写位置，退到 %TEMP% 仍然给出文件
                string zipName = "BinTimer-diagnostics-" + stamp + ".zip";
                string zip = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), zipName);
                try
                {
                    if (File.Exists(zip)) File.Delete(zip);
                    ZipFile.CreateFromDirectory(tempDir, zip, CompressionLevel.Optimal, false);
                }
                catch (Exception ex)
                {
                    Log.Warn("diagnostics desktop export failed, falling back to temp: " + ex.Message);
                    zip = Path.Combine(Path.GetTempPath(), zipName);
                    if (File.Exists(zip)) File.Delete(zip);
                    ZipFile.CreateFromDirectory(tempDir, zip, CompressionLevel.Optimal, false);
                }

                Log.Info("diagnostics exported: " + zip);
                return zip;
            }
            catch (Exception ex)
            {
                Log.Error(ex);
                error = ex.Message;
                return null;
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempDir))
                {
                    try { Directory.Delete(tempDir, true); }
                    catch { }
                }
            }
        }

        /// <summary>最近一次导出成功的 zip 路径落盘，给脚本/批处理读。</summary>
        public static string PathFilePath
        {
            get { return Path.Combine(Config.ConfigDir, "diagnostics-path.txt"); }
        }

        /// <summary>
        /// 程序是 GUI 子系统的 exe：从快捷方式/批处理里跑时没有控制台，Console 输出经常看不到，
        /// 脚本也未必接得住。所以把路径再写一份固定文件，读它最稳。
        /// </summary>
        public static void WritePathFile(string zip)
        {
            try
            {
                Directory.CreateDirectory(Config.ConfigDir);
                File.WriteAllText(PathFilePath, zip, new UTF8Encoding(true));
            }
            catch
            {
            }
        }

        /// <summary>版本 / 系统 / 配置摘要，纯文本一行一条，方便贴到 issue 里。</summary>
        private static string SystemInfo()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("BinTimer diagnostics");
            sb.AppendLine("time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss zzz"));
            sb.AppendLine("version: " + Updater.CurrentText);
            sb.AppendLine("exe: " + Application.ExecutablePath);

            try
            {
                sb.AppendLine("os: " + Environment.OSVersion.VersionString + " (" + (Environment.Is64BitOperatingSystem ? "x64" : "x86") + ")");
                sb.AppendLine("clr: " + Environment.Version);
            }
            catch { }

            sb.AppendLine("elevated: " + (SystemClean.IsElevated ? "yes" : "no"));
            sb.AppendLine("language: " + Lang.Code);
            sb.AppendLine("blocker: " + (RecycleBin.DetectBlocker() ?? "none"));

            try
            {
                Config c = Config.Load();
                sb.AppendLine("config: " + Config.ConfigPath);
                sb.AppendLine("enabled: " + c.Enabled + "  interval: " + c.CheckIntervalSec + "s");
                sb.AppendLine("rule_size: " + c.RuleSize + "  size_mb: " + c.SizeMB);
                sb.AppendLine("rule_count: " + c.RuleCount + "  count: " + c.Count);
                sb.AppendLine("rule_time: " + c.RuleTime + "  hours: " + c.Hours);
                sb.AppendLine("keep_recent: " + c.KeepRecent + "  keep_hours: " + c.KeepHours);
                sb.AppendLine("admin_clean: " + c.SystemMode + "  auto_update: " + c.AutoUpdate);
                sb.AppendLine("last_clean: " + (c.LastClean == DateTime.MinValue ? "never" : c.LastClean.ToString("yyyy-MM-dd HH:mm:ss")));
            }
            catch (Exception ex)
            {
                sb.AppendLine("config: <failed> " + ex.Message);
            }

            try
            {
                // 自启有两种落地方式，诊断包要说清是哪一种：run key 拉起来的不是管理员，
                // 只有 scheduled task 才能让自动清理不弹 UAC
                string asMode = AutoStart.TaskReady() ? "scheduled task (highest)"
                              : (AutoStart.IsEnabled() ? "run key" : "off");
                sb.AppendLine("autostart: " + asMode);
            }
            catch { }

            return sb.ToString();
        }
    }
}
