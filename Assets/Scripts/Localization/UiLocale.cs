using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ImHuman.Localization
{
    // UI only. Never feed player-authored names, chat, questions or answers into this catalog.
    public static class UiLocale
    {
        [Serializable] public sealed class Entry { public string key, ro, en, ru; }
        [Serializable] private sealed class Catalog { public Entry[] entries; }
        private static readonly Dictionary<string, Entry> entries = new(StringComparer.Ordinal);
        private static bool loaded;
        private static string language;
        public static event Action Changed;
        public static string Language
        {
            get
            {
                if (language == null)
                {
                    int previous = PlayerPrefs.GetInt("ShipMenu.Language", 0);
                    language = PlayerPrefs.GetString("ShipMenu.UiLanguage", previous == 2 ? "en" : previous == 4 ? "ru" : "ro");
                    if (language is not ("ro" or "en" or "ru")) language = "ro";
                }
                return language;
            }
        }
        public static void SetLanguage(string code, bool persist = true)
        {
            if (code is not ("ro" or "en" or "ru")) code = "ro";
            if (Language == code) return;
            language = code;
            if (persist) { PlayerPrefs.SetString("ShipMenu.UiLanguage", code); PlayerPrefs.Save(); }
            Changed?.Invoke();
        }
        private static void Load()
        {
            if (loaded) return;
            loaded = true;
            var asset = Resources.Load<TextAsset>("Localization/ui");
            if (asset == null) { Debug.LogError("Missing UI localization catalog"); return; }
            foreach (var e in JsonUtility.FromJson<Catalog>(asset.text).entries)
            {
                entries[string.IsNullOrEmpty(e.key) ? e.ro : e.key] = e;
            }
        }
        public static bool Has(string source) { Load(); return source != null && entries.ContainsKey(source); }
        public static string T(string source)
        {
            Load();
            if (source == null || !entries.TryGetValue(source, out var e)) return source;
            return Language == "en" ? e.en : Language == "ru" ? e.ru : e.ro;
        }
        public static string F(string source, params object[] values) => string.Format(CultureInfo.InvariantCulture, T(source), values);
        public static string Error(string value)
        {
            string key = "error." + value;
            return Has(key) ? T(key) : T(value);
        }
        public static string Phase(string phase) => phase switch
        {
            "QUESTION" => T("ÎNTREBARE"), "ANSWER" => T("RĂSPUNS"),
            "VOTE" => T("Vot"), "REVEAL" => T("DEZVĂLUIRE"),
            "FINISHED" => T("FINAL"), "LOBBY" => T("Lobby"), _ => phase
        };
        public static Entry[] CatalogEntries()
        { Load(); var result = new Entry[entries.Count]; entries.Values.CopyTo(result, 0); return result; }
    }
}
