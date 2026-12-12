using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace BinTimer
{
    /// <summary>服务端 version.json 解析出来的结果。</summary>
    internal sealed class UpdateInfo
    {
        public Version Version = new Version(0, 0);
        public string Notes = "";
        public long Size;
        public string Sha256 = "";
        public string[] Urls = new string[0];
    }

    /// <summary>一次版本探测的完整结果（命令行自检会把它整份写出来）。</summary>
    internal sealed class UpdateProbe
    {
        public UpdateInfo Info;
        public string ManifestUrl = "";
        public bool HasUpdate;
    }

    /// <summary>
    /// 在线更新：拉多处镜像上的 version.json → 比对版本 → 下载 → 校验 SHA256 → 用 .cmd 脚本自替换后重启。
    /// 不依赖任何服务器、数据库或 SDK，只是 HTTP 拉一个 200 字节的 JSON 和一个 exe。
    /// </summary>
    internal static class Updater
    {
        /// <summary>
        /// 版本清单地址，按顺序尝试，第一个能通的胜出。
        /// GitHub 源站最权威放第一；其次是 jsDelivr 的两个 CDN 节点（国内可通，但可能有几分钟缓存延迟）；
        /// 官网镜像放最后——它当前返回 404，留着只当站点恢复后的兜底，不影响正常检查速度。
        /// </summary>
        private static readonly string[] ManifestUrls = new string[] {
            "https://raw.githubusercontent.com/zaowuhub/BinTimer/main/version.json",
            "https://cdn.jsdelivr.net/gh/zaowuhub/BinTimer@main/version.json",
            "https://fastly.jsdelivr.net/gh/zaowuhub/BinTimer@main/version.json",
            "https://zaowuhub.com/bintimer/version.json"
        };

        static Updater()
        {
            try
            {
                // 只放开 TLS 1.2，别动 3.0（老系统没有这个枚举）
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                ServicePointManager.Expect100Continue = false;
                // 默认走一个并发上限，避免和清理线程抢连接
                ServicePointManager.DefaultConnectionLimit = 8;
            }
            catch
            {
            }
        }

        public static Version Current
        {
            get
            {
                try { return Assembly.GetExecutingAssembly().GetName().Version; }
                catch { return new Version(1, 0); }
            }
        }

        /// <summary>1.4.0.0 → 1.4.0</summary>
        public static string Short(Version v)
        {
            if (v == null) return "?";
            int build = v.Build < 0 ? 0 : v.Build;
            return v.Major + "." + v.Minor + "." + build;
        }

        public static string CurrentText
        {
            get { return Short(Current); }
        }

        /// <summary>
        /// 拉清单并解析。失败返回 null（err 有值）；成功时无论有没有新版本都返回结果。
        /// </summary>
        private static string[] Sources()
        {
            // 自建镜像 / 自测时可以设 BINTIMER_MANIFEST 环境变量覆盖
            string custom = null;
            try { custom = Environment.GetEnvironmentVariable("BINTIMER_MANIFEST"); }
            catch { }
            if (!string.IsNullOrEmpty(custom))
            {
                List<string> list = new List<string>();
                list.Add(custom.Trim());
                list.AddRange(ManifestUrls);
                return list.ToArray();
            }
            return ManifestUrls;
        }

        public static UpdateProbe Probe(out string err)
        {
            err = null;
            string json = null;
            string hitUrl = "";
            List<string> errors = new List<string>();

            foreach (string url in Sources())
            {
                try
                {
                    json = GetText(url, 6000);
                    if (json != null && json.IndexOf('{') >= 0)
                    {
                        hitUrl = url;
                        break;
                    }
                    json = null;
                }
                catch (Exception ex)
                {
                    errors.Add(url + " → " + ex.Message);
                    json = null;
                }
            }

            if (json == null)
            {
                err = Lang.T("upCheckFail") + "\r\n\r\n" + string.Join("\r\n", errors.ToArray());
                return null;
            }

            UpdateInfo info = new UpdateInfo();
            string ver = Value(json, "version");
            Version remote;
            if (!Version.TryParse(ver, out remote))
            {
                err = Lang.F("upBadVersion", ver == null ? Lang.T("valEmpty") : ver);
                return null;
            }
            info.Version = remote;
            info.Notes = (Value(json, "notes") ?? "").Replace("\\n", "\r\n").Trim();
            info.Sha256 = (Value(json, "sha256") ?? "").Trim();
            long size;
            if (long.TryParse(Value(json, "size") ?? "", out size)) info.Size = size;
            info.Urls = Array(json, "urls");

            UpdateProbe probe = new UpdateProbe();
            probe.Info = info;
            probe.ManifestUrl = hitUrl;
            probe.HasUpdate = remote > Current;
            return probe;
        }

        /// <summary>检查新版本：已是最新或出错都返回 null（err 非空表示检查失败）。</summary>
        public static UpdateInfo Check(out string err)
        {
            UpdateProbe probe = Probe(out err);
            if (probe == null) return null;
            if (!probe.HasUpdate) return null;
            if (probe.Info.Urls.Length == 0)
            {
                err = Lang.T("upNoUrls");
                return null;
            }
            return probe.Info;
        }

        /// <summary>逐个镜像下载并校验，全部失败才返回 false。</summary>
        public static bool Download(UpdateInfo info, out string file, out string err)
        {
            file = null;
            err = null;
            List<string> errors = new List<string>();
            string path = Path.Combine(Path.GetTempPath(), "BinTimer-v" + Short(info.Version) + ".exe");

            foreach (string url in info.Urls)
            {
                try
                {
                    byte[] data = GetBytes(url, 30000);
                    if (data == null || data.Length < 20000)
                    {
                        string why = url + " → " + Lang.F("upBroken", data == null ? 0 : data.Length);
                        errors.Add(why);
                        Log.Warn(why);
                        continue;
                    }
                    if (info.Size > 0 && data.Length != info.Size)
                    {
                        string why = url + " → " + Lang.F("upSizeMismatch", info.Size, data.Length);
                        errors.Add(why);
                        Log.Warn(why);
                        continue;
                    }
                    if (info.Sha256.Length >= 32)
                    {
                        string sha = Sha256(data);
                        if (!string.Equals(sha, info.Sha256, StringComparison.OrdinalIgnoreCase))
                        {
                            string why = url + " → " + Lang.T("upShaMismatch");
                            errors.Add(why);
                            Log.Warn(why);
                            continue;
                        }
                    }
                    File.WriteAllBytes(path, data);
                    file = path;
                    return true;
                }
                catch (Exception ex)
                {
                    string why = url + " → " + ex.Message;
                    errors.Add(why);
                    Log.Error(ex);
                }
            }

            err = Lang.F("upDownloadFail", info.Urls.Length) + "\r\n\r\n" + string.Join("\r\n", errors.ToArray());
            return false;
        }

        /// <summary>
        /// 用一段 .cmd 完成自替换：等旧进程退出 → move 覆盖 → 重新启动 → 自删。
        /// 单文件程序没有安装器，这是最稳的“自己换自己”的办法。
        /// </summary>
        public static bool Apply(string newExe, out string err)
        {
            err = null;
            string exe = Application.ExecutablePath;
            string dir = Path.GetDirectoryName(exe);

            if (!CanWrite(dir))
            {
                string fallback = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    "BinTimer-v" + Path.GetFileNameWithoutExtension(newExe).Replace("BinTimer-", "") + ".exe");
                try
                {
                    File.Copy(newExe, fallback, true);
                    Process.Start("explorer.exe", "/select,\"" + fallback + "\"");
                    err = Lang.F("upNoWriteSaved", fallback);
                }
                catch (Exception ex)
                {
                    err = Lang.F("upNoWriteFail", ex.Message);
                }
                return false;
            }

            string cmdPath = Path.Combine(Path.GetTempPath(), "bintimer-update-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".cmd");
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine("ping -n 4 127.0.0.1 >nul");
            sb.AppendLine("set n=0");
            sb.AppendLine(":retry");
            sb.AppendLine("move /y \"" + newExe + "\" \"" + exe + "\" >nul 2>&1");
            sb.AppendLine("if not errorlevel 1 goto done");
            sb.AppendLine("set /a n+=1");
            sb.AppendLine("if %n% lss 10 (ping -n 2 127.0.0.1 >nul & goto retry)");
            sb.AppendLine(":done");
            sb.AppendLine("start \"\" \"" + exe + "\"");
            sb.AppendLine("del \"%~f0\"");

            try
            {
                // cmd 用系统 ANSI 代码页读脚本，所以要按默认编码写，不能写 UTF-8
                File.WriteAllText(cmdPath, sb.ToString(), Encoding.Default);

                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"" + cmdPath + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(psi);
                return true;
            }
            catch (Exception ex)
            {
                err = Lang.F("upScriptFail", ex.Message);
                return false;
            }
        }

        private static bool CanWrite(string dir)
        {
            try
            {
                string probe = Path.Combine(dir, ".bintimer-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".tmp");
                using (FileStream fs = new FileStream(probe, FileMode.CreateNew, FileAccess.Write)) { }
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static string Sha256(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(data);
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        // ---------- HTTP ----------

        private static HttpWebRequest Request(string url, int timeoutMs)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "BinTimer/" + CurrentText + " (Windows NT; update)";
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.AllowAutoRedirect = true;
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            // 用户在 Clash / v2ray 里开了“系统代理”时会自动走代理，不用额外配置
            return req;
        }

        private static string GetText(string url, int timeoutMs)
        {
            byte[] data = GetBytes(url, timeoutMs);
            if (data == null) return null;
            using (MemoryStream ms = new MemoryStream(data))
            using (StreamReader r = new StreamReader(ms, Encoding.UTF8, true))
            {
                return r.ReadToEnd();
            }
        }

        private static byte[] GetBytes(string url, int timeoutMs)
        {
            HttpWebRequest req = Request(url, timeoutMs);
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream s = resp.GetResponseStream())
            using (MemoryStream ms = new MemoryStream())
            {
                byte[] buf = new byte[16384];
                int n;
                while ((n = s.Read(buf, 0, buf.Length)) > 0)
                {
                    ms.Write(buf, 0, n);
                    if (ms.Length > 64L * 1024 * 1024) throw new IOException(Lang.T("upTooLarge"));
                }
                return ms.ToArray();
            }
        }

        // ---------- 极简 JSON 读取（只认本清单用到的几个字段） ----------

        private static string Value(string json, string key)
        {
            string token = "\"" + key + "\"";
            int i = json.IndexOf(token, StringComparison.Ordinal);
            if (i < 0) return null;
            i = json.IndexOf(':', i + token.Length);
            if (i < 0) return null;
            i++;
            while (i < json.Length && (json[i] == ' ' || json[i] == '\r' || json[i] == '\n' || json[i] == '\t')) i++;
            if (i >= json.Length) return null;

            if (json[i] == '"')
            {
                i++;
                StringBuilder sb = new StringBuilder();
                while (i < json.Length && json[i] != '"')
                {
                    if (json[i] == '\\' && i + 1 < json.Length)
                    {
                        i++;
                        char c = json[i];
                        if (c == 'n') sb.Append('\n');
                        else if (c == 'r') sb.Append('\r');
                        else if (c == 't') sb.Append('\t');
                        else sb.Append(c);
                    }
                    else sb.Append(json[i]);
                    i++;
                }
                return sb.ToString();
            }

            int start = i;
            while (i < json.Length && "-0123456789.".IndexOf(json[i]) >= 0) i++;
            return json.Substring(start, i - start);
        }

        private static string[] Array(string json, string key)
        {
            List<string> list = new List<string>();
            string token = "\"" + key + "\"";
            int i = json.IndexOf(token, StringComparison.Ordinal);
            if (i < 0) return list.ToArray();
            i = json.IndexOf('[', i);
            if (i < 0) return list.ToArray();

            while (i < json.Length)
            {
                i++;
                while (i < json.Length && json[i] != '"' && json[i] != ']') i++;
                if (i >= json.Length || json[i] == ']') break;
                i++;
                StringBuilder sb = new StringBuilder();
                while (i < json.Length && json[i] != '"')
                {
                    if (json[i] == '\\' && i + 1 < json.Length) i++;
                    sb.Append(json[i]);
                    i++;
                }
                string v = sb.ToString().Trim();
                if (v.Length > 0) list.Add(v);
            }
            return list.ToArray();
        }
    }
}
