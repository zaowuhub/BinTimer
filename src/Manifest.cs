using System;
using System.Collections.Generic;

namespace BinTimer
{
    /// <summary>version.json 里我们关心的字段。</summary>
    public sealed class ManifestInfo
    {
        public string VersionText = "";
        public long Size;
        public string Sha256 = "";
        public string[] Urls = new string[0];
        public string Notes = "";
    }

    /// <summary>
    /// 解析服务端 version.json。
    /// 更新说明支持按语言分列：
    ///   "notes"       : 兜底文案（老客户端只认这个字段，所以永远写一份）
    ///   "notes_i18n"  : { "zh": "...", "en": "...", ... }，按界面语言取，缺译回落 en → zh → notes
    /// 纯逻辑（语言代码由调用方传入），可被单测直接链接。
    /// </summary>
    public static class Manifest
    {
        public static ManifestInfo Parse(string json, string langCode)
        {
            ManifestInfo m = new ManifestInfo();
            if (string.IsNullOrEmpty(json)) return m;

            m.VersionText = (Json.Value(json, "version") ?? "").Trim();
            m.Sha256 = (Json.Value(json, "sha256") ?? "").Trim();

            string size = Json.Value(json, "size");
            long parsed;
            if (!string.IsNullOrEmpty(size) &&
                long.TryParse(size, System.Globalization.NumberStyles.Integer,
                              System.Globalization.CultureInfo.InvariantCulture, out parsed) && parsed > 0)
            {
                m.Size = parsed;
            }

            m.Urls = Json.Array(json, "urls");
            m.Notes = PickNotes(json, langCode);
            return m;
        }

        /// <summary>按语言挑更新说明；没配 notes_i18n 时退回单条 notes。</summary>
        public static string PickNotes(string json, string langCode)
        {
            if (string.IsNullOrEmpty(json)) return "";

            string map = Json.Object(json, "notes_i18n");
            if (map != null)
            {
                string picked = Pick(map, langCode);
                if (string.IsNullOrEmpty(picked) && !string.Equals(langCode, "en", StringComparison.OrdinalIgnoreCase))
                {
                    picked = Pick(map, "en");
                }
                if (string.IsNullOrEmpty(picked)) picked = Pick(map, "zh");
                if (!string.IsNullOrEmpty(picked)) return Normalize(picked);
            }

            return Normalize(Json.Value(json, "notes"));
        }

        private static string Pick(string map, string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            string v = Json.Value(map, code);
            return string.IsNullOrEmpty(v) || v.Trim().Length == 0 ? null : v;
        }

        /// <summary>
        /// 清单里的 sha256 是否成形：64 位十六进制，别的一律当「没有」。
        /// 下载前用它做 fail-closed 判断——没有合法哈希就不替换程序，绝不放行未校验的 exe。
        /// </summary>
        public static bool IsSha256(string s)
        {
            if (string.IsNullOrEmpty(s) || s.Length != 64) return false;
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                bool hex = (ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f') || (ch >= 'A' && ch <= 'F');
                if (!hex) return false;
            }
            return true;
        }

        /// <summary>清单里为了手写方便，换行可能写成字面量 \n；统一成 CRLF 并去掉首尾空白。</summary>
        private static string Normalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\\n", "\n");
            s = s.Replace("\r\n", "\n").Replace('\r', '\n');
            s = s.Replace("\n", "\r\n");
            return s.Trim();
        }
    }
}
