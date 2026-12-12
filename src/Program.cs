using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace BinTimer
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            // 命令行模式（--dry-run/--update-check/--sysclean 等）不走托盘，必须先把语言准备好，
            // 否则清单、错误弹窗会固定成中文。
            Lang.Set(Config.Load().Language);

            // 下列模式都必须在单实例互斥体之前处理，否则会被主实例挡住。
            if (args != null && args.Length > 0)
            {
                double keep = ArgHours(args, 1);

                // 计划任务以 SYSTEM 身份拉起，真正执行删除；第 3 个参数是界面语言（SYSTEM 读不到用户配置）
                if (string.Equals(args[0], SystemClean.WorkerArg, StringComparison.OrdinalIgnoreCase))
                {
                    if (args.Length > 2) Lang.Set(args[2]);
                    Environment.ExitCode = SystemClean.RunWorker(keep);
                    return;
                }

                // 管理员中间层：注册并运行 SYSTEM 计划任务
                if (string.Equals(args[0], "--sysclean", StringComparison.OrdinalIgnoreCase))
                {
                    Environment.ExitCode = SystemClean.RunChild(keep);
                    return;
                }

                // 试运行：只列出会被清理的条目，不删除任何文件
                if (string.Equals(args[0], "--dry-run", StringComparison.OrdinalIgnoreCase))
                {
                    RunDryRun(keep);
                    return;
                }

                // 只查更新、不弹窗：结果写到配置目录的 update-check.txt（脚本/自测用）
                if (string.Equals(args[0], "--update-check", StringComparison.OrdinalIgnoreCase))
                {
                    Environment.ExitCode = RunUpdateCheck();
                    return;
                }

                // 静默更新：查到新版就下载、校验、替换、重启，全程无界面（可用于计划任务自动升级）
                if (string.Equals(args[0], "--update-apply", StringComparison.OrdinalIgnoreCase))
                {
                    Environment.ExitCode = RunUpdateApply();
                    return;
                }
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\BinTimer_SingleInstance_7c1f", out createdNew))
            {
                if (!createdNew)
                {
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayContext());
            }
        }

        /// <summary>取第 index 个参数里的“小时”，缺省时回落到配置。</summary>
        private static double ArgHours(string[] args, int index)
        {
            if (args != null && args.Length > index)
            {
                double v;
                if (double.TryParse(args[index], NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v >= 0)
                {
                    return v;
                }
            }
            return Config.Load().EffectiveKeepHours;
        }

        /// <summary>命令行自检：把检查结果落盘，不发任何弹窗。0=已最新/有新版，1=检查失败。</summary>
        private static int RunUpdateCheck()
        {
            string err = null;
            UpdateProbe probe = null;
            try
            {
                probe = Updater.Probe(out err);
            }
            catch (Exception ex)
            {
                err = ex.Message;
            }

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine(Lang.F("chkTitle", Updater.CurrentText));
            sb.AppendLine(Lang.F("chkTime", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
            if (probe != null)
            {
                sb.AppendLine(Lang.F("chkLatest", Updater.Short(probe.Info.Version)));
                sb.AppendLine(Lang.F("chkSize", probe.Info.Size));
                sb.AppendLine("SHA256: " + probe.Info.Sha256);
                sb.AppendLine(Lang.F("chkUrls", string.Join(" | ", probe.Info.Urls)));
                sb.AppendLine(Lang.F("chkManifest", probe.ManifestUrl));
                sb.AppendLine(Lang.F("chkResult", Lang.T(probe.HasUpdate ? "chkHasUpdate" : "chkUpToDate")));
            }
            else
            {
                sb.AppendLine(Lang.F("chkResult", Lang.T("chkFailed")));
                sb.AppendLine(err);
            }

            string text = sb.ToString();
            try
            {
                File.WriteAllText(Path.Combine(Config.ConfigDir, "update-check.txt"), text, new System.Text.UTF8Encoding(true));
            }
            catch
            {
            }
            try { Console.WriteLine(text); }
            catch
            {
            }
            return probe != null ? 0 : 1;
        }

        /// <summary>静默更新：下载 → 校验 → 替换 → 重启。0=成功或已最新，1=失败。</summary>
        private static int RunUpdateApply()
        {
            System.Text.StringBuilder log = new System.Text.StringBuilder();
            log.AppendLine(Lang.F("updHead", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
            log.AppendLine(Lang.F("updCurrent", Updater.CurrentText));

            string err = null;
            UpdateProbe probe = null;
            try { probe = Updater.Probe(out err); }
            catch (Exception ex) { err = ex.Message; }

            int code;
            if (probe == null)
            {
                log.AppendLine(Lang.F("updFailed", err));
                code = 1;
            }
            else if (!probe.HasUpdate)
            {
                log.AppendLine(Lang.F("updLatest", Updater.Short(probe.Info.Version)));
                code = 0;
            }
            else
            {
                log.AppendLine(Lang.F("updFound", Updater.Short(probe.Info.Version)));
                string file = null;
                bool ok = false;
                try { ok = Updater.Download(probe.Info, out file, out err); }
                catch (Exception ex) { err = ex.Message; }

                if (!ok)
                {
                    log.AppendLine(Lang.F("updDownloadFail", err));
                    code = 1;
                }
                else
                {
                    log.AppendLine(Lang.F("updDownloaded", file));
                    string aerr;
                    bool applied = Updater.Apply(file, out aerr);
                    log.AppendLine(applied ? Lang.T("updApplyOk") : Lang.F("updApplyFail", aerr));
                    code = applied ? 0 : 1;
                }
            }

            try
            {
                File.AppendAllText(Path.Combine(Config.ConfigDir, "update-apply.log"),
                    log.ToString() + Environment.NewLine, new System.Text.UTF8Encoding(true));
            }
            catch
            {
            }
            try { Console.WriteLine(log.ToString()); }
            catch
            {
            }
            return code;
        }

        private static void RunDryRun(double keepHours)        {
            try
            {
                string text = RecycleBin.Preview(keepHours);
                File.WriteAllText(Config.PreviewPath, text, new System.Text.UTF8Encoding(true));

                ProcessStartInfo psi = new ProcessStartInfo("notepad.exe", "\"" + Config.PreviewPath + "\"");
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch
            {
            }
        }
    }
}
