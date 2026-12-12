using System;
using System.Collections.Generic;
using System.Text;

namespace BinTimer
{
    /// <summary>
    /// 极简 JSON 读取：只认更新清单用到的形态（对象、字符串、数字、字符串数组）。
    /// 不引第三方库、不建 DOM——单文件 exe 的体积和启动速度都要照顾。
    /// 纯逻辑，不碰文件/界面/网络，可被单测直接链接。
    /// </summary>
    public static class Json
    {
        /// <summary>取 key 的值（字符串会反转义，数字原样返回）。缺失返回 null。</summary>
        public static string Value(string json, string key)
        {
            if (string.IsNullOrEmpty(json)) return null;
            int i = ValueStart(json, key);
            if (i < 0) return null;

            if (json[i] == '"') return ReadString(json, ref i);

            int start = i;
            while (i < json.Length && "-+.0123456789eE".IndexOf(json[i]) >= 0) i++;
            return i > start ? json.Substring(start, i - start) : null;
        }

        /// <summary>取 key 对应的原始对象文本（含外层大括号），用于再往里读一层。缺失返回 null。</summary>
        public static string Object(string json, string key)
        {
            if (string.IsNullOrEmpty(json)) return null;
            int i = ValueStart(json, key);
            if (i < 0 || json[i] != '{') return null;

            int start = i;
            int depth = 0;
            bool inString = false;
            while (i < json.Length)
            {
                char c = json[i];
                if (inString)
                {
                    if (c == '\\' && i + 1 < json.Length) { i += 2; continue; }
                    if (c == '"') inString = false;
                    i++;
                    continue;
                }
                if (c == '"') { inString = true; i++; continue; }
                if (c == '{') depth++;
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0) return json.Substring(start, i - start + 1);
                }
                i++;
            }
            return null;
        }

        /// <summary>取 key 对应的字符串数组；非字符串元素会被忽略。</summary>
        public static string[] Array(string json, string key)
        {
            List<string> list = new List<string>();
            if (string.IsNullOrEmpty(json)) return list.ToArray();

            int i = ValueStart(json, key);
            if (i < 0 || json[i] != '[') return list.ToArray();

            i++;
            while (i < json.Length)
            {
                char c = json[i];
                if (c == ']') break;
                if (c == ',') { i++; continue; }
                if (c == '"')
                {
                    string s = ReadString(json, ref i);
                    if (!string.IsNullOrEmpty(s)) list.Add(s.Trim());
                    continue;
                }
                i++; // 数字、空白、其它类型一律跳过
            }
            return list.ToArray();
        }

        /// <summary>定位 key 的值起点；只认 “key” 后面紧跟冒号的形式，避免撞上同名的字符串值。</summary>
        private static int ValueStart(string json, string key)
        {
            string token = "\"" + key + "\"";
            int from = 0;
            while (true)
            {
                int i = json.IndexOf(token, from, StringComparison.Ordinal);
                if (i < 0) return -1;

                int j = i + token.Length;
                while (j < json.Length && IsSpace(json[j])) j++;
                if (j < json.Length && json[j] == ':')
                {
                    j++;
                    while (j < json.Length && IsSpace(json[j])) j++;
                    return j < json.Length ? j : -1;
                }
                from = i + token.Length;
            }
        }

        /// <summary>从引号后读到配对引号，处理 \" \\ \/ \n \r \t \b \f \uXXXX。</summary>
        private static string ReadString(string json, ref int i)
        {
            if (i < json.Length && json[i] == '"') i++;
            StringBuilder sb = new StringBuilder();

            while (i < json.Length)
            {
                char c = json[i];
                if (c == '"') { i++; break; }
                if (c == '\\' && i + 1 < json.Length)
                {
                    i++;
                    char e = json[i];
                    if (e == 'n') sb.Append('\n');
                    else if (e == 'r') sb.Append('\r');
                    else if (e == 't') sb.Append('\t');
                    else if (e == 'b') sb.Append('\b');
                    else if (e == 'f') sb.Append('\f');
                    else if (e == 'u' && i + 4 < json.Length)
                    {
                        int code;
                        if (int.TryParse(json.Substring(i + 1, 4), System.Globalization.NumberStyles.HexNumber,
                                         System.Globalization.CultureInfo.InvariantCulture, out code))
                        {
                            sb.Append((char)code);
                            i += 4;
                        }
                    }
                    else sb.Append(e); // \" \\ \/ 等
                    i++;
                    continue;
                }
                sb.Append(c);
                i++;
            }
            return sb.ToString();
        }

        private static bool IsSpace(char c)
        {
            return c == ' ' || c == '\t' || c == '\r' || c == '\n';
        }
    }
}
