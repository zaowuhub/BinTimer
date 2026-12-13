using System;
using Xunit;

namespace BinTimer.Tests
{
    /// <summary>配置数值兜底：手改 config.ini 或被写坏时不能变成"规则失效"。</summary>
    public class ConfigTests
    {
        [Fact]
        public void DefaultsPassThroughUnchanged()
        {
            Config c = new Config();
            c.Normalize();

            Assert.Equal(60, c.CheckIntervalSec);
            Assert.Equal(1024, c.SizeMB);
            Assert.Equal(1000, c.Count);
            Assert.Equal(168, c.Hours);
            Assert.Equal(2, c.KeepHours);
            Assert.Equal("zh", c.Language);
        }

        [Theory]
        [InlineData(0, 5)]
        [InlineData(-100, 5)]
        [InlineData(1, 5)]
        [InlineData(999999, 3600)]
        public void IntervalIsClamped(int input, int expected)
        {
            Config c = new Config();
            c.CheckIntervalSec = input;
            c.Normalize();
            Assert.Equal(expected, c.CheckIntervalSec);
        }

        [Theory]
        [InlineData(0.0, 1.0)]
        [InlineData(-5.0, 1.0)]
        [InlineData(99999999.0, 1024000.0)]
        public void SizeThresholdIsClamped(double input, double expected)
        {
            Config c = new Config();
            c.SizeMB = input;
            c.Normalize();
            Assert.Equal(expected, c.SizeMB, 3);
        }

        [Theory]
        [InlineData(0L, 1L)]
        [InlineData(-3L, 1L)]
        [InlineData(99999999999L, 10000000L)]
        public void CountThresholdIsClamped(long input, long expected)
        {
            Config c = new Config();
            c.Count = input;
            c.Normalize();
            Assert.Equal(expected, c.Count);
        }

        [Theory]
        [InlineData(0.0, 1.0)]
        [InlineData(999999.0, 8760.0)]
        public void TimeThresholdIsClamped(double input, double expected)
        {
            Config c = new Config();
            c.Hours = input;
            c.Normalize();
            Assert.Equal(expected, c.Hours, 3);
        }

        [Fact]
        public void NanAndInfinityFallBackToDefaults()
        {
            Config c = new Config();
            c.SizeMB = double.NaN;
            c.Hours = double.PositiveInfinity;
            c.Normalize();

            Assert.Equal(1024, c.SizeMB, 3);
            Assert.Equal(168, c.Hours, 3);
        }

        [Fact]
        public void KeepHoursStaysZeroTo720()
        {
            Config c = new Config();
            c.KeepHours = -10;
            c.Normalize();
            Assert.Equal(0, c.KeepHours);

            c.KeepHours = 5000;
            c.Normalize();
            Assert.Equal(720, c.KeepHours);
        }

        [Fact]
        public void UnknownLanguageFallsBackToChinese()
        {
            Config c = new Config();
            c.Language = "klingon";
            c.Normalize();
            Assert.Equal("zh", c.Language);

            c.Language = "ja";
            c.Normalize();
            Assert.Equal("ja", c.Language);
        }

        [Fact]
        public void OutOfRangeValuesAreReported()
        {
            Config c = new Config();
            c.CheckIntervalSec = 99999;
            c.KeepHours = -1;
            c.Normalize();

            Assert.Contains("interval", c.NormalizeLog);
            Assert.Contains("keep_hours", c.NormalizeLog);
        }

        [Fact]
        public void InRangeValuesLeaveNothingToReport()
        {
            Config c = new Config();
            c.SizeMB = 100;
            c.Count = 50;
            c.Hours = 24;
            c.Normalize();

            Assert.Equal("", c.NormalizeLog);
        }

        [Fact]
        public void SizeUnitConversionMatchesUpperBound()
        {
            // GB 模式的上限（1000）换算回 MB 必须正好落在校验上限内，
            // 否则界面允许输入、保存时又被悄悄夹紧。
            Assert.Equal(Config.MaxSizeMB, Config.SizeToMB(1000m, true), 3);
            Assert.Equal(100, Config.SizeToMB(100m, false), 3);
            Assert.Equal(102400, Config.SizeToMB(100m, true), 3);
        }

        [Fact]
        public void EffectiveKeepHoursHonoursSwitch()
        {
            Config c = new Config();
            c.KeepRecent = true;
            c.KeepHours = 6;
            Assert.Equal(6, c.EffectiveKeepHours);

            c.KeepRecent = false;
            Assert.Equal(0, c.EffectiveKeepHours);
        }

        [Fact]
        public void FutureUpdateCheckIsCleared()
        {
            // 旧版本把本地时间当 UTC 写回（ToLocalTime），每存一次 +8 小时，
            // 最后值会跑到未来，24 小时判断永远不成立 —— 自动更新从此静默停摆。
            Config c = new Config();
            c.LastUpdateCheck = DateTime.Now.AddDays(2);
            c.Normalize();

            Assert.Equal(DateTime.MinValue, c.LastUpdateCheck);
            Assert.Contains("last_update_check", c.NormalizeLog);
        }

        [Fact]
        public void FutureLastCleanIsPulledBackToNow()
        {
            // 时间戳在将来时，now - lastClean 是负数，“距上次清理超过 N 小时”这条规则同样永不触发。
            Config c = new Config();
            DateTime future = DateTime.Now.AddHours(48);
            c.LastClean = future;
            c.Normalize();

            Assert.True(c.LastClean <= DateTime.Now);
            Assert.True(c.LastClean > future.AddDays(-3));
            Assert.Contains("last_clean", c.NormalizeLog);
        }

        [Fact]
        public void PastTimestampsAreLeftAlone()
        {
            Config c = new Config();
            DateTime clean = DateTime.Now.AddHours(-5);
            DateTime check = DateTime.Now.AddHours(-30);
            c.LastClean = clean;
            c.LastUpdateCheck = check;
            c.Normalize();

            Assert.Equal(clean, c.LastClean);
            Assert.Equal(check, c.LastUpdateCheck);
            Assert.DoesNotContain("last_", c.NormalizeLog);
        }
    }
}
