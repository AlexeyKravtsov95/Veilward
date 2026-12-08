using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Veilward.Presentation
{
    internal enum UiLanguage
    {
        English,
        Russian
    }

    public static class UiStrings
    {
        internal const string EnglishResource = "VeilwardUiEn";
        internal const string RussianResource = "VeilwardUiRu";
        internal const string LanguagePreferenceKey = "veilward.ui.language";
        private static readonly Lazy<Dictionary<string, string>> English = new(() => Load(EnglishResource));
        private static readonly Lazy<Dictionary<string, string>> Russian = new(() => Load(RussianResource));
        private static readonly CultureInfo RussianCulture = CultureInfo.GetCultureInfo("ru-RU");
        private static UiLanguage? _language;

        internal static event Action LanguageChanged;
        internal static UiLanguage Language => _language ??= PlayerPrefs.GetString(LanguagePreferenceKey) == "ru"
            ? UiLanguage.Russian : UiLanguage.English;
        internal static CultureInfo Culture => Language == UiLanguage.Russian ? RussianCulture : CultureInfo.InvariantCulture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ReloadLanguage() => _language = null;

        internal static void SetLanguage(UiLanguage language)
        {
            if (Language == language) return;
            _language = language;
            PlayerPrefs.SetString(LanguagePreferenceKey, language == UiLanguage.Russian ? "ru" : "en");
            PlayerPrefs.Save();
            LanguageChanged?.Invoke();
        }

        public static string Get(string key)
        {
            var table = Language == UiLanguage.Russian ? Russian.Value : English.Value;
            return table.TryGetValue(key, out var value)
                ? value
                : throw new KeyNotFoundException($"Missing {Language} UI string: {key}");
        }

        public static string Format(string key, object first) =>
            string.Format(Culture, Get(key), first);

        public static string Format(string key, object first, object second) =>
            string.Format(Culture, Get(key), first, second);

        public static string Format(string key, object first, object second, object third) =>
            string.Format(Culture, Get(key), first, second, third);

        public static string Format(string key, params object[] arguments) =>
            string.Format(Culture, Get(key), arguments);

        private static Dictionary<string, string> Load(string resource)
        {
            var asset = Resources.Load<TextAsset>(resource);
            if (asset == null) throw new InvalidOperationException($"Missing UI string table: {resource}");
            return Parse(asset.text);
        }

        internal static Dictionary<string, string> Parse(string json)
        {
            var table = JsonUtility.FromJson<Table>(json);
            if (table?.entries == null || table.entries.Length == 0)
                throw new FormatException("The UI string table is empty.");

            var entries = new Dictionary<string, string>(table.entries.Length, StringComparer.Ordinal);
            foreach (var entry in table.entries)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.key) || string.IsNullOrWhiteSpace(entry.value))
                    throw new FormatException("UI strings require a key and value.");
                if (!entries.TryAdd(entry.key, entry.value))
                    throw new FormatException($"Duplicate UI string key: {entry.key}");
            }
            return entries;
        }

        [Serializable]
        private sealed class Table
        {
            public Entry[] entries;
        }

        [Serializable]
        private sealed class Entry
        {
            public string key;
            public string value;
        }
    }
}
