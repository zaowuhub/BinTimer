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
            // 下列模式都必须在单实例互斥体之前处理，否则会被主实例挡住。
            if (args != null && args.Length > 0)
            {
                double keep = ArgHours(args, 1);

                // 计划任务以 SYSTEM 身份拉起，真正执行删除
                if (string.Equals(args[0], SystemClean.WorkerArg, StringComparison.OrdinalIgnoreCase))
                {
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
            catch
            {
            }
        }
    }
}
