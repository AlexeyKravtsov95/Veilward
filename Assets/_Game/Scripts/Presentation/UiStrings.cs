using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Veilward.Presentation
{
    public static class UiStrings
    {
        internal const string EnglishResource = "VeilwardUiEn";
        private static readonly Lazy<Dictionary<string, string>> English = new Lazy<Dictionary<string, string>>(LoadEnglish);

        public static string Get(string key) => English.Value.TryGetValue(key, out var value)
            ? value
            : throw new KeyNotFoundException($"Missing English UI string: {key}");

        public static string Format(string key, object first) =>
            string.Format(CultureInfo.InvariantCulture, Get(key), first);

        public static string Format(string key, object first, object second) =>
            string.Format(CultureInfo.InvariantCulture, Get(key), first, second);

        public static string Format(string key, object first, object second, object third) =>
            string.Format(CultureInfo.InvariantCulture, Get(key), first, second, third);

        public static string Format(string key, params object[] arguments) =>
            string.Format(CultureInfo.InvariantCulture, Get(key), arguments);

        private static Dictionary<string, string> LoadEnglish()
        {
            var asset = Resources.Load<TextAsset>(EnglishResource);
            if (asset == null) throw new InvalidOperationException($"Missing UI string table: {EnglishResource}");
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
