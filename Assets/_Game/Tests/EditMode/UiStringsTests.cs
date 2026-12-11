using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Veilward.Presentation;
using Veilward.Tests.Shared;

namespace Veilward.Tests.EditMode
{
    [SetUpFixture]
    public sealed class EditModeUiLocale
    {
        private EnglishUiPreference _preference;

        [OneTimeSetUp]
        public void SetUp() => _preference = new EnglishUiPreference(UiStrings.LanguagePreferenceKey, UiStrings.ReloadLanguage);

        [OneTimeTearDown]
        public void TearDown() => _preference.Dispose();
    }

    public sealed class UiStringsTests
    {
        private EnglishUiPreference _preference;

        [SetUp]
        public void StartWithEnglish() => _preference = new EnglishUiPreference(UiStrings.LanguagePreferenceKey, UiStrings.ReloadLanguage);

        [TearDown]
        public void RestoreLanguage() => _preference.Dispose();

        [Test]
        public void RegLoc01_EnglishResourceContainsValidUniqueStringsAndTemplates()
        {
            var asset = Resources.Load<TextAsset>(UiStrings.EnglishResource);
            Assert.That(asset, Is.Not.Null);
            var strings = UiStrings.Parse(asset.text);
            foreach (var (key, value) in strings)
            {
                Assert.That(key, Does.Match(@"^[a-z][a-z0-9_]*(\.[a-z][a-z0-9_]*)+$"));
                if (key != "settings.language.ru")
                    Assert.That(value, Does.Not.Match(@"\p{IsCyrillic}"), key);
                var indices = Regex.Matches(value, @"\{(\d+)").Cast<Match>()
                    .Select(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture))
                    .Distinct().OrderBy(index => index).ToArray();
                Assert.That(indices, Is.EqualTo(Enumerable.Range(0, indices.Length)), key);
                Assert.DoesNotThrow(() => UiStrings.Format(key, new object[indices.Length]), key);
            }
            Assert.Throws<KeyNotFoundException>(() => UiStrings.Get("test.unknown_key"));
        }

        [Test]
        public void RegLoc04_RussianHasTheSameKeysAndCompositeFormatArguments()
        {
            var english = LoadTable(UiStrings.EnglishResource);
            var russian = LoadTable(UiStrings.RussianResource);
            Assert.That(russian.Keys, Is.EquivalentTo(english.Keys));
            foreach (var (key, value) in english)
            {
                var arguments = FormatArguments(value).ToArray();
                Assert.That(FormatArguments(russian[key]), Is.EquivalentTo(arguments), key);
                Assert.That(Regex.Matches(russian[key], @"</?\w+[^>]*>").Select(match => match.Value),
                    Is.EqualTo(Regex.Matches(value, @"</?\w+[^>]*>").Select(match => match.Value)), key);
                Assert.That(russian[key].Count(c => c == '\n'), Is.EqualTo(value.Count(c => c == '\n')), key);

                var count = Regex.Matches(value, @"\{(\d+)").Select(match => int.Parse(match.Groups[1].Value))
                    .DefaultIfEmpty(-1).Max() + 1;
                Assert.DoesNotThrow(() => string.Format(CultureInfo.GetCultureInfo("ru-RU"), russian[key], new object[count]), key);
            }
        }

        [Test]
        public void RegLoc04_ProductionFontsContainCyrillicGlyphs()
        {
            var russian = LoadTable(UiStrings.RussianResource);
            var cyrillic = russian.Values.SelectMany(value => value).Where(c => c >= '\u0400' && c <= '\u04ff').Distinct().ToArray();
            Assert.That(cyrillic, Has.Member('ё').And.Member('Я'));
            var fonts = new[]
            {
                Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"),
                AssetDatabase.LoadAssetAtPath<Font>("Assets/_Game/Art/UI/InkAndLanterns/CormorantGaramond-BoldItalic.ttf")
            };
            foreach (var font in fonts)
            {
                Assert.That(font, Is.Not.Null);
                foreach (var glyph in cyrillic)
                    Assert.That(font.HasCharacter(glyph), Is.True, $"{font.name}: {glyph}");
            }
        }

        [Test]
        public void RegLoc04_RussianNumbersAndLineBreaksFollowTheSelectedLanguage()
        {
            Assert.That(UiStrings.Language, Is.EqualTo(UiLanguage.English));
            PlayerPrefs.SetString(UiStrings.LanguagePreferenceKey, "unknown");
            UiStrings.ReloadLanguage();
            Assert.That(UiStrings.Language, Is.EqualTo(UiLanguage.English));
            UiStrings.SetLanguage(UiLanguage.Russian);

            Assert.That(UiStrings.Format("tower.stats.compact", 35, 2.75, 0.6),
                Is.EqualTo("Урон 35 · Радиус 2,75 · 0,6/с"));
            Assert.That(UiStrings.Format("campaign.mission.locked", "Обсерватория", "Мост между островами"),
                Is.EqualTo("Обсерватория\n<size=16>Пройдите «Мост между островами»</size>"));
            Assert.That(UiStrings.Format("result.details", "Сердце Печати выстояло.", 8, 8, 29, 12, 150),
                Is.EqualTo("Сердце Печати выстояло.\nВолна 8 из 8   ·   Побеждено: 29\nСердце 12   ·   150 зол."));
        }

        [TestCase("{\"entries\":[]}")]
        [TestCase("{\"entries\":[{\"key\":\"menu.title\",\"value\":\" \"}]}")]
        [TestCase("{\"entries\":[{\"key\":\"menu.title\",\"value\":\"One\"},{\"key\":\"menu.title\",\"value\":\"Two\"}]}")]
        public void RegLoc01_RejectsEmptyOrDuplicateEntries(string json) =>
            Assert.Throws<FormatException>(() => UiStrings.Parse(json));

        [TestCase("MainMenu", 19)]
        [TestCase("Battle", 30)]
        public void RegLoc01_ProductionSceneLabelsResolveTheirKeys(string sceneName, int expectedBindings)
        {
            var scene = EditorSceneManager.OpenPreviewScene($"Assets/_Game/Scenes/{sceneName}.unity");
            try
            {
                var labels = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Text>(true)).ToArray();
                Assert.That(labels.Length, Is.GreaterThan(expectedBindings));
                var bindings = labels.Select(label => label.GetComponent<LocalizedUiLabel>()).Where(binding => binding != null).ToArray();
                Assert.That(bindings, Has.Length.EqualTo(expectedBindings));
                foreach (var binding in bindings)
                {
                    Assert.That(binding.enabled, Is.True, binding.name);
                    Assert.That(UiStrings.Get(binding.Key), Is.Not.Empty);
                }
                foreach (var label in labels)
                {
                    var expected = label.name is "Campaign Stars Icon" or "Map Stars Icon" ? "★" : string.Empty;
                    Assert.That(label.text, Is.EqualTo(expected), label.name);
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void RegLoc02_EnglishFormatsKeepDecimalsAndLineBreaksUnderRussianHostCulture()
        {
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");
                Assert.That(UiStrings.Format("tower.stats.compact", 35, 2.75, 0.6),
                    Is.EqualTo("Damage 35 · Range 2.75 · 0.6/s"));
                Assert.That(UiStrings.Format("campaign.mission.locked", "Observatory", "Bridge Between Islands"),
                    Is.EqualTo("Observatory\n<size=16>Win Bridge Between Islands to unlock</size>"));
                Assert.That(UiStrings.Format("result.details", "The Heart of the Seal holds.", 8, 8, 29, 12, 150),
                    Is.EqualTo("The Heart of the Seal holds.\nWave 8 of 8   ·   29 defeated\nHeart 12   ·   150 gold"));
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        private static Dictionary<string, string> LoadTable(string resource)
        {
            var asset = Resources.Load<TextAsset>(resource);
            Assert.That(asset, Is.Not.Null, resource);
            return UiStrings.Parse(asset.text);
        }

        private static IEnumerable<string> FormatArguments(string value) =>
            Regex.Matches(value, @"(?<!\{)\{\d+(?:,-?\d+)?(?::[^}]+)?\}").Select(match => match.Value);
    }
}
