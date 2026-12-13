using System;
using System.Diagnostics;
using System.Reflection;
using Microsoft.Win32;

namespace BinTimer
{
    /// <summary>
    /// 开机自启，两种落地方式：
    ///   1. HKCU\...\Run 键：任何权限都能写，但拉起来的进程是普通权限；
    ///   2. 登录计划任务（/RL HIGHEST）：注册时需要提权，拉起来的进程直接是管理员。
    /// 勾了“以管理员身份清理”就必须用第 2 种。否则自动清理每次都要 runas 弹 UAC，
    /// 用户不在电脑前就 180 秒超时失败——这两条路径在 SystemClean.Launch 里是分开的。
    /// </summary>
    internal static class AutoStart
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "BinTimer";
        public const string TaskName = "BinTimerStartup";

        public static string ExePath
        {
            get { return Assembly.GetEntryAssembly().Location; }
        }

        // ---------------- 注册表 ----------------

        private static string ReadRunValue()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, false))
                {
                    if (key == null) return null;
                    object v = key.GetValue(ValueName);
                    if (v == null) return null;
                    return v.ToString().Trim().Trim('"');
                }
            }
            catch
            {
                return null;
            }
        }

        private static bool WriteRunValue(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (key == null) return false;
                    if (enabled)
                    {
                        key.SetValue(ValueName, "\"" + ExePath + "\"", RegistryValueKind.String);
                    }
                    else if (key.GetValue(ValueName) != null)
                    {
                        key.DeleteValue(ValueName, false);
                    }
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        // ---------------- 计划任务 ----------------

        private static int Task(string args, out string output)
        {
            output = "";
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", args);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    if (p == null) return -1;
                    string so = p.StandardOutput.ReadToEnd();
                    string se = p.StandardError.ReadToEnd();
                    if (!p.WaitForExit(15000))
                    {
                        try { p.Kill(); } catch { }
                        return -1;
                    }
                    output = (so + " " + se).Trim();
                    return p.ExitCode;
                }
            }
            catch (Exception ex)
            {
                output = ex.Message;
                return -1;
            }
        }

        public static bool TaskExists()
        {
            string dump;
            return Task("/Query /TN \"" + TaskName + "\"", out dump) == 0;
        }

        /// <summary>任务存在且指向当前 exe。换了目录或换了版本目录后会变成 false。</summary>
        public static bool TaskReady()
        {
            string xml;
            if (Task("/Query /TN \"" + TaskName + "\" /XML", out xml) != 0) return false;
            return xml.IndexOf(ExePath, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool CreateTask()
        {
            string dump;
            // 参数用 ""path"" 包路径：schtasks 按 cmd 规则解析，这是实测能落库成单一路径的写法
            Task("/Delete /TN \"" + TaskName + "\" /F", out dump);
            int code = Task("/Create /TN \"" + TaskName + "\" /TR \"\"" + ExePath +
                            "\"\" /SC ONLOGON /RL HIGHEST /F", out dump);
            if (code == 0) return true;
            Log.Warn("create startup task failed: " + dump);
            return false;
        }

        private static bool DeleteTask()
        {
            if (!TaskExists()) return true;
            string dump;
            bool ok = Task("/Delete /TN \"" + TaskName + "\" /F", out dump) == 0;
            if (!ok) Log.Warn("delete startup task failed: " + dump);
            return ok;
        }

        // ---------------- 对外 ----------------

        /// <summary>自启是否生效：任务在，或注册表指向当前 exe。</summary>
        public static bool IsEnabled()
        {
            if (TaskExists()) return true;
            return string.Equals(ReadRunValue(), ExePath, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>注册表里有值但指向别的 exe（用户挪了目录或换了版本）。</summary>
        public static bool IsStale()
        {
            string cur = ReadRunValue();
            if (string.IsNullOrEmpty(cur)) return false;
            return !string.Equals(cur, ExePath, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>启动时修一次：路径飞了就改回当前 exe，任务失效就重建。</summary>
        public static bool Repair()
        {
            if (TaskExists())
            {
                if (TaskReady()) return false;
                if (!SystemClean.IsElevated) return false;
                return CreateTask();
            }
            if (!IsStale()) return false;
            return WriteRunValue(true);
        }

        /// <summary>
        /// 打开或关闭自启。preferTask=true 且当前是管理员进程时用计划任务（登录即管理员），
        /// 否则写 Run 键。两种方式互斥，避免登录时启动两次。
        /// </summary>
        public static bool SetEnabled(bool enabled, bool preferTask)
        {
            if (!enabled)
            {
                DeleteTask();
                return WriteRunValue(false);
            }

            if (preferTask && SystemClean.IsElevated)
            {
                if (CreateTask())
                {
                    WriteRunValue(false);
                    return true;
                }
                // 任务建不起来就退回 Run 键：至少保住自启本身，但会降级成普通权限
                DeleteTask();
                Log.Warn("startup fell back to run key: scheduled task could not be created");
                WriteRunValue(true);
                return false;
            }

            // 不需要提权自启：先清掉可能残留的任务，否则登录时会启动两个实例
            DeleteTask();
            return WriteRunValue(true);
        }

        /// <summary>
        /// 启动时调用：配置要求最高权限自启、当前恰好是管理员进程、而自启还挂在 Run 键上，
        /// 就把它升级成计划任务。用户只要以管理员身份运行过一次，之后重启也保持管理员。
        /// </summary>
        public static bool MigrateToTask()
        {
            if (!SystemClean.IsElevated) return false;
            if (!IsEnabled()) return false;
            if (TaskReady()) return false;
            if (!CreateTask()) return false;
            WriteRunValue(false);
            return true;
        }
    }
}
