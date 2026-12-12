using System;
using System.Text;

namespace BinTimer
{
    /// <summary>$I 元数据里我们关心的三项。</summary>
    public sealed class InfoHeader
    {
        public long Size;
        public DateTime DeletedUtc;
        public string OriginalPath;
    }

    /// <summary>
    /// 解析回收站 $I 文件的文件头。纯逻辑，不碰文件系统，单测可直接覆盖。
    ///
    /// 布局（小端）：
    ///   偏移 0  = 版本：1 = Vista/Win7 形态，2 = Win10 形态
    ///   偏移 8  = 原始大小（字节）
    ///   偏移 16 = 删除时间（FILETIME，UTC）
    ///   偏移 24 = 路径长度（字符数；v2 必有，v1 的“长路径形态”才写）
    ///   之后    = 源路径（UTF-16LE，\0 结尾）
    /// </summary>
    public static class InfoHeaderParser
    {
        /// <summary>最短有效长度：版本 + 大小 + 删除时间。</summary>
        public const int MinLength = 24;

        /// <summary>解析失败（太短、删除时间无效）返回 null。</summary>
        public static InfoHeader Parse(byte[] buf, int len)
        {
            if (buf == null || len < MinLength || buf.Length < MinLength) return null;
            if (len > buf.Length) len = buf.Length;

            long ver = BitConverter.ToInt64(buf, 0);
            long ft = BitConverter.ToInt64(buf, 16);
            if (ft <= 0) return null;

            InfoHeader h = new InfoHeader();
            h.Size = BitConverter.ToInt64(buf, 8);

            try { h.DeletedUtc = DateTime.FromFileTimeUtc(ft); }
            catch { return null; }   // 越界的 FILETIME 当坏数据

            int start = ver >= 2 ? 28 : 24;
            if (ver < 2 && len >= 28)
            {
                int plen = BitConverter.ToInt32(buf, 24);
                if (plen > 0 && plen <= 1000) start = 28;   // v1 的长路径形态
            }

            if (start < len)
            {
                int chars = Math.Min((len - start) / 2, 1000);
                if (chars > 0)
                {
                    h.OriginalPath = Encoding.Unicode.GetString(buf, start, chars * 2).TrimEnd('\0');
                }
            }
            return h;
        }
    }
}
