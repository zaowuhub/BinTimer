using System;
using Xunit;

namespace BinTimer.Tests
{
    /// <summary>
    /// 老版本清理记录的解析：升级后历史列表要靠它把成品文字还原成原因代码，
    /// 否则老用户的历史会整片显示成原文（或「未知」）。这里锁住每种旧写法的输出。
    /// </summary>
    public class HistoryTests
    {
        private static History.Entry Translate(string raw, bool manual = false)
        {
            History.Entry e = new History.Entry();
            e.Manual = manual;
            History.TranslateLegacy(raw, e);
            return e;
        }

        [Fact]
        public void ChineseSizeWithKeptItems()
        {
            History.Entry e = Translate("容量达到上限·保留66项");
            Assert.Equal(History.CodeSize, e.Code);
            Assert.Equal(66, e.Kept);
            Assert.False(e.System);
            Assert.Equal("", e.Legacy);
        }

        [Fact]
        public void ChineseSizeBySystem()
        {
            History.Entry e = Translate("容量达到上限·SYSTEM");
            Assert.Equal(History.CodeSize, e.Code);
            Assert.True(e.System);
            Assert.Equal(0, e.Kept);
        }

        [Fact]
        public void ChineseBlockedCarriesSecurityToolName()
        {
            History.Entry e = Translate("被拦截：360安全卫士");
            Assert.Equal(History.CodeBlocked, e.Code);
            Assert.Equal("360安全卫士", e.Arg);
        }

        [Fact]
        public void EnglishBlockedWithKeptCount()
        {
            History.Entry e = Translate("Blocked by Huorong · kept 12");
            Assert.Equal(History.CodeBlocked, e.Code);
            Assert.Equal("Huorong", e.Arg);
            Assert.Equal(12, e.Kept);
        }

        [Fact]
        public void EnglishCountAndTimeLimits()
        {
            Assert.Equal(History.CodeCount, Translate("item limit").Code);
            Assert.Equal(History.CodeSize, Translate("size limit").Code);

            History.Entry t = Translate("time limit · kept 0");
            Assert.Equal(History.CodeTime, t.Code);
            Assert.Equal(0, t.Kept);
        }

        [Fact]
        public void EmptyLegacyFallsBackToManualOrAuto()
        {
            Assert.Equal(History.CodeManual, Translate("", manual: true).Code);
            Assert.Equal(History.CodeAuto, Translate("", manual: false).Code);
        }

        [Fact]
        public void SystemCleanFailedIsNotTaggedAsSystemRun()
        {
            History.Entry e = Translate("SYSTEM 清理失败");
            Assert.Equal(History.CodeSysFail, e.Code);
            Assert.False(e.System);
        }

        [Fact]
        public void UnknownLegacyTextIsKeptVerbatim()
        {
            History.Entry e = Translate("某个旧版本的自定义文案");
            Assert.Equal("", e.Code);
            Assert.Equal("某个旧版本的自定义文案", e.Legacy);
        }
    }
}
