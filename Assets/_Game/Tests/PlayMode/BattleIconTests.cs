#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Veilward.Domain;
using Veilward.Presentation;
using Object = UnityEngine.Object;

namespace Veilward.Tests.PlayMode
{
    public sealed partial class HybridPanelTests
    {
        private const string Sanctuary8 = "eight-wave-ability-boss-v8";
        private const string Observatory7 = "observatory-v7";
        private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTest, Timeout(600000)]
        public IEnumerator BattleIcons()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_AP1");
            var scale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                if (string.IsNullOrEmpty(output)) yield return CheckIcons(null, UiLanguage.Russian);
                else yield return CampaignMenuTestUi.AtGameViewSizes(aspect => CaptureIcons(Path.Combine(output, aspect)));
            }
            finally { Time.timeScale = scale; }
        }

        private IEnumerator CaptureIcons(string path)
        {
            foreach (var language in new[] { UiLanguage.Russian, UiLanguage.English })
                yield return CheckIcons(Path.Combine(path, language.ToString()), language);
        }

        private IEnumerator CheckIcons(string path, UiLanguage language)
        {
            UiStrings.SetLanguage(language);
            yield return Load(Sanctuary8);
            var b = Battle;
            b.OpeningFoxBanner.Dismiss();
            Assert.That(Placement.TrySelectCell(Left));
            Placement.SelectTowerType(new TowerDefinitionId("stone"));
            Assert.That(Placement.CatalogButtons.Count, Is.EqualTo(4));
            yield return IconFrame(path, "build");
            Placement.CancelSelection();
            Assert.That(b.PlaceTower(new TowerDefinitionId("flame"), Left).Success);
            Assert.That(Placement.TrySelectCell(Left));
            Option(3).onClick.Invoke();
            Assert.That(Confirm.interactable, Is.False);
            yield return IconFrame(path, "locked");
            Button("Evolution/Close").onClick.Invoke();
            Assert.That(b.PlaceTower(new TowerDefinitionId("stone"), Right).Success);
            Assert.That(Placement.TrySelectCell(Right));
            yield return IconFrame(path, "upgrade");
            Option(1).onClick.Invoke();
            Assert.That(Confirm.interactable);
            yield return IconFrame(path, "magma");

            yield return Load("bridge-between-islands-v7");
            SetPending(Battle.Simulation);
            yield return IconFrame(path, "breach");
            Assert.That(Button("Blessing " + Blessing.Breach).GetComponentsInChildren<VeilwardUiGlyph>()
                .Any(g => g.Glyph == VeilwardGlyph.Stone));

            yield return Load(Sanctuary8);
            b = Battle;
            var sim = b.Simulation;
            var value = GameObject.Find("Heart Value").GetComponent<Text>();
            var anchor = value.rectTransform.position;
            foreach (var hp in new[] { 20, 1, 10 })
            {
                var cp = sim.ExportCheckpoint();
                cp.baseHealth = hp;
                sim.RestoreCheckpoint(cp);
                yield return IconFrame(path, "hp-" + hp);
                Assert.That(value.text, Is.EqualTo(hp.ToString()));
                Assert.That(value.rectTransform.position, Is.EqualTo(anchor));
            }
            Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            for (int i = 0; i < 1800 && sim.State.BaseHealth == 10; i++) b.AdvanceFrame(1f / 30);
            yield return IconFrame(path, "hp-9");
            Assert.That(value.text, Is.EqualTo("9"));
            Assert.That(value.rectTransform.position, Is.EqualTo(anchor));

            yield return ArmorSequence(path, false);
            yield return ArmorSequence(path, true);
            foreach (int speed in new[] { 1, 2 }) yield return CrowdedIcons(path, speed);
        }

        private static void PrepareFinalWaves(BattleSimulation sim, int index)
        {
            SetPending(sim);
            Assert.That(sim.AcceptBlessing(sim.PendingBlessing, Blessing.Sight));
            Assert.That(sim.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            var cp = sim.ExportCheckpoint();
            cp.waveIndex = index;
            sim.RestoreCheckpoint(cp);
        }

        private static void MarkArmor(EnemyState enemy, StatusKind kind, long tick, int duration)
        {
            var effect = new StatusEffectDefinition(kind, kind == StatusKind.Crack ? 2 : 3, duration, 0);
            typeof(EnemyState).GetMethod("ApplyStatus", Internal).Invoke(enemy, new object[] { effect, new TowerId(1), tick });
        }

        private IEnumerator ArmorSequence(string path, bool boss)
        {
            yield return Load(boss ? Sanctuary8 : Observatory7);
            var b = Battle;
            var sim = b.Simulation;
            PrepareFinalWaves(sim, boss ? 7 : 3);
            var hud = b.GetComponent<BossHudController>();
            hud.Refresh();
            if (boss) yield return IconFrame(path, "incoming");
            Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            var name = boss ? "warden" : "armored";
            var id = boss ? BossHudController.BossId : "armored-shade";
            for (int i = 0; i < 1200 && sim.State.Enemies.All(e => e.Definition.Id.Value != id); i++)
                b.AdvanceFrame(1f / 30);
            var enemy = sim.State.Enemies.First(e => e.Definition.Id.Value == id);
            // Отделяем цель от очереди у портала. Таймеры дальше идут штатными тиками.
            if (!boss) typeof(EnemyState).GetMethod("Advance", Internal).Invoke(enemy, new object[] { 3f });
            b.SendMessage("SynchronizeViews");
            var inspector = b.GetComponent<EnemyInspectorController>();
            var film = path != null && path.EndsWith("20x9/Russian") &&
                Environment.GetEnvironmentVariable("VEILWARD_AP1_VIDEO") != null;
            for (int frame = 0; frame < 120; frame++)
            {
                if (frame == 10) MarkArmor(enemy, StatusKind.Crack, sim.State.Tick, 60);
                if (frame == 37) MarkArmor(enemy, StatusKind.Fracture, sim.State.Tick, 66);
                b.AdvanceFrame(1f / 30);
                if (frame is 0 or 20 or 50 or 85 or 110)
                {
                    var crack = frame is 20 or 50;
                    var fracture = frame is 50 or 85;
                    yield return IconFrame(path, name + "-" + frame);
                    Assert.That(enemy.Crack != null, Is.EqualTo(crack));
                    Assert.That(enemy.Fracture != null, Is.EqualTo(fracture));
                    Assert.That(inspector.Select(enemy.Id));
                    if (frame == 50)
                    {
                        yield return IconFrame(path, name + "-inspect");
                        if (!boss)
                        {
                            Assert.That(sim.State.Tick, Is.EqualTo(51));
                            var label = GameObject.Find("Enemy Inspector Details").GetComponent<Text>();
                            var suffix = UiStrings.Language == UiLanguage.Russian ? "1,7\u00a0с)" : "1.7s)";
                            Assert.That(label.text, Does.Contain(suffix));
                            Assert.That(label.font.HasCharacter(suffix[3]), Is.True);
                            var start = label.text.IndexOf(suffix, StringComparison.Ordinal);
                            Assert.That(label.cachedTextGenerator.lines.Any(line =>
                                line.startCharIdx > start && line.startCharIdx < start + suffix.Length), Is.False);
                        }
                        AssertUncovered(b, enemy, path, name);
                    }
                    Assert.That(inspector.Details.Contains(UiStrings.Get("status.crack")), Is.EqualTo(crack));
                    Assert.That(inspector.Details.Contains(UiStrings.Get("status.fracture")), Is.EqualTo(fracture));
                    inspector.Close();
                    AssertArmorImages(b, enemy, boss, crack, fracture);
                    var count = (crack ? 1 : 0) + (fracture ? 1 : 0);
                    if (boss) Assert.That(hud.VisibleBadgeCount, Is.EqualTo(count));
                    else Assert.That(b.GetComponentsInChildren<EnemyStatusView>().Sum(v => v.VisibleSlotCount), Is.EqualTo(count));
                }
                if (film) yield return CampaignMenuTestUi.Capture(Path.Combine(path, "film", name), frame.ToString("D3"));
            }
            if (!boss) yield break;
            typeof(EnemyState).GetMethod("ApplyDamage", Internal).Invoke(enemy, new object[] { enemy.Health });
            b.AdvanceFrame(1f / 30);
            yield return IconFrame(path, "departed");
            Assert.That(hud.BadgeOwner, Is.Null);
            Assert.That(hud.VisibleBadgeCount, Is.Zero);
        }

        private static void AssertArmorImages(BattleSceneController battle, EnemyState enemy, bool boss,
            bool crack, bool fracture)
        {
            Canvas.ForceUpdateCanvases();
            var root = boss ? battle.GetComponent<BossHudController>().PanelRect :
                battle.GetComponentsInChildren<EnemyStatusView>()
                    .Single(v => v.transform.position == battle.EnemyRootPosition(enemy.Id)).transform.Find("Status slots");
            var slots = root.GetComponentsInChildren<Image>(true)
                .Where(i => i.name.StartsWith(boss ? "Boss Badge" : "Status badge")).OrderBy(i => i.name).ToArray();
            Assert.That(slots.Length, Is.EqualTo(2));
            Assert.That(root.GetComponentsInChildren<StatusCueGraphic>(true), Is.Empty);
            Check(slots[0], crack ? "CrackBadge" : fracture ? "FractureBadge" : null);
            Check(slots[1], crack && fracture ? "FractureBadge" : null);

            void Check(Image image, string expected)
            {
                Assert.That(image.raycastTarget, Is.False);
                Assert.That(image.enabled, Is.EqualTo(expected != null));
                if (expected == null)
                {
                    Assert.That(image.sprite == null);
                    return;
                }
                Assert.That(image.isActiveAndEnabled);
                Assert.That(image.sprite.name, Is.EqualTo(expected));
                Assert.That(image.color.a, Is.Positive);
                Assert.That(image.canvasRenderer.cull, Is.False);
                Assert.That(image.canvasRenderer.GetMesh().vertexCount, Is.GreaterThanOrEqualTo(4));
            }
        }

        private IEnumerator CrowdedIcons(string path, int speed)
        {
            yield return Load(Observatory7);
            var b = Battle;
            var sim = b.Simulation;
            PrepareFinalWaves(sim, 5);
            Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            if (speed == 2) Assert.That(b.TryToggleBattleSpeed());
            for (int i = 0; i < 100 / speed; i++) b.AdvanceFrame(1f / 30);
            var group = sim.State.Enemies;
            Assert.That(group.Count, Is.GreaterThanOrEqualTo(4));
            foreach (var enemy in group)
            {
                MarkArmor(enemy, StatusKind.Fracture, sim.State.Tick, 60);
                MarkArmor(enemy, StatusKind.Crack, sim.State.Tick, 60);
            }
            var target = group.OrderByDescending(e => e.DistanceAlongPath).First();
            b.Presentation.Consume(new ReactionEvent(sim.State.Tick, 1, ReactionKind.Steam,
                ReactionTriggerKind.Intrinsic, new TowerId(1), target.Id, sim.Path.GetPosition(target.DistanceAlongPath),
                StatusKind.Burn, StatusKind.Wet, 2, 2), Array.Empty<DamageResolvedEvent>());
            b.AdvanceFrame(1f / 30);
            yield return IconFrame(path, "crowd-" + speed);
            var views = b.GetComponentsInChildren<EnemyStatusView>();
            Assert.That(views.Any(v => v.VisibleSlotCount == 0), Is.True);
            Assert.That(views.All(v => v.VisibleSlotCount <= 2));
            Assert.That(views.Any(v => v.GetComponentsInChildren<Image>().Where(i => i.enabled)
                .Select(i => i.sprite.name).SequenceEqual(new[] { "SteamBadge", "CrackBadge" })));
            var bars = b.GetComponentsInChildren<EnemyHealthBarView>().Select(h => h.ScreenBounds(Camera.main)).ToArray();
            foreach (var image in views.SelectMany(v => v.GetComponentsInChildren<Image>()).Where(i => i.enabled))
            {
                var corners = new Vector3[4];
                image.rectTransform.GetWorldCorners(corners);
                var min = Camera.main.WorldToScreenPoint(corners[0]);
                var max = Camera.main.WorldToScreenPoint(corners[2]);
                var rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                Assert.That(bars.Any(bar => rect.Overlaps(bar)), Is.False);
            }
            var tick = sim.State.Tick;
            var pause = b.GetComponent<BattlePauseController>();
            pause.Pause();
            b.AdvanceFrame(.5f);
            Assert.That(sim.State.Tick, Is.EqualTo(tick));
            Assert.That(pause.Resume());
            for (int i = 0; i < 20 / speed; i++) b.AdvanceFrame(1f / 30);
            Assert.That(sim.State.Tick, Is.GreaterThan(tick));
            Assert.That(b.BattleSpeed, Is.EqualTo(speed));
            yield return IconFrame(path, "resumed-" + speed);
        }

        private IEnumerator IconFrame(string path, string name)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            if (path == null) yield break;
            yield return CampaignMenuTestUi.Capture(path, name);
            var s = Battle.Simulation.State;
            var camera = Camera.main;
            var line = FormattableString.Invariant($"{name},{s.WaveIndex + 1},{s.Tick},{s.BaseHealth},{s.Towers.Count},{Battle.BattleSpeed},{camera.orthographicSize:F4}");
            File.AppendAllText(Path.Combine(path, "frames.csv"), line + "\n");
            foreach (var image in Object.FindObjectsByType<Image>(FindObjectsSortMode.None))
            {
                if (!image.name.StartsWith("Status badge") && !image.name.StartsWith("Boss Badge")) continue;
                var corners = new Vector3[4];
                image.rectTransform.GetWorldCorners(corners);
                var cam = image.canvas.renderMode == RenderMode.WorldSpace ? camera : null;
                var min = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
                var max = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
                var row = FormattableString.Invariant($"{name},{image.name},{(image.sprite != null ? image.sprite.name : "-")},{min.x:F2},{Screen.height-max.y:F2},{max.x-min.x:F2},{max.y-min.y:F2}");
                File.AppendAllText(Path.Combine(path, "bounds.csv"), row + "\n");
            }
        }
    }
}
#endif
