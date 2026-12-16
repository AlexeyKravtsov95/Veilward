using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Veilward.Domain;
using Veilward.Presentation;

namespace Veilward.Tests.EditMode
{
    public sealed class TowerGuideCatalogTests
    {
        private static BattleScenarioConfig Config => AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(
            "Assets/_Game/Configs/EightWaveAbilityBossV3.asset");

        [Test]
        public void CurrentCatalogMatchesEveryBattleLevelAndEffect()
        {
            var book = new TowerGuideCatalog(Config);
            var battle = Config.CreateSessionSimulation(Config.NewGameContentId);
            Assert.That(book.BaseCount, Is.EqualTo(4));
            Assert.That(book.Schools.Select(id => id.Value), Is.EqualTo(new[]
                { "flame", "tide", "gale", "stone", "steam", "storm", "wildfire", "magma" }));
            Assert.That(book.Schools.Take(4).Select(id => book.Recipes.Count(r => r.TryPartner(id, out _))),
                Is.EqualTo(new[] { 3, 2, 2, 1 }));
            foreach (var id in book.Schools)
            for (int level = 1; level <= 3; level++)
            {
                var a = book.Definition(id, level);
                var b = battle.TowerCatalog.Get(id).Levels[level - 1];
                Assert.That((a.Id, a.Price, a.Damage, a.Range, a.FireRate, a.ArmorPenetration, a.SpreadRadius),
                    Is.EqualTo((id, b.Price, battle.DirectDamage(b), battle.AttackRange(b), b.FireRate,
                        b.ArmorPenetration, b.SpreadRadius)));
                var sa = a.StatusEffect;
                var sb = b.StatusEffect;
                Assert.That((sa?.Kind, sa?.Power, sa?.DurationTicks, sa?.DamageIntervalTicks),
                    Is.EqualTo((sb?.Kind, sb?.Power, sb?.DurationTicks, sb?.DamageIntervalTicks)));
                var ra = a.IntrinsicReaction;
                var rb = b.IntrinsicReaction;
                Assert.That((ra?.Kind, ra?.Range, ra?.TargetLimit, ra?.DamagePercent),
                    Is.EqualTo((rb?.Kind, rb?.Range, rb?.TargetLimit, rb?.DamagePercent)));
                if (rb != null)
                    Assert.That(book.Effect(a), Does.Contain(TowerDisplay.Seconds(
                        battle.ReactionCatalog.Get(rb.Kind).CooldownTicks).ToString(UiStrings.Culture) + "s"));
            }
            Assert.That(book.Effect(book.Definition(new TowerDefinitionId("magma"), 1)), Does.Contain("3 armor").And.Contain("2s"));
        }

        [Test]
        public void AllTwentyFourFeesMatchPreviewWithDifferentPartnerLevel()
        {
            var book = new TowerGuideCatalog(Config);
            int count = 0;
            foreach (var r in book.Recipes)
            foreach (var source in new[] { r.Left, r.Right })
            for (int level = 1; level <= 3; level++)
            {
                var battle = Config.CreateSessionSimulation(Config.NewGameContentId);
                var cp = battle.ExportCheckpoint();
                cp.gold = 1200;
                battle.RestoreCheckpoint(cp);
                Assert.That(r.TryPartner(source, out var partner));
                var a = battle.PlaceTower(new PlaceTowerCommand(source, new GridCoordinate(-6, 0))).Tower;
                var b = battle.PlaceTower(new PlaceTowerCommand(partner, new GridCoordinate(5, 0))).Tower;
                for (int i = 1; i < level; i++) Assert.That(battle.UpgradeTower(a.Id).Success);
                if (level == 1) Assert.That(battle.UpgradeTower(b.Id).Success);
                Assert.That(b.Level, Is.Not.EqualTo(a.Level));
                Assert.That(battle.TryPreviewEvolution(a.Id, r.Result, out var offer) && offer.Available);
                var price = book.Surcharge(source, r.Result, level);
                Assert.That(price, Is.EqualTo(offer.Price));
                Assert.That(price + a.InvestedGold, Is.EqualTo(
                    battle.TowerCatalog.Get(r.Result).Levels.Take(level).Sum(d => d.Price)));
                if (r.Result.Value == "magma")
                    Assert.That(price, Is.EqualTo((source == r.Left ? new[] { 40, 100, 180 } : new[] { 20, 50, 90 })[level - 1]));
                count++;
            }
            Assert.That(count, Is.EqualTo(24));
        }

        [Test]
        public void SavedGuideHasOneEntryAndAllInkReferences()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/_Game/Scenes/MainMenu.unity");
            try
            {
                var roots = scene.GetRootGameObjects();
                var guide = roots.SelectMany(g => g.GetComponentsInChildren<TowerGuide>(true)).Single();
                var buttons = roots.SelectMany(g => g.GetComponentsInChildren<Button>(true)).ToArray();
                Assert.That(buttons.Single(b => b.name == "Towers Button"), Is.EqualTo(guide.OpenButton));
                Assert.That(buttons.Single(b => b.name == "Guide Back"), Is.EqualTo(guide.BackButton));
                Assert.That(guide.IsOpen, Is.False);
                var menu = roots.SelectMany(g => g.GetComponentsInChildren<MainMenuController>(true)).Single();
                using var owner = new SerializedObject(menu);
                Assert.That(owner.FindProperty("guide").objectReferenceValue, Is.EqualTo(guide));
                using var data = new SerializedObject(guide);
                var portraits = data.FindProperty("portraits");
                var book = new TowerGuideCatalog(menu.FirstMission.Scenario);
                Assert.That(portraits.arraySize, Is.EqualTo(book.Schools.Count));
                for (int i = 0; i < portraits.arraySize; i++)
                {
                    var item = portraits.GetArrayElementAtIndex(i);
                    Assert.That(item.FindPropertyRelative("school").stringValue, Is.EqualTo(book.Schools[i].Value));
                    var levels = item.FindPropertyRelative("levels");
                    Assert.That(levels.arraySize, Is.EqualTo(3));
                    for (int j = 0; j < levels.arraySize; j++)
                    {
                        var prefab = (GameObject)levels.GetArrayElementAtIndex(j).objectReferenceValue;
                        Assert.That(prefab.name.ToLowerInvariant(), Is.EqualTo(book.Schools[i].Value + (j + 1)));
                        var layers = prefab.GetComponentsInChildren<SpriteRenderer>(true);
                        Assert.That(layers.Length, Is.InRange(1, 3));
                        Assert.That(layers.All(l => l.sprite != null));
                    }
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
