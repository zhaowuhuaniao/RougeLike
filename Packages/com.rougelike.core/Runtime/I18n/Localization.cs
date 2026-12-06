using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Rougelike.Core.I18n
{
    /// <summary>支持引号处理的 CSV 读取器，用于 ui.csv 翻译表。</summary>
    public static class CsvTable
    {
        /// <summary>
        /// 把整段 CSV 解析成“行 → 单元格”列表：支持双引号包裹、字段内逗号、
        /// 两个连续引号表示一个转义引号；\r 被丢弃，\n 结束一行。
        /// </summary>
        public static List<string[]> Parse(string text)
        {
            var rows = new List<string[]>();
            if (string.IsNullOrEmpty(text)) return rows;

            var row = new List<string>();
            var field = new StringBuilder();
            var inQuotes = false;

            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else field.Append(c);
                    continue;
                }

                switch (c)
                {
                    case '"': inQuotes = true; break;
                    case ',': row.Add(field.ToString()); field.Clear(); break;
                    case '\r': break;
                    case '\n':
                        row.Add(field.ToString()); field.Clear();
                        rows.Add(row.ToArray());
                        row.Clear();
                        break;
                    default: field.Append(c); break;
                }
            }

            if (field.Length > 0 || row.Count > 0)
            {
                row.Add(field.ToString());
                rows.Add(row.ToArray());
            }
            return rows;
        }
    }

    /// <summary>
    /// UI 文案表。所有可见字符串都按 key 查表，代码里不写死 UI 文案。
    /// 未知 key 会被记录下来而不是静默渲染，因此 --check 与 --shot 可以报告它们。
    /// </summary>
    public sealed class Localization
    {
        public const string KeyColumn = "key";
        private readonly Dictionary<string, Dictionary<string, string>> _byKey =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        private readonly List<string> _languages = new List<string>();
        private readonly List<string> _missing = new List<string>();
        private readonly List<string> _malformed = new List<string>();
        private readonly Dictionary<string, string> _missingSet = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>建一张空的文案表，并指定当前语言；调用 LoadCsv 之后才有内容。</summary>
        public Localization(string language = "zh")
        {
            CurrentLanguage = language;
        }

        public string CurrentLanguage { get; set; }

        public IReadOnlyList<string> Languages => _languages;

        public IReadOnlyList<string> MissingKeys => _missing;

        public IReadOnlyList<string> MalformedRows => _malformed;

        public int KeyCount => _byKey.Count;

        /// <summary>
        /// 用 ui.csv 文本重建整张表：首行是语言列名，首列是 key；
        /// 以 # 开头的行视为注释，缺译文的 key 会被记录到 MalformedRows。
        /// </summary>
        public void LoadCsv(string csvText)
        {
            _byKey.Clear();
            _languages.Clear();
            _missing.Clear();
            _malformed.Clear();
            _missingSet.Clear();

            var rows = CsvTable.Parse(csvText);
            if (rows.Count == 0) return;

            var header = rows[0];
            for (var c = 1; c < header.Length; c++)
            {
                var lang = header[c].Trim();
                if (lang.Length > 0) _languages.Add(lang);
            }

            for (var r = 1; r < rows.Count; r++)
            {
                var cells = rows[r];
                if (cells.Length == 0) continue;
                var key = cells[0].Trim();
                if (key.Length == 0 || key.StartsWith("#", StringComparison.Ordinal)) continue;

                var translations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (var c = 1; c < cells.Length && c <= _languages.Count; c++)
                    translations[_languages[c - 1]] = cells[c];

                foreach (var lang in _languages)
                {
                    if (!translations.TryGetValue(lang, out var value) || string.IsNullOrWhiteSpace(value))
                        _malformed.Add($"{key}: missing '{lang}' translation");
                }

                _byKey[key] = translations;
            }
        }

        /// <summary>表中是否有该 key（不看当前语言是否有译文）。</summary>
        public bool Has(string key) => key != null && _byKey.ContainsKey(key);

        /// <summary>
        /// 按 key 取当前语言文案；当前语言缺失时回退到表里第一个有译文的语言。
        /// 未知 key 会被记录并返回 "[key]"，让缺失在界面上可见而不是静默变空。
        /// </summary>
        public string T(string key, params object[] args)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (!_byKey.TryGetValue(key, out var translations))
            {
                if (!_missingSet.ContainsKey(key))
                {
                    _missingSet[key] = key;
                    _missing.Add(key);
                }
                return $"[{key}]";
            }

            if (!translations.TryGetValue(CurrentLanguage, out var text) || string.IsNullOrEmpty(text))
            {
                // 当前语言没译文时按表头顺序找第一个非空译文，保证界面不出现空白。
                foreach (var lang in _languages)
                {
                    if (translations.TryGetValue(lang, out text) && !string.IsNullOrEmpty(text)) break;
                }
            }

            if (string.IsNullOrEmpty(text)) return $"[{key}]";
            return args != null && args.Length > 0
                ? string.Format(CultureInfo.InvariantCulture, text, args)
                : text;
        }

        /// <summary>表中存在的 key，供 --check 确认内容引用都能解析。</summary>
        public IEnumerable<string> Keys => _byKey.Keys;
    }
}
