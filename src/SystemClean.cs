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
            string text;
            try
            {
                CleanResult r = RecycleBin.EmptySilent(keepHours, WorkerPlanPath);
                bool ok = r.Deleted > 0 || (r.Protected > 0) || (r.Denied == 0 && !r.Blocked);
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
        public static bool Launch(double keepHours, out string message, out int elapsedMs, out long keepProtected)
        {
            message = null;
            elapsedMs = 0;
            keepProtected = 0;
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
                        CopyPlan();
                        return true;
                    }

                    message = ReadLog();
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
                string action = "/TR \"\\\"" + Application.ExecutablePath + "\\\" " + WorkerArg + " " +
                                keepHours.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) +
                                " " + Lang.Code + "\"";
                string createArgs = "/Create /TN \"" + TaskName + "\" " + action +
                                    " /SC ONCE /ST 23:59 /RU SYSTEM /RL HIGHEST /F";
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

                // 等 worker 写出结果（最多 40 秒）
                string result = null;
                for (int i = 0; i < 130; i++)
                {
                    Thread.Sleep(300);
                    if (File.Exists(ResultPath))
                    {
                        try { result = File.ReadAllText(ResultPath, Encoding.UTF8).Trim(); }
                        catch { }
                        if (!string.IsNullOrEmpty(result)) break;
                    }
                }

                if (string.IsNullOrEmpty(result))
                {
                    message = Lang.T("cleanNoResult");
                    return false;
                }

                string[] parts = result.Split('|');
                if (parts.Length > 0 && string.Equals(parts[0], "OK", StringComparison.Ordinal))
                {
                    protectedCount = parts.Length > 7 ? ToLong(parts[7]) : 0;
                    return true;
                }

                long deleted = parts.Length > 1 ? ToLong(parts[1]) : 0;
                long denied = parts.Length > 2 ? ToLong(parts[2]) : 0;
                string blocker = parts.Length > 5 ? parts[5] : "";
                string first = parts.Length > 6 ? parts[6] : "";

                if (!string.IsNullOrEmpty(blocker))
                {
                    message = Lang.F("cleanBlockedBy", blocker);
                }
                else if (deleted == 0 && denied > 0)
                {
                    message = Lang.F("cleanDenied", denied);
                }
                else
                {
                    message = Lang.T("cleanNothing");
                }
                if (!string.IsNullOrEmpty(first) && message.Length < 100) message += "：" + first;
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
                    string o = p.StandardOutput.ReadToEnd();
                    string e = p.StandardError.ReadToEnd();
                    if (!p.WaitForExit(20000))
                    {
                        try { p.Kill(); }
                        catch { }
                        output = "timeout";
                        return -1;
                    }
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
