using System;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace BinTimer
{
    /// <summary>
    /// 以 SYSTEM 权限清空回收站（高级选项）。
    /// 背景：部分安全软件（360 主动防御等）按进程信任度拦截对 $Recycle.Bin 的删除，
    /// 普通管理员进程一律“拒绝访问”，只有 SYSTEM 身份能删。
    /// 做法：
    ///   1. 普通进程 → runas 拉起 BinTimer.exe --sysclean（管理员）；
    ///   2. 管理员进程 → 注册一次性 SYSTEM 计划任务，动作为 --sysclean-worker，运行后等结果；
    ///   3. SYSTEM 进程 → 直接调用 RecycleBin.EmptySilent() 真正删除（删除逻辑只有一份）；
    ///   4. 结束后删除计划任务与临时脚本。
    /// </summary>
    internal static class SystemClean
    {
        private const string TaskName = "BinTimerSystemClean";
        public const string WorkerArg = "--sysclean-worker";
        private const string LogFile = "sysclean.log";

        public static bool IsElevated
        {
            get
            {
                try
                {
                    using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                    {
                        return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
                    }
                }
                catch
                {
                    return false;
                }
            }
        }

        private static string WindowsDir
        {
            get { return Environment.GetFolderPath(Environment.SpecialFolder.Windows); }
        }

        /// <summary>worker 把结果写在这里，管理员进程读它判断成败。</summary>
        private static string ResultPath
        {
            get { return Path.Combine(Path.Combine(WindowsDir, "Temp"), "BinTimerSysClean.result"); }
        }

        /// <summary>worker 以 SYSTEM 身份写入的清单，管理员进程读走后复制到用户目录。</summary>
        private static string WorkerPlanPath
        {
            get { return Path.Combine(Path.Combine(WindowsDir, "Temp"), "BinTimerSysClean.plan"); }
        }

        private static string LogPath
        {
            get { return Path.Combine(Config.ConfigDir, LogFile); }
        }

        private static string Schtasks
        {
            get { return Path.Combine(Path.Combine(WindowsDir, "System32"), "schtasks.exe"); }
        }

        // ---------------- SYSTEM 侧：真正干活 ----------------

        /// <summary>BinTimer.exe --sysclean-worker [小时]：以 SYSTEM 身份跑一次清空，再把结果写盘。</summary>
        public static int RunWorker(double keepHours)
        {
            // 先写一个「已开工」占位：主进程靠它区分「worker 还在删」和「根本没起来」，
            // 否则大回收站清理到一半，主进程会把还在跑当成失败。
            try { File.WriteAllText(ResultPath, "RUNNING", new UTF8Encoding(false)); }
            catch (Exception ex) { Log.Warn("write RUNNING placeholder failed: " + ex.Message); }

            string text;
            try
            {
                CleanResult r = RecycleBin.EmptySilent(keepHours, WorkerPlanPath);
                // Protected>0 只说明“有东西被保护”，不能当成成功：360 拦掉 3 条、保护 116 条时，
                // 原来的 OR 就凑出一个假 OK，主进程当成清理正常，用户完全看不出被拦。
                // 判据只有两条：没被判拦截，且不是“一条没删成还全是拒绝访问”。
                bool ok = !r.Blocked && !(r.Deleted == 0 && r.Denied > 0);
                text = (ok ? "OK" : "FAIL") + "|" + r.Deleted + "|" + r.Denied + "|" + r.Busy + "|" +
                       r.ElapsedMs + "|" + (r.Blocker ?? "") + "|" + (r.FirstError ?? "") + "|" + r.Protected;
            }
            catch (Exception ex)
            {
                text = "FAIL|0|0|0|0||" + ex.Message + "|0";
            }

            try
            {
                File.WriteAllText(ResultPath, text, new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                // 结果文件写不进去，主进程会读到上一次的旧结果（或读到 RUNNING 一直等到超时）
                Log.Warn("write sysclean result failed: " + ex.Message);
            }

            // 自己把这次的一次性任务删掉：主进程即便被强杀/断电，也不会留下 SYSTEM 任务。
            // SYSTEM 身份删自己的任务不需要额外权限，失败也不影响清理结果。
            try
            {
                string dump;
                Exec(Schtasks, "/Delete /TN \"" + TaskName + "\" /F", out dump);
            }
            catch
            {
            }

            return 0;
        }

        // ---------------- 管理员侧：调度 ----------------

        /// <summary>BinTimer.exe --sysclean [小时]：管理员进程，负责把 SYSTEM 任务跑起来。</summary>
        public static int RunChild(double keepHours)
        {
            Stopwatch sw = Stopwatch.StartNew();
            bool ok = false;
            string msg = null;
            long keepProtected = 0;

            try
            {
                if (!IsElevated)
                {
                    msg = Lang.T("cleanNoAdmin");
                }
                else
                {
                    ok = RunTask(keepHours, out msg, out keepProtected);
                }
            }
            catch (Exception ex)
            {
                msg = ex.Message;
            }

            sw.Stop();
            WriteLog(ok, (msg == null ? "" : msg) + "  (" + sw.ElapsedMilliseconds + " ms)", keepProtected);
            return ok ? 0 : 1;
        }

        /// <summary>由普通进程调用：用管理员权限拉起 --sysclean 子进程并等它结束。</summary>
        public static bool Launch(double keepHours, out string message, out int elapsedMs, out long keepProtected,
                                  out bool blocked, out string blocker)
        {
            message = null;
            elapsedMs = 0;
            keepProtected = 0;
            blocked = false;
            blocker = null;
            Stopwatch sw = Stopwatch.StartNew();

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath,
                    "--sysclean " + keepHours.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
                psi.UseShellExecute = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                if (!IsElevated) psi.Verb = "runas";

                using (Process p = Process.Start(psi))
                {
                    if (p == null)
                    {
                        message = Lang.T("cleanStartFail");
                        return false;
                    }

                    if (!p.WaitForExit(180000))
                    {
                        try { p.Kill(); }
                        catch { }
                        message = Lang.T("cleanTimeout");
                        return false;
                    }

                    sw.Stop();
                    elapsedMs = (int)sw.ElapsedMilliseconds;

                    if (p.ExitCode == 0)
                    {
                        keepProtected = ReadProtected();
                        // worker 说成功也不能直接信：结果里若带着拦截者名字，以拦截为准。
                        // 360 会往结果里写 Blocker，而旧 worker 的 ok 判据能把它盖过去。
                        blocker = ReadResultField(5);
                        if (!string.IsNullOrEmpty(blocker))
                        {
                            blocked = true;
                            message = Lang.F("cleanBlockedBy", blocker);
                            CopyPlan();
                            return false;
                        }
                        CopyPlan();
                        return true;
                    }

                    blocker = ReadResultField(5);
                    if (!string.IsNullOrEmpty(blocker))
                    {
                        blocked = true;
                        message = Lang.F("cleanBlockedBy", blocker);
                    }
                    else
                    {
                        message = ReadLog();
                    }
                    if (string.IsNullOrEmpty(message)) message = Lang.T("cleanFailed");
                    return false;
                }
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                message = ex.NativeErrorCode == 1223 ? Lang.T("cleanUacCancel") : ex.Message;
                return false;
            }
            catch (Exception ex)
            {
                Log.Error(ex);
                message = ex.Message;
                return false;
            }
        }

        // ---------------- 计划任务 ----------------

        private static bool RunTask(double keepHours, out string message, out long protectedCount)
        {
            message = null;
            protectedCount = 0;

            try
            {
                try { File.Delete(ResultPath); }
                catch { }
                try { File.Delete(WorkerPlanPath); }
                catch { }
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }

            string outp;
            try
            {
                Exec(Schtasks, "/Delete /TN \"" + TaskName + "\" /F", out outp);

                // 计划任务的动作直接是 "exe" --sysclean-worker [小时] [语言]（引号转义后由 schtasks 落库），
                // 不需要中间脚本，避免留下临时文件。语言要显式传：SYSTEM 身份读不到用户的 config.ini。
                //
                // /ST 故意填 00:00（今天已过）：ONCE 触发器只为「让任务能建出来」，真正执行靠下面的 /Run。
                // 以前填 23:59，一旦主进程在 /Run 之后被强杀，残留任务会在当晚 23:59 再以 SYSTEM 清一次；
                // 用过去的时刻，schtasks 只给个警告、Next Run Time = N/A，残留任务永不自己触发。
                string action = "/TR \"\\\"" + Application.ExecutablePath + "\\\" " + WorkerArg + " " +
                                keepHours.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) +
                                " " + Lang.Code + "\"";
                string createArgs = "/Create /TN \"" + TaskName + "\" " + action +
                                    " /SC ONCE /ST 00:00 /RU SYSTEM /RL HIGHEST /F";
                if (Exec(Schtasks, createArgs, out outp) != 0)
                {
                    message = Lang.F("cleanTaskCreateFail", Short(outp));
                    return false;
                }

                if (Exec(Schtasks, "/Run /TN \"" + TaskName + "\"", out outp) != 0)
                {
                    message = Lang.F("cleanTaskRunFail", Short(outp));
                    return false;
                }

                // 等 worker 写出结果：回收站里几万个条目时，光删除本身就要几十秒，
                // 窗口必须和外层 Launch 的 180 秒对齐，否则会出现「worker 还在删、这里已判失败」。
                // worker 开工时会先写 RUNNING 占位，看到它说明进度正常，接着等。
                string result = null;
                for (int waited = 0; waited < 150000; waited += 300)
                {
                    Thread.Sleep(300);
                    string raw = null;
                    try
                    {
                        if (File.Exists(ResultPath)) raw = File.ReadAllText(ResultPath, Encoding.UTF8).Trim();
                    }
                    catch
                    {
                    }
                    if (string.IsNullOrEmpty(raw)) continue;
                    if (string.Equals(raw, "RUNNING", StringComparison.Ordinal)) continue;
                    result = raw;
                    break;
                }

                if (string.IsNullOrEmpty(result))
                {
                    message = Lang.T("cleanNoResult");
                    return false;
                }

                string[] parts = result.Split('|');
                bool claimedOk = parts.Length > 0 && string.Equals(parts[0], "OK", StringComparison.Ordinal);
                long deleted = parts.Length > 1 ? ToLong(parts[1]) : 0;
                long denied = parts.Length > 2 ? ToLong(parts[2]) : 0;
                protectedCount = parts.Length > 7 ? ToLong(parts[7]) : 0;
                string blocker = parts.Length > 5 ? parts[5] : "";
                string first = parts.Length > 6 ? parts[6] : "";

                // worker 写的 OK 也要复核一遍：老版本 worker 把“有 Protected 条目”算成功，
                // 于是“全被保护 + 被安全软件拦掉几条”会凑出一个 OK，主进程不能直接采信。
                if (claimedOk && string.IsNullOrEmpty(blocker) && !(deleted == 0 && denied > 0))
                {
                    return true;
                }

                if (!string.IsNullOrEmpty(blocker))
                {
                    message = Lang.F("cleanBlockedBy", blocker);
                    return false;
                }
                if (deleted == 0 && denied > 0)
                {
                    message = Lang.F("cleanDenied", denied);
                    return false;
                }
                message = Lang.T("cleanNothing");
                if (!string.IsNullOrEmpty(first) && message.Length < 100) message += Lang.T("sep") + first;
                return false;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return false;
            }
            finally
            {
                string dump;
                Exec(Schtasks, "/Delete /TN \"" + TaskName + "\" /F", out dump);
            }
        }

        private static long ToLong(string s)
        {
            long v;
            return long.TryParse(s, out v) ? v : 0;
        }

        private static int Exec(string file, string args, out string output)
        {
            output = null;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(file, args);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;

                using (Process p = Process.Start(psi))
                {
                    // stdout / stderr 必须同时异步读：先读完一个再读另一个，
                    // 一旦另一路把管道缓冲写满，两个进程会互相等住。
                    System.Threading.Tasks.Task<string> outTask = p.StandardOutput.ReadToEndAsync();
                    System.Threading.Tasks.Task<string> errTask = p.StandardError.ReadToEndAsync();
                    if (!p.WaitForExit(20000))
                    {
                        try { p.Kill(); }
                        catch { }
                        output = "timeout";
                        return -1;
                    }
                    string o = outTask.Result;
                    string e = errTask.Result;
                    output = string.IsNullOrEmpty(o) ? e : o;
                    return p.ExitCode;
                }
            }
            catch (Exception ex)
            {
                output = ex.Message;
                return -1;
            }
        }

        private static string Short(string s)
        {
            if (string.IsNullOrEmpty(s)) return Lang.T("errUnknown");
            s = s.Replace("\r", " ").Replace("\n", " ").Trim();
            if (s.Length > 120) s = s.Substring(0, 120);
            return s;
        }

        private static void WriteLog(bool ok, string line, long keepProtected)
        {
            try
            {
                File.WriteAllText(LogPath,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\t" + (ok ? "OK" : "FAIL") + "\t" + line +
                    "\t" + keepProtected + "\r\n",
                    new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        /// <summary>把 SYSTEM 身份写下的清单复制到用户目录（SYSTEM 写不进用户的 %APPDATA%）。</summary>
        private static void CopyPlan()
        {
            try
            {
                if (!File.Exists(WorkerPlanPath)) return;
                File.Copy(WorkerPlanPath, Config.PlanPath, true);
                try { File.Delete(WorkerPlanPath); }
                catch { }
            }
            catch
            {
            }
        }

        private static string ReadResultField(int index)
        {
            try
            {
                if (!File.Exists(ResultPath)) return null;
                string s = File.ReadAllText(ResultPath, Encoding.UTF8).Trim();
                if (string.Equals(s, "RUNNING", StringComparison.Ordinal)) return null;
                string[] parts = s.Split('|');
                return parts.Length > index ? parts[index] : null;
            }
            catch
            {
                return null;
            }
        }

        private static long ReadProtected()
        {
            try
            {
                if (!File.Exists(LogPath)) return 0;
                string s = File.ReadAllText(LogPath, Encoding.UTF8).Trim();
                string[] parts = s.Split('\t');
                return parts.Length >= 4 ? ToLong(parts[3]) : 0;
            }
            catch
            {
                return 0;
            }
        }

        private static string ReadLog()
        {
            try
            {
                if (!File.Exists(LogPath)) return null;
                string s = File.ReadAllText(LogPath, Encoding.UTF8).Trim();
                string[] parts = s.Split('\t');
                if (parts.Length >= 3) s = parts[2].Trim();
                return s.Length == 0 ? null : s;
            }
            catch
            {
                return null;
            }
        }
    }
}
