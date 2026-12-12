using System;
using Xunit;

namespace BinTimer.Tests
{
    /// <summary>version.json 解析与「更新说明按语言分列」的取值规则。</summary>
    public class ManifestTests
    {
        private const string Multi =
            "{\"version\":\"1.7.0\",\"date\":\"2026-12-20\",\"size\":300000," +
            "\"sha256\":\"abc123\"," +
            "\"notes\":\"fallback text\"," +
            "\"notes_i18n\":{\"zh\":\"中文说明\",\"en\":\"English notes\",\"ja\":\"日本語\"}," +
            "\"urls\":[\"https://a/1.bin\",\"https://b/2.bin\"]}";

        private const string Legacy =
            "{\"version\":\"1.7.0\",\"size\":300000,\"sha256\":\"abc123\"," +
            "\"notes\":\"only one note \\n second line\",\"urls\":[\"https://a/1.bin\"]}";

        [Fact]
        public void ParsesBasicFields()
        {
            ManifestInfo m = Manifest.Parse(Multi, "zh");
            Assert.Equal("1.7.0", m.VersionText);
            Assert.Equal(300000, m.Size);
            Assert.Equal("abc123", m.Sha256);
            Assert.Equal(2, m.Urls.Length);
        }

        [Theory]
        [InlineData("zh", "中文说明")]
        [InlineData("en", "English notes")]
        [InlineData("ja", "日本語")]
        public void PicksNotesByLanguage(string code, string expected)
        {
            Assert.Equal(expected, Manifest.Parse(Multi, code).Notes);
        }

        [Fact]
        public void MissingLanguageFallsBackToEnglish()
        {
            Assert.Equal("English notes", Manifest.Parse(Multi, "ru").Notes);
        }

        [Fact]
        public void EnglishMissingFallsBackToChinese()
        {
            string json = "{\"version\":\"1.7.0\",\"notes\":\"fb\"," +
                          "\"notes_i18n\":{\"zh\":\"只有中文\",\"ja\":\"日本語\"}}";
            Assert.Equal("只有中文", Manifest.Parse(json, "fr").Notes);
        }

        [Fact]
        public void LegacySingleNoteStillWorks()
        {
            ManifestInfo m = Manifest.Parse(Legacy, "ru");
            Assert.Contains("only one note", m.Notes);
            Assert.Contains("\n", m.Notes);
            Assert.Equal("only one note \r\n second line", m.Notes);
        }

        [Fact]
        public void EmptyI18nFallsBackToNotes()
        {
            string json = "{\"version\":\"1.7.0\",\"notes\":\"plain\"," +
                          "\"notes_i18n\":{\"zh\":\"  \",\"en\":\"\"}}";
            Assert.Equal("plain", Manifest.Parse(json, "zh").Notes);
        }

        [Fact]
        public void BadJsonYieldsEmptyFieldsNotThrow()
        {
            ManifestInfo m = Manifest.Parse("not json at all", "en");
            Assert.Equal("", m.VersionText);
            Assert.Equal(0, m.Size);
            Assert.Empty(m.Urls);
            Assert.Equal("", m.Notes);
        }

        [Fact]
        public void NegativeOrZeroSizeIsIgnored()
        {
            ManifestInfo m = Manifest.Parse("{\"version\":\"1.0.0\",\"size\":0}", "en");
            Assert.Equal(0, m.Size);
        }

        [Theory]
        [InlineData("1054571690a0633601b3312f001225f0216712f4ebb9aac34cd24092df4ccc84", true)]
        [InlineData("1054571690A0633601B3312F001225F0216712F4EBB9AAC34CD24092DF4CCC84", true)]
        [InlineData("", false)]
        [InlineData("abc123", false)]
        [InlineData("1054571690a0633601b3312f001225f0216712f4ebb9aac34cd24092df4ccc8", false)]   // 63 位
        [InlineData("1054571690a0633601b3312f001225f0216712f4ebb9aac34cd24092df4ccc849", false)]  // 65 位
        [InlineData("zz4571690a0633601b3312f001225f0216712f4ebb9aac34cd24092df4ccc84", false)]    // 非十六进制
        public void Sha256ShapeIsEnforced(string sha, bool ok)
        {
            // 下载前用它做 fail-closed 判断：形状不对就当清单没有哈希，直接拒绝安装
            Assert.Equal(ok, Manifest.IsSha256(sha));
        }
    }
}
