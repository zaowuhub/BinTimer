using System;
using Xunit;

namespace BinTimer.Tests
{
    /// <summary>极简 JSON 读取：清单里实际会遇到的形态都要能正确取出来。</summary>
    public class JsonTests
    {
        private const string Sample =
            "{\r\n" +
            "  \"version\": \"1.7.0\",\r\n" +
            "  \"size\": 285184,\r\n" +
            "  \"notes\": \"第一行\\n第二行 \\\"带引号\\\"\",\r\n" +
            "  \"notes_i18n\": {\r\n" +
            "    \"zh\": \"中文说明\",\r\n" +
            "    \"en\": \"English notes\",\r\n" +
            "    \"ja\": \"日本語の説明\"\r\n" +
            "  },\r\n" +
            "  \"urls\": [\r\n" +
            "    \"https://a.example/1.bin\",\r\n" +
            "    \"https://b.example/2.bin\"\r\n" +
            "  ],\r\n" +
            "  \"empty\": \"\"\r\n" +
            "}";

        [Fact]
        public void ReadsStringAndNumber()
        {
            Assert.Equal("1.7.0", Json.Value(Sample, "version"));
            Assert.Equal("285184", Json.Value(Sample, "size"));
        }

        [Fact]
        public void DecodesEscapes()
        {
            string notes = Json.Value(Sample, "notes");
            Assert.Contains("\n", notes);
            Assert.Contains("\"带引号\"", notes);
        }

        [Fact]
        public void ReadsNestedObject()
        {
            string obj = Json.Object(Sample, "notes_i18n");
            Assert.NotNull(obj);
            Assert.StartsWith("{", obj);
            Assert.EndsWith("}", obj);
            Assert.Equal("English notes", Json.Value(obj, "en"));
            Assert.Equal("日本語の説明", Json.Value(obj, "ja"));
        }

        [Fact]
        public void ReadsStringArray()
        {
            string[] urls = Json.Array(Sample, "urls");
            Assert.Equal(2, urls.Length);
            Assert.Equal("https://a.example/1.bin", urls[0]);
            Assert.Equal("https://b.example/2.bin", urls[1]);
        }

        [Fact]
        public void MissingKeyReturnsNullNotThrows()
        {
            Assert.Null(Json.Value(Sample, "nope"));
            Assert.Null(Json.Object(Sample, "nope"));
            Assert.Empty(Json.Array(Sample, "nope"));
            Assert.Null(Json.Value("", "version"));
            Assert.Null(Json.Value(null, "version"));
            Assert.Null(Json.Object("{\"a\":1}", "a"));
        }

        [Fact]
        public void KeyNameUsedAsValueDoesNotConfuseLookup()
        {
            // 值里出现同名文字时，只认后面跟冒号的键
            string json = "{\"note\": \"this notes_i18n string is just text\", \"notes_i18n\": {\"en\": \"ok\"}}";
            string obj = Json.Object(json, "notes_i18n");
            Assert.NotNull(obj);
            Assert.Equal("ok", Json.Value(obj, "en"));
        }

        [Fact]
        public void BracesInsideStringsDoNotBreakObjectScan()
        {
            string json = "{\"notes_i18n\": {\"zh\": \"大括号 { 和 } 都在字符串里\"}, \"x\": 1}";
            string obj = Json.Object(json, "notes_i18n");
            Assert.NotNull(obj);
            Assert.Equal("大括号 { 和 } 都在字符串里", Json.Value(obj, "zh"));
        }
    }
}
