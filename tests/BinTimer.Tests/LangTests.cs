using System;
using System.Collections.Generic;
using Xunit;

namespace BinTimer.Tests
{
    /// <summary>文案表自检：9 种语言一条都不能缺，切换后不能出现 key 原样输出。</summary>
    public class LangTests
    {
        [Fact]
        public void EveryKeyHasAllLanguages()
        {
            Lang.Validate();
        }

        [Fact]
        public void KeyCountIsSane()
        {
            Assert.True(Lang.Count > 100, "文案条数异常：" + Lang.Count);
        }

        [Fact]
        public void MissingKeyReturnsKeyItself()
        {
            Assert.Equal("no-such-key", Lang.T("no-such-key"));
        }

        [Fact]
        public void EveryLanguageResolvesEveryKey()
        {
            string[] keys = { "rb", "planDry", "planClean", "cleanNoAdmin", "cleanUacCancel",
                              "upCheckFail", "upNoWriteSaved", "errUnknown", "avTencent", "chkTitle" };
            List<string> bad = new List<string>();
            string old = Lang.Code;

            try
            {
                foreach (string code in Lang.Codes)
                {
                    Lang.Set(code);
                    Assert.Equal(code, Lang.Code);
                    foreach (string key in keys)
                    {
                        string text = Lang.T(key);
                        if (string.IsNullOrEmpty(text) || text == key) bad.Add(code + "/" + key);
                    }
                }
            }
            finally
            {
                Lang.Set(old);
            }

            Assert.Empty(bad);
        }

        [Fact]
        public void FormatReplacesPlaceholders()
        {
            string old = Lang.Code;
            try
            {
                Lang.Set("en");
                string text = Lang.F("planHead", "12 MB", 3);
                Assert.Contains("12 MB", text);
                Assert.Contains("3", text);
                Assert.DoesNotContain("{0}", text);
            }
            finally
            {
                Lang.Set(old);
            }
        }

        [Fact]
        public void UnknownLanguageFallsBackToChinese()
        {
            string old = Lang.Code;
            try
            {
                Lang.Set("xx");
                Assert.Equal("zh", Lang.Code);
                Assert.False(Lang.IsKnown("xx"));
                Assert.True(Lang.IsKnown("ru"));
            }
            finally
            {
                Lang.Set(old);
            }
        }
    }
}
