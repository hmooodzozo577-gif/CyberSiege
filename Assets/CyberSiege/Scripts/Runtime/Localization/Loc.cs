using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CyberSiege
{
    /// <summary>A localization key passed as a format argument; it resolves in the current language when formatted.</summary>
    public readonly struct LocKey
    {
        public readonly string Key;

        public LocKey(string key)
        {
            Key = key;
        }

        public override string ToString() => Loc.Get(Key);
    }

    /// <summary>
    /// Lightweight string tables: Resources/CyberSiege/Localization/strings_en.txt and strings_ar.txt
    /// (one "key&lt;TAB&gt;value" per line, \n for line breaks). Chosen over the Unity Localization package
    /// because Arabic shaping/bidi is done by our own TextShaping step for the legacy uGUI Text component.
    /// </summary>
    public static class Loc
    {
        public const string Arabic = "ar";
        public const string English = "en";
        public const string ResourceFolder = "CyberSiege/Localization/";

        static Dictionary<string, Dictionary<string, string>> tables;
        static string language = English;

        public static event Action LanguageChanged;

        public static string Language => language;
        public static bool IsRtl => language == Arabic;

        public static void SetLanguage(string lang, bool force = false)
        {
            if (lang != Arabic && lang != English) lang = English;
            if (!force && lang == language) return;
            language = lang;
            LanguageChanged?.Invoke();
        }

        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            EnsureLoaded();
            if (tables.TryGetValue(language, out var t) && t.TryGetValue(key, out var v)) return v;
            if (tables.TryGetValue(English, out var en) && en.TryGetValue(key, out v)) return v;
            return "#" + key;
        }

        public static string Get(string key, string lang)
        {
            EnsureLoaded();
            return tables.TryGetValue(lang, out var t) && t.TryGetValue(key, out var v) ? v : null;
        }

        public static string Format(string key, params object[] args)
        {
            string f = Get(key);
            if (args == null || args.Length == 0) return f;
            try
            {
                return string.Format(CultureInfo.InvariantCulture, f, args);
            }
            catch (FormatException)
            {
                return f;
            }
        }

        public static bool Has(string lang, string key)
        {
            EnsureLoaded();
            return tables.TryGetValue(lang, out var t) && t.ContainsKey(key);
        }

        public static IReadOnlyCollection<string> KeysFor(string lang)
        {
            EnsureLoaded();
            return tables.TryGetValue(lang, out var t) ? (IReadOnlyCollection<string>)t.Keys : Array.Empty<string>();
        }

        public static void Reload() => tables = null;

        public static Dictionary<string, string> ParseTable(string text)
        {
            var d = new Dictionary<string, string>();
            if (string.IsNullOrEmpty(text)) return d;
            foreach (var raw in text.TrimStart('﻿').Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                int tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                string key = line.Substring(0, tab).Trim();
                string value = line.Substring(tab + 1).Replace("\\n", "\n");
                d[key] = value;
            }
            return d;
        }

        static void EnsureLoaded()
        {
            if (tables != null) return;
            tables = new Dictionary<string, Dictionary<string, string>>();
            foreach (var lang in new[] { English, Arabic })
            {
                var asset = Resources.Load<TextAsset>(ResourceFolder + "strings_" + lang);
                if (asset == null) Debug.LogError("[Loc] Missing string table for " + lang);
                tables[lang] = asset != null ? ParseTable(asset.text) : new Dictionary<string, string>();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            LanguageChanged = null;
            tables = null;
            language = English;
        }
    }
}
