using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Veilward.Application;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;
using Object = UnityEngine.Object;

namespace Veilward.Tests.PlayMode
{
    public sealed class TecnoBattleUiPlayModeTests : HistoricalCampaignFixture
    {
        private const BindingFlags InstanceMethods = BindingFlags.Instance | BindingFlags.NonPublic;
        private BattleSceneController Battle => Object.FindFirstObjectByType<BattleSceneController>();
        private ElementChoiceController Choice => Battle.GetComponent<ElementChoiceController>();

        [SetUp]
        public void SetUp() => BattleSessionContext.Clear();

        [TearDown]
        public void TearDown() => BattleSessionContext.Clear();

        [UnityTest]
        public IEnumerator CatalogAndMilestoneCardsUseProductionLayouts()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            VerifyChoiceCards(null, "flame", "gale");
            yield return Capture("choice-start");
            Assert.That(Choice.SelectOption("gale"), Is.True);
            VerifyChoiceCards("gale", "flame", "gale");
            yield return Capture("choice-start-gale");
            Assert.That(Choice.SelectOption("flame"), Is.True);
            VerifyChoiceCards("flame", "flame", "gale");
            yield return Capture("choice-start-flame");
            Assert.That(Choice.ConfirmChoice().Success, Is.True);
            Battle.OpeningFoxBanner.Dismiss();
            var placement = Battle.GetComponent<BattlePlacementController>();
            Assert.That(placement.TrySelectCell(new GridCoordinate(-4, 0)), Is.True);
            VerifyCatalog(null, "tide", "gale", "stone", "steam", "storm");
            yield return Capture("catalog-initial");
            foreach (var id in new[] { "flame", "tide", "gale", "stone", "steam", "storm" })
            {
                placement.SelectTowerType(new TowerDefinitionId(id));
                VerifyCatalog(id, "tide", "gale", "stone", "steam", "storm");
            }
            placement.SelectTowerType(new TowerDefinitionId("flame"));
            yield return Capture("catalog-selected");
            placement.SelectTowerType(new TowerDefinitionId("storm"));
            yield return Capture("catalog-locked-selected");
            placement.CancelSelection();

            var checkpoint = Battle.Simulation.ExportCheckpoint();
            checkpoint.phase = BattlePhase.WaveComplete;
            checkpoint.waveIndex = 2;
            checkpoint.tick = 300;
            checkpoint.elementProgression.choicesEarned = 1;
            checkpoint.elementProgression.pendingChoiceId = "after-wave-3";
            Restore(checkpoint);
            yield return null;
            VerifyChoiceCards(null, "tide", "gale", "stone");
            yield return Capture("choice-milestone");
            foreach (var id in new[] { "tide", "gale", "stone" })
            {
                Assert.That(Choice.SelectOption(id), Is.True);
                VerifyChoiceCards(id, "tide", "gale", "stone");
                yield return Capture("choice-milestone-" + id);
                Choice.CancelSelection();
                VerifyChoiceCards(null, "tide", "gale", "stone");
            }

            Assert.That(Choice.SelectOption("stone"), Is.True);
            Assert.That(Choice.ConfirmChoice().Success, Is.True);
            Assert.That(Battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            yield return null;
            Assert.That(placement.TrySelectCell(new GridCoordinate(-4, 0)), Is.True);
            VerifyCatalog(null, "tide", "gale", "steam", "storm");
            placement.CancelSelection();

            checkpoint.waveIndex = 5;
            checkpoint.tick = 600;
            checkpoint.elementProgression.choicesEarned = 2;
            checkpoint.elementProgression.choicesSpent = 1;
            checkpoint.elementProgression.unlockedElementIds = new[] { "flame", "tide" };
            checkpoint.elementProgression.spentChoices = new[] { new SpentElementChoiceCheckpoint
                { choiceId = "after-wave-3", elementId = "tide" } };
            checkpoint.elementProgression.pendingChoiceId = "after-wave-6";
            Restore(checkpoint);
            yield return null;
            VerifyChoiceCards(null, "gale", "stone");
            Assert.That(Choice.SelectOption("gale"), Is.True);
            VerifyChoiceCards("gale", "gale", "stone");
            Assert.That(Choice.ConfirmChoice().Success, Is.True);
            Assert.That(Battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            yield return null;
            Assert.That(placement.TrySelectCell(new GridCoordinate(-4, 0)), Is.True);
            VerifyCatalog(null, "stone");
        }

        private static void VerifyCatalog(string selected, params string[] locked)
        {
            Canvas.ForceUpdateCanvases();
            var catalog = GameObject.Find("Tower Catalog");
            var cards = catalog.GetComponentsInChildren<VeilwardUiButton>();
            Assert.That(cards.Select(card => card.name), Is.EqualTo(new[]
                { "Catalog flame", "Catalog tide", "Catalog gale", "Catalog stone", "Catalog steam", "Catalog storm" }));
            foreach (var button in cards)
            {
                var id = button.name.Substring("Catalog ".Length);
                var frame = (RectTransform)button.transform;
                var label = frame.GetComponentInChildren<Text>();
                var glyph = (RectTransform)frame.Find("Symbol");
                var badge = (RectTransform)frame.Find("Lock Badge");
                var iconBounds = BoundsIn(frame, glyph);
                var labelBounds = BoundsIn(frame, label.rectTransform);
                var badgeBounds = BoundsIn(frame, badge);
                var inset = Rect.MinMaxRect(frame.rect.xMin + 4f, frame.rect.yMin + 4f,
                    frame.rect.xMax - 4f, frame.rect.yMax - 4f);
                foreach (var content in new[] { iconBounds, labelBounds, badgeBounds })
                    Assert.That(inset.Contains(content.min) && inset.Contains(content.max), Is.True, id);
                Assert.That(iconBounds.Overlaps(labelBounds) || badgeBounds.Overlaps(iconBounds) || badgeBounds.Overlaps(labelBounds), Is.False, id);
                Assert.That(iconBounds.center.x, Is.Zero.Within(.01f), id);
                Assert.That(labelBounds.center.x, Is.Zero.Within(.01f), id);
                Assert.That(label.text, Is.EqualTo(TowerDisplay.Name(new TowerDefinitionId(id))));
                Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width), id);
                Assert.That(badge.gameObject.activeSelf, Is.EqualTo(locked.Contains(id)), id);
                Assert.That(button.GetComponent<Outline>().enabled, Is.EqualTo(selected == id), id);
            }
        }

        private void VerifyChoiceCards(string selected, params string[] ids)
        {
            Canvas.ForceUpdateCanvases();
            var options = Choice.OptionButtons.Where(button => button.gameObject.activeInHierarchy).ToArray();
            Assert.That(options.Select(button => button.name), Is.EqualTo(ids));
            foreach (var option in options)
            {
                var card = (RectTransform)option.transform;
                var content = (RectTransform)card.Find("Element Content");
                var slot = (RectTransform)content.Find("Icon Slot");
                var icon = slot.GetComponentInChildren<VeilwardUiGlyph>();
                var label = content.GetComponentInChildren<Text>();
                Assert.That(content.anchoredPosition, Is.EqualTo(Vector2.zero));
                Assert.That(content.rect.size, Is.EqualTo(new Vector2(80, 56)));
                Assert.That(slot.anchoredPosition, Is.EqualTo(new Vector2(0, 10)));
                Assert.That(icon.rectTransform.anchoredPosition, Is.EqualTo(Vector2.zero));
                Assert.That(label.rectTransform.anchoredPosition, Is.EqualTo(new Vector2(0, -18)));
                Assert.That(label.text, Is.EqualTo(TowerDisplay.Name(new TowerDefinitionId(option.name))));
                Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width));
                Assert.That(option.GetComponent<Outline>().enabled, Is.EqualTo(option.name == selected));
            }
        }

        private static Rect BoundsIn(RectTransform parent, RectTransform child)
        {
            var corners = new Vector3[4];
            child.GetWorldCorners(corners);
            var min = parent.InverseTransformPoint(corners[0]);
            var max = parent.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        [UnityTest]
        public IEnumerator SingleShadeShowsStatusAndReactionBadgesAtGameScale()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            var battle = Battle;
            StartStatusBattle(battle);
            var simulation = battle.Simulation;
            simulation.Step();
            var shade = simulation.State.Enemies.Single();
            Assert.That(shade.Definition.Id.Value, Is.EqualTo("shade"));
            // С этой позиции пара находится на фоне светлого участка дороги.
            typeof(EnemyState).GetMethod("Advance", InstanceMethods).Invoke(shade, new object[] { 6.25f });
            IEnumerator CapturePair(string name, string first, string second)
            {
                battle.SendMessage("SynchronizeViews");
                void VerifyPair()
                {
                    var view = battle.GetComponentsInChildren<EnemyStatusView>().Single();
                    Assert.That(view.VisibleSlotCount, Is.EqualTo(2));
                    Assert.That(view.GetComponentsInChildren<Image>().Where(image => image.enabled)
                        .Select(image => image.sprite.name), Is.EqualTo(new[] { first, second }));
                }
                VerifyPair();
                yield return CaptureStatusBadges(name, battle, VerifyPair);
            }

            var tick = simulation.State.Tick;
            ApplyFixtureStatus(shade, StatusKind.Burn, tick, duration: 1);
            ApplyFixtureStatus(shade, StatusKind.Wet, tick, duration: 1);
            yield return CapturePair("single-shade", "BurnBadge", "WetBadge");

            typeof(EnemyState).GetMethod("AdvanceStatusTimers", InstanceMethods).Invoke(shade, null);
            ApplyFixtureStatus(shade, StatusKind.Gust, tick);
            ApplyFixtureStatus(shade, StatusKind.Crack, tick);
            yield return CapturePair("single-shade-gust-crack", "GustBadge", "CrackBadge");

            foreach (var kind in new[] { ReactionKind.Steam, ReactionKind.Storm })
            {
                battle.Presentation.Reset();
                var steam = kind == ReactionKind.Steam;
                var cue = new ReactionEvent(tick, 1, kind, ReactionTriggerKind.Intrinsic, new TowerId(1), shade.Id,
                    simulation.Path.GetPosition(shade.DistanceAlongPath), steam ? StatusKind.Burn : StatusKind.Wet,
                    steam ? StatusKind.Wet : StatusKind.Gust, 2, 2);
                battle.Presentation.Consume(cue, Array.Empty<DamageResolvedEvent>());
                yield return CapturePair(steam ? "single-shade-steam" : "single-shade-storm", kind + "Badge", "GustBadge");
            }
        }

        private static void StartStatusBattle(BattleSceneController battle)
        {
            var pause = battle.GetComponent<BattlePauseController>();
            pause.OnApplicationPause(false);
            pause.OnApplicationFocus(true);
            pause.Resume();
            battle.OpeningFoxBanner.Dismiss();
            battle.enabled = false;
            var simulation = battle.Simulation;
            var startingChoice = simulation.State.ElementProgression.PendingChoiceId;
            Assert.That(simulation.ChooseElement(new ChooseElementCommand(startingChoice, "flame")).Success, Is.True);
            Assert.That(simulation.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
        }

        private static void ApplyFixtureStatus(EnemyState enemy, StatusKind kind, long tick, int duration = 120)
        {
            var status = new StatusEffectDefinition(kind, 1, duration, kind == StatusKind.Burn ? 90 : 0);
            typeof(EnemyState).GetMethod("ApplyStatus", InstanceMethods)
                .Invoke(enemy, new object[] { status, new TowerId(1), tick });
        }

        [UnityTest]
        public IEnumerator DenseShadesUseProductionHealthAndStatusViews()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            var battle = Battle;
            StartStatusBattle(battle);
            var simulation = battle.Simulation;
            for (var tick = 0; tick < 160; tick++) simulation.Step();
            var enemies = simulation.State.Enemies.OrderBy(enemy => enemy.Id.Value).ToArray();
            Assert.That(enemies.Length, Is.GreaterThanOrEqualTo(4));
            var advance = typeof(EnemyState).GetMethod("Advance", InstanceMethods);
            var damage = typeof(EnemyState).GetMethod("ApplyDamage", InstanceMethods);
            var distance = enemies.Max(enemy => enemy.DistanceAlongPath);
            for (var index = 0; index < enemies.Length; index++)
            {
                var enemy = enemies[index];
                advance.Invoke(enemy, new object[] { distance + index * .35f });
                damage.Invoke(enemy, new object[] { index + 1 });
                ApplyFixtureStatus(enemy, StatusKind.Burn, simulation.State.Tick);
                ApplyFixtureStatus(enemy, StatusKind.Wet, simulation.State.Tick);
                ApplyFixtureStatus(enemy, StatusKind.Gust, simulation.State.Tick);
                ApplyFixtureStatus(enemy, StatusKind.Crack, simulation.State.Tick);
            }
            Battle.SendMessage("SynchronizeViews");
            yield return Capture("dense-shades");
            for (var index = 0; index < enemies.Length; index++)
                advance.Invoke(enemies[index], new object[] { distance + 2f + index * .10f });
            Battle.SendMessage("SynchronizeViews");
            yield return Capture("dense-shades-overlap");
            var bars = Battle.GetComponentsInChildren<EnemyHealthBarView>();
            Assert.That(bars.Length, Is.EqualTo(enemies.Length));
            var bounds = bars.Select(bar => bar.ScreenBounds(Camera.main)).ToArray();
            Assert.That(bars.Any(bar => bar.BarPosition != bar.AnchorPosition), Is.True, "Fixture must exercise crowded HP bars.");
            for (var index = 0; index < bars.Length; index++)
                for (var other = 0; other < index; other++)
                    Assert.That(bounds[index].Overlaps(bounds[other]), Is.False);
            Assert.That(bars.Select(bar => bar.NormalizedHealth).OrderBy(value => value), Is.EqualTo(
                enemies.Select(enemy => (float)enemy.Health / enemy.Definition.MaxHealth).OrderBy(value => value)));
            AssertStatusPairs(battle);
            yield return CaptureStatusBadges("dense-shades", battle, () => AssertStatusPairs(battle));
            Assert.That(Battle.GetComponentsInChildren<LineRenderer>(true).Any(line => line.name == "HP anchor link"), Is.False);
        }

        private static void AssertStatusPairs(BattleSceneController battle)
        {
            var camera = Camera.main;
            var views = battle.GetComponentsInChildren<EnemyStatusView>();
            var visible = views.Where(view => view.VisibleSlotCount > 0).ToArray();
            Assert.That(visible.Length, Is.InRange(1, views.Length - 1), "Crowding should suppress some pairs.");
            Assert.That(visible.Select(view => view.GetComponent<EnemyHealthBarView>())
                .Any(bar => bar.BarPosition != bar.AnchorPosition), Is.True, "An offset HP bar must carry its visible pair.");
            var healthBounds = battle.GetComponentsInChildren<EnemyHealthBarView>()
                .Select(bar => bar.ScreenBounds(camera)).ToArray();
            var badgeBounds = new List<Rect>();
            foreach (var view in visible)
            {
                var badges = view.GetComponentsInChildren<Image>().Where(image => image.enabled).ToArray();
                Assert.That(badges.Select(image => image.sprite.name), Is.EqualTo(new[] { "BurnBadge", "WetBadge" }));
                var bar = view.GetComponent<EnemyHealthBarView>();
                var barCenter = camera.WorldToScreenPoint(bar.BarPosition);
                var pairCenter = camera.WorldToScreenPoint(badges[0].transform.parent.position);
                Assert.That(pairCenter.x, Is.EqualTo(barCenter.x).Within(.02f));
                Assert.That(pairCenter.y, Is.GreaterThan(barCenter.y));
                foreach (var badge in badges)
                {
                    var corners = new Vector3[4];
                    badge.rectTransform.GetWorldCorners(corners);
                    var min = camera.WorldToScreenPoint(corners[0]);
                    var max = camera.WorldToScreenPoint(corners[2]);
                    var rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                    Assert.That(healthBounds.Any(other => rect.Overlaps(other)), Is.False);
                    Assert.That(badgeBounds.Any(other => rect.Overlaps(other)), Is.False);
                    badgeBounds.Add(rect);
                }
            }
        }

        internal static IEnumerator CaptureStatusBadges(string name, BattleSceneController battle = null, Action verify = null)
        {
#if UNITY_EDITOR
            var output = Environment.GetEnvironmentVariable("VEILWARD_STATUS_BADGE_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(output))
            {
                // Сохраняем исходный Game View и временно проверяем два landscape-профиля.
                var editor = typeof(UnityEditor.Editor).Assembly;
                var sizes = editor.GetType("UnityEditor.GameViewSizes");
                var instance = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizes)
                    .GetProperty("instance").GetValue(null);
                var group = sizes.GetMethod("GetGroup").Invoke(instance, new[] { sizes.GetProperty("currentGroupType").GetValue(instance) });
                var groupType = group.GetType();
                var sizeType = editor.GetType("UnityEditor.GameViewSize");
                var fixedResolution = Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
                var view = UnityEditor.EditorWindow.GetWindow(editor.GetType("UnityEditor.GameView"));
                var selection = view.GetType().GetProperty("selectedSizeIndex", InstanceMethods | BindingFlags.Public);
                var previous = selection.GetValue(view);
                Directory.CreateDirectory(output);
                foreach (var (width, height) in new[] { (1600, 720), (1600, 1000) })
                {
                    var index = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null);
                    var size = Activator.CreateInstance(sizeType, fixedResolution, width, height, $"#157 {width}x{height}");
                    groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
                    try
                    {
                        selection.SetValue(view, index);
                        view.Focus();
                        // GameView и Canvas должны завершить смену разрешения до layout и захвата.
                        for (var frame = 0; frame < 60 && (Screen.width != width || Screen.height != height); frame++)
                            yield return null;
                        Assert.That((Screen.width, Screen.height), Is.EqualTo((width, height)));
                        yield return null;
                        if (battle != null) battle.SendMessage("SynchronizeViews");
                        verify?.Invoke();
                        yield return new WaitForEndOfFrame();
                        var image = ScreenCapture.CaptureScreenshotAsTexture();
                        Assert.That(image, Is.Not.Null);
                        try
                        {
                            Assert.That((image.width, image.height), Is.EqualTo((width, height)));
                            File.WriteAllBytes(Path.Combine(output, $"{name}-{width}x{height}.png"), image.EncodeToPNG());
                        }
                        finally { Object.Destroy(image); }
                    }
                    finally
                    {
                        selection.SetValue(view, previous);
                        groupType.GetMethod("RemoveCustomSize").Invoke(group, new object[] { index });
                    }
                }
                // Вернуться из WaitForEndOfFrame к обычной фазе теста до следующего нажатия.
                yield return null;
            }
#endif
            yield break;
        }

        private void Restore(BattleCheckpoint checkpoint) => Battle.GetComponent<BattleCheckpointController>().RestoreCheckpoint(
            new WaveCheckpointEnvelope
            {
                schemaVersion = WaveCheckpointStore.CurrentSchemaVersion,
                scenarioContentId = WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId,
                state = checkpoint
            });

        private static IEnumerator Capture(string name)
        {
            yield return null;
            var output = Environment.GetEnvironmentVariable("VEILWARD_TECNO_UI_CAPTURE_DIR");
            if (string.IsNullOrEmpty(output)) yield break;
            Directory.CreateDirectory(output);
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            Assert.That(image, Is.Not.Null);
            try { File.WriteAllBytes(Path.Combine(output, name + ".png"), image.EncodeToPNG()); }
            finally { Object.Destroy(image); }
        }
    }
}
