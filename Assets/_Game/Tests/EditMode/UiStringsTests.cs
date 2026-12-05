using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Veilward.Presentation;

namespace Veilward.Tests.EditMode
{
    public sealed class UiStringsTests
    {
        [Test]
        public void RegLoc01_EnglishResourceContainsValidUniqueStringsAndTemplates()
        {
            var asset = Resources.Load<TextAsset>(UiStrings.EnglishResource);
            Assert.That(asset, Is.Not.Null);
            var strings = UiStrings.Parse(asset.text);
            foreach (var (key, value) in strings)
            {
                Assert.That(key, Does.Match(@"^[a-z][a-z0-9_]*(\.[a-z][a-z0-9_]*)+$"));
                Assert.That(value, Does.Not.Match(@"\p{IsCyrillic}"), key);
                var indices = Regex.Matches(value, @"\{(\d+)").Cast<Match>()
                    .Select(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture))
                    .Distinct().OrderBy(index => index).ToArray();
                Assert.That(indices, Is.EqualTo(Enumerable.Range(0, indices.Length)), key);
                Assert.DoesNotThrow(() => UiStrings.Format(key, new object[indices.Length]), key);
            }
            Assert.Throws<KeyNotFoundException>(() => UiStrings.Get("test.unknown_key"));
        }

        [TestCase("{\"entries\":[]}")]
        [TestCase("{\"entries\":[{\"key\":\"menu.title\",\"value\":\" \"}]}")]
        [TestCase("{\"entries\":[{\"key\":\"menu.title\",\"value\":\"One\"},{\"key\":\"menu.title\",\"value\":\"Two\"}]}")]
        public void RegLoc01_RejectsEmptyOrDuplicateEntries(string json) =>
            Assert.Throws<FormatException>(() => UiStrings.Parse(json));

        [TestCase("MainMenu", 10)]
        [TestCase("Battle", 29)]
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
                    Assert.That(label.text, Is.EqualTo(label.name == "Opening Fox Close" ? "×" : string.Empty), label.name);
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
    }
}
