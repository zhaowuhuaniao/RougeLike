using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Rougelike.Core.I18n
{
    /// <summary>Quote-aware CSV reader used for the ui.csv translation table.</summary>
    public static class CsvTable
    {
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
    /// UI text table. Every visible string is looked up by key; no literal UI text lives
    /// in code. Unknown keys are recorded rather than silently rendered, so --check and
    /// --shot can report them.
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

        public Localization(string language = "zh")
        {
            CurrentLanguage = language;
        }

        public string CurrentLanguage { get; set; }

        public IReadOnlyList<string> Languages => _languages;

        public IReadOnlyList<string> MissingKeys => _missing;

        public IReadOnlyList<string> MalformedRows => _malformed;

        public int KeyCount => _byKey.Count;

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

        public bool Has(string key) => key != null && _byKey.ContainsKey(key);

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

        /// <summary>Keys present in the table, for --check to confirm content references resolve.</summary>
        public IEnumerable<string> Keys => _byKey.Keys;
    }
}
