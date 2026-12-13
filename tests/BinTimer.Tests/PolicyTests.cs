using System;
using BinTimer;
using Xunit;

namespace BinTimer.Tests
{
    public class PolicyTests
    {
        private static readonly long Mb = (long)Policy.BytesPerMB;

        // 规则一：容量
        [Fact]
        public void SizeTrigger_AboveThreshold()
        {
            Assert.True(Policy.SizeTrigger(true, 2 * Mb, 1));
        }

        [Fact]
        public void SizeTrigger_BelowThreshold()
        {
            Assert.False(Policy.SizeTrigger(true, Mb / 2, 1));
        }

        [Fact]
        public void SizeTrigger_Disabled()
        {
            Assert.False(Policy.SizeTrigger(false, 100 * Mb, 1));
        }

        // 规则二：数量
        [Fact]
        public void CountTrigger_Meets()
        {
            Assert.True(Policy.CountTrigger(true, 1000, 1000));
        }

        [Fact]
        public void CountTrigger_Below()
        {
            Assert.False(Policy.CountTrigger(true, 999, 1000));
        }

        [Fact]
        public void CountTrigger_Disabled()
        {
            Assert.False(Policy.CountTrigger(false, 9999, 1000));
        }

        // 规则三：距上次清理时间
        [Fact]
        public void TimeTrigger_Elapsed()
        {
            var now = new DateTime(2026, 12, 12, 12, 0, 0);
            Assert.True(Policy.TimeTrigger(true, 5, now.AddHours(-200), 168, now));
        }

        [Fact]
        public void TimeTrigger_TooRecent()
        {
            var now = new DateTime(2026, 12, 12, 12, 0, 0);
            Assert.False(Policy.TimeTrigger(true, 5, now.AddHours(-1), 168, now));
        }

        [Fact]
        public void TimeTrigger_EmptyBin()
        {
            var now = DateTime.UtcNow;
            Assert.False(Policy.TimeTrigger(true, 0, now.AddDays(-1), 1, now));
        }

        [Fact]
        public void TimeTrigger_NoLastClean()
        {
            Assert.False(Policy.TimeTrigger(true, 5, DateTime.MinValue, 1, DateTime.UtcNow));
        }

        [Fact]
        public void TimeTrigger_Disabled()
        {
            var now = DateTime.UtcNow;
            Assert.False(Policy.TimeTrigger(false, 5, now.AddDays(-1), 1, now));
        }

        // 保护期
        [Fact]
        public void Protected_Recent()
        {
            var now = DateTime.UtcNow;
            Assert.True(Policy.IsProtected(now.AddMinutes(-30), 2, now));
        }

        [Fact]
        public void Protected_Old()
        {
            var now = DateTime.UtcNow;
            Assert.False(Policy.IsProtected(now.AddHours(-10), 2, now));
        }

        [Fact]
        public void Protected_Disabled()
        {
            var now = DateTime.UtcNow;
            Assert.False(Policy.IsProtected(now.AddMinutes(-1), 0, now));
        }

        // 读不到 $I 时的兜底：拿不准就必须保护
        [Fact]
        public void ProtectedWithoutInfo_RecentDataFile()
        {
            var now = DateTime.UtcNow;
            Assert.True(Policy.IsProtectedWithoutInfo(now.AddMinutes(-5), now.AddHours(-2)));
        }

        [Fact]
        public void ProtectedWithoutInfo_OldDataFile()
        {
            var now = DateTime.UtcNow;
            Assert.False(Policy.IsProtectedWithoutInfo(now.AddHours(-30), now.AddHours(-2)));
        }

        [Fact]
        public void ProtectedWithoutInfo_UnreadableTimestamp()
        {
            // 文件系统读不到时间时返回 1601 附近，这种值必须当"受保护"，不能当"很久以前"
            Assert.True(Policy.IsProtectedWithoutInfo(new DateTime(1601, 1, 1, 0, 0, 0, DateTimeKind.Utc), DateTime.UtcNow));
        }
    }
}
