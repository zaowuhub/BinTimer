using System;
using System.Reflection;
using Microsoft.Win32;

namespace BinTimer
{
    /// <summary>开机自启动（写入 HKCU Run，无需管理员权限）。</summary>
    internal static class AutoStart
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "BinTimer";

        public static string ExePath
        {
            get { return Assembly.GetEntryAssembly().Location; }
        }

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, false))
                {
                    if (key == null) return false;
                    object v = key.GetValue(ValueName);
                    if (v == null) return false;
                    string cur = v.ToString().Trim().Trim('"');
                    return string.Equals(cur, ExePath, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 注册表里有值、但记录的不是当前 exe（用户把 exe 挪了位置/换了版本目录）。
        /// 这种状态下 IsEnabled() 是 false，界面会显示成「没开」——启动时用 Repair 改回当前路径，
        /// 免得用户以为「我明明勾过」，其实只是路径飘了。
        /// </summary>
        public static bool IsStale()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, false))
                {
                    if (key == null) return false;
                    object v = key.GetValue(ValueName);
                    if (v == null) return false;
                    string cur = v.ToString().Trim().Trim('"');
                    if (string.IsNullOrEmpty(cur)) return false;
                    return !string.Equals(cur, ExePath, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>路径飘了就把注册表指向当前 exe；返回是否真的修过。</summary>
        public static bool Repair()
        {
            if (!IsStale()) return false;
            return SetEnabled(true);
        }

        public static bool SetEnabled(bool enabled)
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
    }
}
