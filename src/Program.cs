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
        private const string MutexName = @"Local\BinTimer_SingleInstance_7c1f";
        private const string ActivateEvent = @"Local\BinTimer_Activate_7c1f";
        private const string QuitEvent = @"Local\BinTimer_Quit_7c1f";

        [STAThread]
        private static void Main(string[] args)
        {
            // 命令行模式（--dry-run/--update-check/--sysclean 等）不走托盘，必须先把语言准备好，
            // 否则清单、错误弹窗会固定成中文。
            Lang.Set(Config.Load().Language);

            // 启动自检：每条文案都得有九种译文。缺一条只写日志、不拦住启动——
            // 少一句话不该让托盘程序直接打不开。
            try { Lang.Validate(); }
            catch (Exception ex) { Log.Error(ex); }

            // 下列模式都必须在单实例互斥体之前处理，否则会被主实例挡住。
            if (args != null && args.Length > 0)
            {
                double keep = ArgHours(args, 1);

                // 让已在运行的托盘实例正常退出（走 ExitApp，而不是 taskkill）：
                // 脚本化重装、发版前清理驻留进程、以及"退出后无残留"的自动验证都用这一条。
                if (string.Equals(args[0], "--quit", StringComparison.OrdinalIgnoreCase))
                {
                    Environment.ExitCode = QuitRunningInstance();
                    return;
                }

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

                // 导出诊断包（无界面）：成功打印 zip 路径，1=失败。远程排障时让用户跑这一条即可
                if (string.Equals(args[0], "--diag", StringComparison.OrdinalIgnoreCase))
                {
                    string derr;
                    string zip = Diagnostics.Export(out derr);
                    try { Console.WriteLine(zip ?? (Lang.F("msgDiagFail", derr))); }
                    catch
                    {
                    }
                    if (zip != null) Diagnostics.WritePathFile(zip);
                    Environment.ExitCode = zip != null ? 0 : 1;
                    return;
                }
            }

            // 第二个实例不再「什么都没发生」地退出：第一个实例监听这个事件，收到就把设置面板叫到前面。
            // 名字带固定后缀，避免和别的程序撞。
            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            using (EventWaitHandle activate = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEvent))
            using (EventWaitHandle quit = new EventWaitHandle(false, EventResetMode.AutoReset, QuitEvent))
            {
                if (!createdNew)
                {
                    // 已经有实例在跑：把「再点一次图标」变成「把窗口叫回来」
                    try { activate.Set(); }
                    catch { }
                    return;
                }

                // UI 线程没有兜底异常处理时，一个空引用就会让托盘图标直接消失、日志里什么都没有。
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    Log.Error(e.Exception);
                    try
                    {
                        MessageBox.Show(Lang.F("msgCrash", e.Exception.Message), "BinTimer",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    catch
                    {
                    }
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
                {
                    Log.Error(e.ExceptionObject as Exception ?? new Exception("unhandled exception (non-Exception)"));
                };

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                // 进程内只读一次系统 DPI，之后所有界面按它等比放大（96 DPI 下系数为 1，界面不变）
                Ui.UseScreenDpi();
                TrayContext ctx = new TrayContext();
                ctx.WatchActivate(activate);
                ctx.WatchQuit(quit);
                Application.Run(ctx);
            }
        }

        /// <summary>
        /// 向已驻留的实例发退出信号，并等它真的退掉。
        /// 返回 0 = 进程已退出，1 = 没有实例或发信号失败，2 = 信号发出但进程仍在。
        /// </summary>
        private static int QuitRunningInstance()
        {
            try
            {
                using (Mutex probe = Mutex.OpenExisting(MutexName)) { }   // 名字存在即说明有实例
            }
            catch
            {
                return 1;
            }

            try
            {
                using (EventWaitHandle quit = EventWaitHandle.OpenExisting(QuitEvent)) { quit.Set(); }
            }
            catch
            {
                return 1;
            }

            // 等它把托盘图标和定时器收干净：脚本紧接着删目录时才不会撞上"文件被占用"
            for (int i = 0; i < 40; i++)
            {
                Thread.Sleep(100);
                try
                {
                    using (Mutex probe = Mutex.OpenExisting(MutexName)) { }
                }
                catch
                {
                    return 0;
                }
            }
            return 2;
        }

        /// <summary>取第 index 个参数里的“小时”，缺省时回落到配置。</summary>
        private static double ArgHours(string[] args, int index)
        {
            if (args != null && args.Length > index)
            {
                double v;
                if (double.TryParse(args[index], NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v >= 0)
                {
                    // 命令行也得守上限：--sysclean 99999 会让 worker 保护到永远、一条都删不掉，
                    // 而且表面成功返回，用户完全看不出参数被当成了天文数字。
                    if (v > Config.MaxKeepHours)
                    {
                        Log.Warn("keep hours argument clamped: " + v + " -> " + Config.MaxKeepHours);
                        v = Config.MaxKeepHours;
                    }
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
                if (probe.HasUpdate && !string.IsNullOrEmpty(probe.Info.Notes))
                {
                    sb.AppendLine(Lang.F("chkNotes", probe.Info.Notes.Replace("\r\n", " / ").Replace("\n", " / ")));
                }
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

        private static void RunDryRun(double keepHours)
        {
            try
            {
                string text = RecycleBin.Preview(keepHours);
                File.WriteAllText(Config.PreviewPath, text, new System.Text.UTF8Encoding(true));

                ProcessStartInfo psi = new ProcessStartInfo("notepad.exe", "\"" + Config.PreviewPath + "\"");
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                // 以前这里全吞：清单生成失败时双击 --dry-run 毫无反应，也查不到原因
                Log.Warn("dry run failed: " + ex.Message);
            }
        }
    }
}
