using System;
using System.Text;
using Xunit;

namespace BinTimer.Tests
{
    /// <summary>
    /// $I 元数据头解析。这是「保护最近删除」的判定根基，读错就会误删，
    /// 所以 v1 / v2 / 长路径三种布局和坏数据都要覆盖到。
    /// </summary>
    public class InfoHeaderTests
    {
        private static readonly long FileTime = new DateTime(2026, 5, 1, 12, 30, 0, DateTimeKind.Utc).ToFileTimeUtc();

        /// <summary>按真实布局拼一个 $I 文件头。</summary>
        private static byte[] Build(long version, long size, long fileTime, string path,
                                    bool withLengthField, out int length)
        {
            byte[] pathBytes = Encoding.Unicode.GetBytes(path + "\0");
            int start = version >= 2 || withLengthField ? 28 : 24;
            byte[] buf = new byte[start + pathBytes.Length];

            Array.Copy(BitConverter.GetBytes(version), 0, buf, 0, 8);
            Array.Copy(BitConverter.GetBytes(size), 0, buf, 8, 8);
            Array.Copy(BitConverter.GetBytes(fileTime), 0, buf, 16, 8);
            if (start == 28)
            {
                Array.Copy(BitConverter.GetBytes(path.Length), 0, buf, 24, 4);
            }
            Array.Copy(pathBytes, 0, buf, start, pathBytes.Length);
            length = buf.Length;
            return buf;
        }

        [Fact]
        public void ParsesVersion1Layout()
        {
            int len;
            byte[] buf = Build(1, 4096, FileTime, @"C:\Windows\notepad.exe", false, out len);

            InfoHeader h = InfoHeaderParser.Parse(buf, len);

            Assert.NotNull(h);
            Assert.Equal(4096, h.Size);
            Assert.Equal(FileTime, h.DeletedUtc.ToFileTimeUtc());
            Assert.Equal(@"C:\Windows\notepad.exe", h.OriginalPath);
        }

        [Fact]
        public void ParsesVersion2Layout()
        {
            int len;
            byte[] buf = Build(2, 12345, FileTime, @"D:\视频\holiday.mp4", true, out len);

            InfoHeader h = InfoHeaderParser.Parse(buf, len);

            Assert.NotNull(h);
            Assert.Equal(12345, h.Size);
            Assert.Equal(@"D:\视频\holiday.mp4", h.OriginalPath);
        }

        [Fact]
        public void ParsesVersion1LongPathLayout()
        {
            int len;
            byte[] buf = Build(1, 777, FileTime, @"C:\a\b\c.txt", true, out len);

            InfoHeader h = InfoHeaderParser.Parse(buf, len);

            Assert.NotNull(h);
            Assert.Equal(@"C:\a\b\c.txt", h.OriginalPath);
        }

        [Fact]
        public void ZeroDeleteTimeIsRejected()
        {
            int len;
            byte[] buf = Build(1, 100, 0, @"C:\x", false, out len);
            Assert.Null(InfoHeaderParser.Parse(buf, len));
        }

        [Fact]
        public void TooShortBufferIsRejected()
        {
            Assert.Null(InfoHeaderParser.Parse(new byte[10], 10));
            Assert.Null(InfoHeaderParser.Parse(null, 0));
            Assert.Null(InfoHeaderParser.Parse(new byte[23], 23));
        }

        [Fact]
        public void AbsurdFileTimeIsRejected()
        {
            int len;
            byte[] buf = Build(1, 100, long.MaxValue, @"C:\x", false, out len);
            Assert.Null(InfoHeaderParser.Parse(buf, len));
        }

        [Fact]
        public void HeaderOnlyWithoutPathStillWorks()
        {
            int len;
            byte[] buf = Build(1, 2048, FileTime, "", false, out len);

            InfoHeader h = InfoHeaderParser.Parse(buf, len);

            Assert.NotNull(h);
            Assert.Equal(2048, h.Size);
            Assert.True(string.IsNullOrEmpty(h.OriginalPath));
        }

        [Fact]
        public void TrailingNullsAreTrimmed()
        {
            int len;
            byte[] buf = Build(1, 100, FileTime, @"C:\trim\me.txt", true, out len);

            InfoHeader h = InfoHeaderParser.Parse(buf, len);

            Assert.Equal(@"C:\trim\me.txt", h.OriginalPath);
            // 注意：xUnit 的 DoesNotContain 走区域敏感比较，\0 会被当成可忽略字符，
            // 这里必须用序数比较判断。
            Assert.False(h.OriginalPath.Contains("\0", StringComparison.Ordinal));
        }

        [Fact]
        public void BufferReadShortIsRespected()
        {
            int len;
            byte[] buf = Build(1, 100, FileTime, @"C:\x", false, out len);

            // 实际只读到 24 字节时，不能把未初始化的尾巴当路径
            InfoHeader h = InfoHeaderParser.Parse(buf, 24);

            Assert.NotNull(h);
            Assert.True(string.IsNullOrEmpty(h.OriginalPath));
        }
    }
}
