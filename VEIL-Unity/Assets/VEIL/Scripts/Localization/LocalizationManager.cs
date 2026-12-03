using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace VEIL.Localization
{
    public enum Language
    {
        English,
        Arabic
    }

    /// <summary>
    /// Runtime localization for English and Arabic. Loads VEIL/i18n tables from Resources,
    /// supports string formatting and flags RTL text direction for UI.
    /// </summary>
    public class LocalizationManager
    {
        private const string TableResource = "i18n/strings";

        private static LocalizationManager _instance;
        public static LocalizationManager Instance => _instance ??= new LocalizationManager();

        private readonly Dictionary<string, string> _english = new();
        private readonly Dictionary<string, string> _arabic = new();

        public Language Current { get; private set; } = Language.English;
        public bool IsRtl => Current == Language.Arabic;

        public event Action<Language> LanguageChanged;

        private bool _loaded;

        public void LoadTables()
        {
            if (_loaded) return;
            var text = Resources.Load<TextAsset>(TableResource);
            if (text == null)
            {
                Debug.LogError($"Localization: table not found at Resources/{TableResource}.json");
                return;
            }
            Parse(text.text);
            _loaded = true;
        }

        private void Parse(string json)
        {
            var flat = MiniJson.Parse(json) as Dictionary<string, object>;
            if (flat == null)
            {
                Debug.LogError("Localization: failed to parse localization table.");
                return;
            }
            foreach (var kv in flat)
            {
                if (kv.Key.EndsWith("_ar")) _arabic[kv.Key.Substring(0, kv.Key.Length - 3)] = kv.Value?.ToString() ?? "";
                else _english[kv.Key] = kv.Value?.ToString() ?? "";
            }
        }

        public void SetLanguage(Language language)
        {
            if (Current == language) return;
            Current = language;
            LoadTables();
            LanguageChanged?.Invoke(language);
        }

        public string Get(string key)
        {
            LoadTables();
            var table = Current == Language.Arabic ? _arabic : _english;
            if (table.TryGetValue(key, out var value)) return value;
            if (Current != Language.English && _english.TryGetValue(key, out var fallback)) return fallback;
            return key;
        }

        public string Format(string key, params object[] args)
        {
            return string.Format(CultureInfo.InvariantCulture, Get(key), args);
        }
    }

    /// <summary>Tiny JSON object parser for flat key/value tables (no external deps).</summary>
    internal static class MiniJson
    {
        public static object Parse(string json)
        {
            try
            {
                var reader = new JsonReader(json);
                return reader.ParseValue();
            }
            catch { return null; }
        }

        private class JsonReader
        {
            private readonly string _s;
            private int _i;
            public JsonReader(string s) { _s = s ?? ""; }
            private void SkipWs() { while (_i < _s.Length && char.IsWhiteSpace(_s[_i])) _i++; }
            private char Peek() { SkipWs(); return _i < _s.Length ? _s[_i] : '\0'; }
            private bool Eat(char c) { if (Peek() == c) { _i++; return true; } return false; }

            public object ParseValue()
            {
                char c = Peek();
                if (c == '{') return ParseObject();
                if (c == '[') return ParseArray();
                if (c == '"') return ParseString();
                if (c == '-' || char.IsDigit(c)) return ParseNumber();
                if (Match("true")) return true;
                if (Match("false")) return false;
                if (Match("null")) return null;
                return null;
            }

            private bool Match(string word)
            {
                SkipWs();
                if (_i + word.Length <= _s.Length && _s.Substring(_i, word.Length) == word)
                {
                    _i += word.Length;
                    return true;
                }
                return false;
            }

            private Dictionary<string, object> ParseObject()
            {
                var dict = new Dictionary<string, object>();
                Eat('{');
                while (Peek() != '}' && _i < _s.Length)
                {
                    string key = ParseString();
                    Eat(':');
                    dict[key] = ParseValue();
                    if (!Eat(',')) break;
                }
                Eat('}');
                return dict;
            }

            private List<object> ParseArray()
            {
                var list = new List<object>();
                Eat('[');
                while (Peek() != ']' && _i < _s.Length)
                {
                    list.Add(ParseValue());
                    if (!Eat(',')) break;
                }
                Eat(']');
                return list;
            }

            private string ParseString()
            {
                Eat('"');
                var sb = new System.Text.StringBuilder();
                while (_i < _s.Length)
                {
                    char c = _s[_i++];
                    if (c == '"') break;
                    if (c == '\\' && _i < _s.Length)
                    {
                        char e = _s[_i++];
                        sb.Append(e switch
                        {
                            'n' => '\n', 't' => '\t', 'r' => '\r',
                            '"' => '"', '\\' => '\\', '/' => '/',
                            _ => e
                        });
                    }
                    else sb.Append(c);
                }
                return sb.ToString();
            }

            private object ParseNumber()
            {
                int start = _i;
                while (_i < _s.Length && "-+.0123456789eE".IndexOf(_s[_i]) >= 0) _i++;
                string token = _s.Substring(start, _i - start);
                return double.Parse(token, CultureInfo.InvariantCulture);
            }
        }
    }
}
