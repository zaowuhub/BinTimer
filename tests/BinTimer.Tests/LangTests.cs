using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Xunit;

namespace BinTimer.Tests
{
    /// <summary>
    /// 九种语言的文案表自检。之前 Lang.Validate() 只有定义、从没被调用过，
    /// 少一条译文要等用户切到那个语言才发现；这里把它变成 CI 能拦下来的事。
    /// </summary>
    public class LangTests
    {
        private static Dictionary<string, string[]> Map()
        {
            FieldInfo f = typeof(Lang).GetField("Map", BindingFlags.NonPublic | BindingFlags.Static);
            return (Dictionary<string, string[]>)f.GetValue(null);
        }

        [Fact]
        public void CodesMatchNamesAndShorts()
        {
            Assert.Equal(9, Lang.Codes.Length);
            Assert.Equal(Lang.Codes.Length, Lang.Names.Length);
            Assert.Equal("zh", Lang.Codes[0]);
            Assert.Equal("en", Lang.Codes[1]);
        }

        [Fact]
        public void EveryKeyHasAllTranslations()
        {
            // 少一条 / 空串都会在这里炸，报出具体是哪个 key
            Lang.Validate();
            Assert.True(Lang.Count >= 170, "lang keys = " + Lang.Count);
        }

        [Fact]
        public void NoChineseLeaksIntoLatinOrCyrillicLanguages()
        {
            // 中文标点 + 汉字；日文(2)、韩文(3) 本来就含汉字，跳过
            Regex cjk = new Regex(@"[\u3000-\u303F\u4E00-\u9FFF\uFF00-\uFFEF]");
            int[] check = { 4, 5, 6, 7, 8 }; // pt, es, fr, it, ru

            List<string> bad = new List<string>();
            foreach (KeyValuePair<string, string[]> kv in Map())
            {
                string[] v = kv.Value;
                foreach (int i in check)
                {
                    if (i < v.Length && !string.IsNullOrEmpty(v[i]) && cjk.IsMatch(v[i]))
                    {
                        bad.Add(kv.Key + "[" + Lang.Codes[i] + "]=" + v[i]);
                    }
                }
            }

            Assert.True(bad.Count == 0, "Chinese text in non-Chinese translations: " + string.Join(" | ", bad.ToArray()));
        }

        [Fact]
        public void EveryLanguageResolvesRealText()
        {
            foreach (string code in Lang.Codes)
            {
                string previous = Lang.Code;
                Lang.Set(code);
                try
                {
                    string tip = Lang.T("trayName");
                    Assert.False(string.IsNullOrWhiteSpace(tip));
                    Assert.NotEqual("trayName", tip);
                }
                finally
                {
                    Lang.Set(previous);
                }
            }
        }

        [Fact]
        public void SystemDefaultIsAlwaysSupported()
        {
            Assert.True(Lang.IsKnown(Lang.SystemDefault()));
        }

        [Fact]
        public void UnknownCodeFallsBackToChinese()
        {
            Lang.Set("klingon");
            Assert.Equal("zh", Lang.Code);
        }
    }
}
