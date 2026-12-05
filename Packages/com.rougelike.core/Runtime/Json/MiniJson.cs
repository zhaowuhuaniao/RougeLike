using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Rougelike.Core.Json
{
    /// <summary>A JSON object with typed, total (never-throwing) accessors.</summary>
    public sealed class JsonObject : Dictionary<string, object>
    {
        public JsonObject() { }
        public JsonObject(IDictionary<string, object> source) : base(source) { }

        public string GetString(string key, string fallback = null)
            => TryGetValue(key, out var v) && v is string s ? s : fallback;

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

        public JsonArray GetArray(string key)
            => TryGetValue(key, out var v) && v is JsonArray a ? a : null;

        public JsonObject GetObject(string key)
            => TryGetValue(key, out var v) && v is JsonObject o ? o : null;

        public JsonObject Set(string key, object value)
        {
            this[key] = value;
            return this;
        }
    }

    public sealed class JsonArray : List<object>
    {
        public JsonArray() { }
        public JsonArray(IEnumerable<object> source) : base(source) { }
    }

    /// <summary>Minimal dependency-free JSON reader/writer shared by Unity and the CLI.</summary>
    public static class Json
    {
        public static object Parse(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            var parser = new Parser(text);
            var value = parser.ParseValue();
            parser.SkipWhitespace();
            if (!parser.AtEnd) throw new FormatException($"Unexpected trailing content at {parser.Position}.");
            return value;
        }

        public static JsonObject ParseObject(string text)
            => Parse(text) as JsonObject ?? throw new FormatException("Expected a JSON object.");

        public static string Stringify(object value)
        {
            var sb = new StringBuilder();
            Write(sb, value, false, 0);
            return sb.ToString();
        }

        public static string StringifyPretty(object value)
        {
            var sb = new StringBuilder();
            Write(sb, value, true, 0);
            return sb.ToString();
        }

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

        private static string FormatNumber(double d)
        {
            if (double.IsNaN(d) || double.IsInfinity(d)) throw new FormatException("JSON cannot hold NaN or Infinity.");
            if (Math.Abs(d - Math.Round(d)) < double.Epsilon && Math.Abs(d) < 1e15)
                return ((long)Math.Round(d)).ToString(CultureInfo.InvariantCulture);
            return d.ToString("R", CultureInfo.InvariantCulture);
        }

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
                        if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        private sealed class Parser
        {
            private readonly string _text;
            private int _pos;

            public Parser(string text) { _text = text; }
            public bool AtEnd => _pos >= _text.Length;
            public int Position => _pos;

            public void SkipWhitespace()
            {
                while (!AtEnd && char.IsWhiteSpace(_text[_pos])) _pos++;
            }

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
                    obj[key] = ParseValue();
                    SkipWhitespace();
                    if (AtEnd) throw new FormatException("Unterminated object.");
                    if (_text[_pos] == ',') { _pos++; continue; }
                    if (_text[_pos] == '}') { _pos++; return obj; }
                    throw new FormatException($"Expected ',' or '}}' at {_pos}.");
                }
            }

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

            private string ParseString()
            {
                _pos++; // opening quote
                var sb = new StringBuilder();
                while (true)
                {
                    if (AtEnd) throw new FormatException("Unterminated string.");
                    var c = _text[_pos++];
                    if (c == '"') return sb.ToString();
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

            private void Expect(string literal)
            {
                if (_pos + literal.Length > _text.Length || string.CompareOrdinal(_text, _pos, literal, 0, literal.Length) != 0)
                    throw new FormatException($"Expected '{literal}' at {_pos}.");
                _pos += literal.Length;
            }
        }
    }
}
