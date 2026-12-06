using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Rougelike.Core.Json
{
    /// <summary>带类型化且永不抛异常的取值器的 JSON 对象。</summary>
    public sealed class JsonObject : Dictionary<string, object>
    {
        /// <summary>创建一个空对象。</summary>
        public JsonObject() { }
        /// <summary>浅拷贝另一个字典的键值；值本身（数组、子对象）仍被共享，不做深拷贝。</summary>
        public JsonObject(IDictionary<string, object> source) : base(source) { }

        /// <summary>取字符串；值不是字符串或缺键时返回 fallback，不做数字到文本的隐式转换。</summary>
        public string GetString(string key, string fallback = null)
            => TryGetValue(key, out var v) && v is string s ? s : fallback;

        /// <summary>
        /// 取整数：接受解析器产出的 double、整数以及可解析的字符串；
        /// double 直接强转（向零截断，不四舍五入），long 超出 int 范围时按低位截断，其余返回 fallback。
        /// </summary>
        public int GetInt(string key, int fallback = 0)
        {
            if (!TryGetValue(key, out var v)) return fallback;
            return v switch
            {
                int i => i,
                long l => (int)l,
                double d => (int)d,
                string s when int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) => parsed,
                _ => fallback
            };
        }

        /// <summary>
        /// 取浮点数：接受 int / long / double 与可解析字符串；
        /// 字符串按 InvariantCulture 解析（小数点固定为 '.'），其他类型返回 fallback。
        /// </summary>
        public double GetDouble(string key, double fallback = 0)
        {
            if (!TryGetValue(key, out var v)) return fallback;
            return v switch
            {
                int i => i,
                long l => l,
                double d => d,
                string s when double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) => parsed,
                _ => fallback
            };
        }

        /// <summary>
        /// 取布尔：接受 bool；数字按非零为真（绝对值不超过 double.Epsilon 视为 0）；
        /// 字符串交给 bool.TryParse（"true"/"True" 都行）；缺键或其他类型返回 fallback。
        /// </summary>
        public bool GetBool(string key, bool fallback = false)
        {
            if (!TryGetValue(key, out var v)) return fallback;
            return v switch
            {
                bool b => b,
                double d => Math.Abs(d) > double.Epsilon,
                string s when bool.TryParse(s, out var b) => b,
                _ => fallback
            };
        }

        /// <summary>取数组；缺键或值不是数组时返回 null（不抛异常）。</summary>
        public JsonArray GetArray(string key)
            => TryGetValue(key, out var v) && v is JsonArray a ? a : null;

        /// <summary>取子对象；缺键或值不是对象时返回 null（不抛异常）。</summary>
        public JsonObject GetObject(string key)
            => TryGetValue(key, out var v) && v is JsonObject o ? o : null;

        /// <summary>链式写入：赋值后返回自身，便于连续 Set。</summary>
        public JsonObject Set(string key, object value)
        {
            this[key] = value;
            return this;
        }
    }

    /// <summary>JSON 数组；元素是 string / double / bool / null 或嵌套容器。</summary>
    public sealed class JsonArray : List<object>
    {
        /// <summary>创建一个空数组。</summary>
        public JsonArray() { }
        /// <summary>用已有序列初始化；只复制元素引用，不深拷贝。</summary>
        public JsonArray(IEnumerable<object> source) : base(source) { }
    }

    /// <summary>
    /// 极简、无第三方依赖的 JSON 读写器，供 Unity 与 CLI 共用。
    /// 解析失败会抛 FormatException；成功后的取值走 JsonObject/JsonArray 的容错取值器。
    /// </summary>
    public static class Json
    {
        /// <summary>
        /// 把文本解析成 JsonObject / JsonArray / string / double / bool / null。
        /// 尾部除空白外还有内容也算错误，避免半截文件被静默接受。
        /// </summary>
        public static object Parse(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            var parser = new Parser(text);
            var value = parser.ParseValue();
            parser.SkipWhitespace();
            if (!parser.AtEnd) throw new FormatException($"Unexpected trailing content at {parser.Position}.");
            return value;
        }

        /// <summary>解析并要求根节点是对象；根不是对象时抛 FormatException。</summary>
        public static JsonObject ParseObject(string text)
            => Parse(text) as JsonObject ?? throw new FormatException("Expected a JSON object.");

        /// <summary>序列化成紧凑单行 JSON（无缩进），用于存盘与 HTTP 响应。</summary>
        public static string Stringify(object value)
        {
            var sb = new StringBuilder();
            Write(sb, value, false, 0);
            return sb.ToString();
        }

        /// <summary>序列化成带 2 空格缩进的多行 JSON，方便人读与 diff。</summary>
        public static string StringifyPretty(object value)
        {
            var sb = new StringBuilder();
            Write(sb, value, true, 0);
            return sb.ToString();
        }

        /// <summary>
        /// 按运行时类型分派写出。只接受 JSON 能表达的标量与两种容器，
        /// 其他类型直接抛错，而不是悄悄 ToString 出非法内容。
        /// </summary>
        private static void Write(StringBuilder sb, object value, bool pretty, int depth)
        {
            switch (value)
            {
                case null: sb.Append("null"); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case string s: WriteString(sb, s); break;
                case double d: sb.Append(FormatNumber(d)); break;
                case float f: sb.Append(FormatNumber(f)); break;
                case int i: sb.Append(i.ToString(CultureInfo.InvariantCulture)); break;
                case long l: sb.Append(l.ToString(CultureInfo.InvariantCulture)); break;
                case JsonObject obj:
                    WriteObject(sb, obj, pretty, depth);
                    break;
                case JsonArray arr:
                    WriteArray(sb, arr, pretty, depth);
                    break;
                default:
                    throw new FormatException($"Unsupported JSON value type '{value.GetType().Name}'.");
            }
        }

        /// <summary>输出对象：按字典枚举顺序（不排序）写键值；pretty 时每个成员独占一行。</summary>
        private static void WriteObject(StringBuilder sb, JsonObject obj, bool pretty, int depth)
        {
            sb.Append('{');
            var first = true;
            foreach (var kv in obj)
            {
                if (!first) sb.Append(',');
                first = false;
                if (pretty) sb.Append('\n').Append(new string(' ', (depth + 1) * 2));
                WriteString(sb, kv.Key);
                sb.Append(pretty ? ": " : ":");
                Write(sb, kv.Value, pretty, depth + 1);
            }
            if (!first && pretty) sb.Append('\n').Append(new string(' ', depth * 2));
            sb.Append('}');
        }

        /// <summary>输出数组：按元素顺序写入；pretty 时每个元素独占一行。</summary>
        private static void WriteArray(StringBuilder sb, JsonArray arr, bool pretty, int depth)
        {
            sb.Append('[');
            var first = true;
            foreach (var item in arr)
            {
                if (!first) sb.Append(',');
                first = false;
                if (pretty) sb.Append('\n').Append(new string(' ', (depth + 1) * 2));
                Write(sb, item, pretty, depth + 1);
            }
            if (!first && pretty) sb.Append('\n').Append(new string(' ', depth * 2));
            sb.Append(']');
        }

        /// <summary>
        /// 数字格式化：整数值（绝对值小于 1e15）写成不带小数点/指数的整数文本；
        /// 其余用 "R" 往返格式保留精度。NaN / Infinity 不是合法 JSON，直接抛错。
        /// </summary>
        private static string FormatNumber(double d)
        {
            if (double.IsNaN(d) || double.IsInfinity(d)) throw new FormatException("JSON cannot hold NaN or Infinity.");
            // 整数按整数写，避免存盘里出现 1.0000000000000002 之类的尾巴。
            if (Math.Abs(d - Math.Round(d)) < double.Epsilon && Math.Abs(d) < 1e15)
                return ((long)Math.Round(d)).ToString(CultureInfo.InvariantCulture);
            return d.ToString("R", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 写带引号的字符串：转义引号、反斜杠与所有控制字符（写成 \\u00XX）；
        /// 非 ASCII（含中文）原样输出，编码交给调用方（存盘与 HTTP 都按 UTF-8）。
        /// </summary>
        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (var c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        // 其余控制字符没有专用转义，只能退化成 \u00XX，否则 JSON 非法。
                        if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        /// <summary>单遍递归下降解析器：持有原文与读写游标，不自带缓冲。</summary>
        private sealed class Parser
        {
            private readonly string _text;
            private int _pos;

            /// <summary>保存待解析文本，游标从 0 开始。</summary>
            public Parser(string text) { _text = text; }
            /// <summary>是否已读到文本末尾。</summary>
            public bool AtEnd => _pos >= _text.Length;
            /// <summary>当前游标位置（0 基），错误信息用它指出出错位置。</summary>
            public int Position => _pos;

            /// <summary>跳过连续空白：空格、制表、换行以及 char.IsWhiteSpace 认定的其他字符。</summary>
            public void SkipWhitespace()
            {
                while (!AtEnd && char.IsWhiteSpace(_text[_pos])) _pos++;
            }

            /// <summary>
            /// 解析一个值：按首字符分派到对象、数组、字符串、true / false / null 或数字。
            /// 这里只要求“一个值”，根节点不是对象也合法。
            /// </summary>
            public object ParseValue()
            {
                SkipWhitespace();
                if (AtEnd) throw new FormatException("Unexpected end of JSON.");
                var c = _text[_pos];
                switch (c)
                {
                    case '{': return ParseObject();
                    case '[': return ParseArray();
                    case '"': return ParseString();
                    case 't': Expect("true"); return true;
                    case 'f': Expect("false"); return false;
                    case 'n': Expect("null"); return null;
                    default:
                        if (c == '-' || (c >= '0' && c <= '9')) return ParseNumber();
                        throw new FormatException($"Unexpected character '{c}' at {_pos}.");
                }
            }

            /// <summary>
            /// 解析对象：先吃掉左花括号，空对象直接返回；之后循环“键 : 值”，
            /// 逗号继续、右花括号收尾，其他情况一律报错。
            /// </summary>
            private JsonObject ParseObject()
            {
                var obj = new JsonObject();
                _pos++; // {
                SkipWhitespace();
                if (!AtEnd && _text[_pos] == '}') { _pos++; return obj; }
                while (true)
                {
                    SkipWhitespace();
                    if (AtEnd || _text[_pos] != '"') throw new FormatException($"Expected a property name at {_pos}.");
                    var key = ParseString();
                    SkipWhitespace();
                    if (AtEnd || _text[_pos] != ':') throw new FormatException($"Expected ':' at {_pos}.");
                    _pos++;
                    // 重复键按后者覆盖前者：这里直接写索引器，不报错，与常见 JSON 实现一致。
                    obj[key] = ParseValue();
                    SkipWhitespace();
                    if (AtEnd) throw new FormatException("Unterminated object.");
                    if (_text[_pos] == ',') { _pos++; continue; }
                    if (_text[_pos] == '}') { _pos++; return obj; }
                    throw new FormatException($"Expected ',' or '}}' at {_pos}.");
                }
            }

            /// <summary>
            /// 解析数组：吃掉左方括号，空数组直接返回；之后循环解析值，
            /// 逗号继续、右方括号收尾，其他情况报错。
            /// </summary>
            private JsonArray ParseArray()
            {
                var arr = new JsonArray();
                _pos++; // [
                SkipWhitespace();
                if (!AtEnd && _text[_pos] == ']') { _pos++; return arr; }
                while (true)
                {
                    arr.Add(ParseValue());
                    SkipWhitespace();
                    if (AtEnd) throw new FormatException("Unterminated array.");
                    if (_text[_pos] == ',') { _pos++; continue; }
                    if (_text[_pos] == ']') { _pos++; return arr; }
                    throw new FormatException($"Expected ',' or ']' at {_pos}.");
                }
            }

            /// <summary>
            /// 解析带引号字符串：逐字符读取，直到未转义的右引号；反斜杠后按转义表解码，
            /// \\u 后必须跟 4 位十六进制。未闭合、转义非法、\\u 截断都报错；
            /// 裸控制字符与代理对不做额外校验，按 UTF-16 原样保留。
            /// </summary>
            private string ParseString()
            {
                _pos++; // 开引号
                var sb = new StringBuilder();
                while (true)
                {
                    if (AtEnd) throw new FormatException("Unterminated string.");
                    var c = _text[_pos++];
                    if (c == '"') return sb.ToString();
                    // 绝大多数情况是普通字符，直接追加，避免每个字符都走转义分支。
                    if (c != '\\') { sb.Append(c); continue; }
                    if (AtEnd) throw new FormatException("Unterminated escape.");
                    var e = _text[_pos++];
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (_pos + 4 > _text.Length) throw new FormatException("Truncated unicode escape.");
                            sb.Append((char)int.Parse(_text.Substring(_pos, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                            _pos += 4;
                            break;
                        default: throw new FormatException($"Invalid escape '\\{e}' at {_pos}.");
                    }
                }
            }

            /// <summary>
            /// 解析数字：先吞掉可选负号，再宽松扫描数字记号，最后交给 double.TryParse 校验；
            /// 因为扫描允许连续的 +/-/./e，畸形记号（如 1-2）会在这里被 TryParse 判错。
            /// 所有数字统一返回 double（整数值也是），所以取值器必须处理 double。
            /// </summary>
            private double ParseNumber()
            {
                var start = _pos;
                if (_text[_pos] == '-') _pos++;
                while (!AtEnd && (char.IsDigit(_text[_pos]) || _text[_pos] == '.' || _text[_pos] == 'e' || _text[_pos] == 'E' || _text[_pos] == '+' || _text[_pos] == '-')) _pos++;
                var token = _text.Substring(start, _pos - start);
                if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                    throw new FormatException($"Invalid number '{token}' at {start}.");
                return value;
            }

            /// <summary>校对并前进固定字面量（true / false / null）；长度不足或不匹配抛错。</summary>
            private void Expect(string literal)
            {
                if (_pos + literal.Length > _text.Length || string.CompareOrdinal(_text, _pos, literal, 0, literal.Length) != 0)
                    throw new FormatException($"Expected '{literal}' at {_pos}.");
                _pos += literal.Length;
            }
        }
    }
}
