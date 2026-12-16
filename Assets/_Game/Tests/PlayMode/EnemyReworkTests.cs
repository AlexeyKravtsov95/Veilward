#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Profiling;
using UnityEngine.TestTools;
using Veilward.Domain;
using Veilward.Presentation;
using Object = UnityEngine.Object;

namespace Veilward.Tests.PlayMode
{
    public sealed partial class HybridPanelTests
    {
        [UnityTest, Timeout(120000)]
        public IEnumerator InspectorWithReactions()
        {
            var scale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                yield return CampaignMenuTestUi.AtGameViewSizes(ReactionDetails,
                    ("16x9", 1920, 1080), ("16x10", 1600, 1000));
            }
            finally { Time.timeScale = scale; }
        }

        private IEnumerator ReactionDetails(string aspect)
        {
            var narrow = aspect == "16x9";
            var output = Environment.GetEnvironmentVariable("VEILWARD_ER1");
            var path = string.IsNullOrEmpty(output) ? null : Path.Combine(output, aspect);
            UiStrings.SetLanguage(UiLanguage.Russian);
            yield return Load(Observatory7);
            var b = Battle;
            var inspector = b.GetComponent<EnemyInspectorController>();
            PrepareFinalWaves(b.Simulation, 3);
            Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            b.AdvanceFrame(1f / 30);
            var state = b.Simulation.State;
            var enemy = state.Enemies.First(e => e.Definition.Id.Value == "armored-shade");
            if (!narrow) typeof(EnemyState).GetMethod("Advance", Internal).Invoke(enemy, new object[] { 3f });
            int tick = narrow ? 125 : 51;
            for (int i = 1; i < tick; i++)
            {
                if (i == tick - 40) MarkArmor(enemy, StatusKind.Crack, state.Tick, 60);
                if (i == tick - 13) MarkArmor(enemy, StatusKind.Fracture, state.Tick, 66);
                b.AdvanceFrame(1f / 30);
            }
            Assert.That(state.Tick, Is.EqualTo(tick));
            var area = Object.FindFirstObjectByType<BattleHudSafeArea>();
            if (narrow)
            {
                area.enabled = false;
                typeof(BattleHudSafeArea).GetMethod("ApplySafeArea", Internal).Invoke(area,
                    new object[] { new Rect(84, 0, 1692, 1080), new Vector2(1920, 1080), 1f });
            }
            try
            {
                Assert.That(inspector.Select(enemy.Id));
                yield return IconFrame(path, "two-effects");
                AssertUncovered(b, enemy, path, "two-effects");
                inspector.Close();
                foreach (var kind in new[] { ReactionKind.Steam, ReactionKind.Storm })
                    b.Presentation.Consume(new ReactionEvent(tick, (int)kind + 1, kind, ReactionTriggerKind.StatusPair,
                        new TowerId(1), enemy.Id, b.Simulation.Path.GetPosition(enemy.DistanceAlongPath),
                        kind == ReactionKind.Steam ? StatusKind.Burn : StatusKind.Gust,
                        StatusKind.Wet, 2, 2), Array.Empty<DamageResolvedEvent>());
                foreach (var lang in new[] { UiLanguage.Russian, UiLanguage.English })
                {
                    UiStrings.SetLanguage(lang);
                    Assert.That(inspector.Select(enemy.Id));
                    var name = "history-" + lang;
                    yield return IconFrame(path, name);
                    AssertUncovered(b, enemy, path, name);
                    var label = GameObject.Find("Enemy Inspector Details").GetComponent<UnityEngine.UI.Text>();
                    Assert.That(label.text, Does.Contain(UiStrings.Get("reaction.steam.pair"))
                        .And.Contain(UiStrings.Get("reaction.storm.pair")));
                    Assert.That(label.cachedTextGenerator.characterCountVisible, Is.GreaterThanOrEqualTo(label.text.TrimEnd().Length));
                    var close = (RectTransform)Button("Close Inspector Button").transform;
                    Assert.That(label.rectTransform.anchoredPosition.y - label.preferredHeight,
                        Is.GreaterThanOrEqualTo(InCardTop(close) - ((RectTransform)close.parent).rect.height));
                    inspector.Close();
                }
            }
            finally { area.enabled = true; }

            static float InCardTop(RectTransform button) => button.anchoredPosition.y + button.rect.height;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator MovingInspector()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_ER1");
            var scale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                if (string.IsNullOrEmpty(output)) yield return TrackArmored(null);
                else yield return CampaignMenuTestUi.AtGameViewSizes(aspect => TrackArmored(Path.Combine(output, aspect)));
            }
            finally { Time.timeScale = scale; }
        }

        private IEnumerator TrackArmored(string path)
        {
            UiStrings.SetLanguage(UiLanguage.Russian);
            yield return Load(Observatory7);
            var b = Battle;
            var inspector = b.GetComponent<EnemyInspectorController>();
            PrepareFinalWaves(b.Simulation, 3);
            Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            b.AdvanceFrame(0);
            b.AdvanceFrame(1f / 30);
            var state = b.Simulation.State;
            var enemy = state.Enemies.First(e => e.Definition.Id.Value == "armored-shade");
            var hud = Object.FindFirstObjectByType<BattlePlayerHud>();
            Assert.That(inspector.Select(enemy.Id));
            yield return null;
            var close = Button("Close Inspector Button");
            var card = (RectTransform)close.transform.parent;
            var safeArea = card.GetComponentInParent<BattleHudSafeArea>();
            var applyArea = typeof(BattleHudSafeArea).GetMethod("ApplySafeArea", Internal);
            var screen = new Vector2(Screen.width, Screen.height);
            var inset = new Rect(44, 22, Screen.width - 88, Screen.height - 22);
            applyArea.Invoke(safeArea, new object[] { inset, screen, 1f });
            inspector.Refresh();
            AssertUncovered(b, enemy, path, "inset");
            applyArea.Invoke(safeArea, new object[] { Screen.safeArea, screen, 1f });
            var last = card.anchoredPosition;
            var moves = 0;
            var crossed = false;
            for (int tick = 2; tick <= 326; tick++)
            {
                if (tick == 11) MarkArmor(enemy, StatusKind.Crack, state.Tick, 60);
                if (tick == 38) MarkArmor(enemy, StatusKind.Fracture, state.Tick, 66);
                b.AdvanceFrame(1f / 30);
                Assert.That(state.Tick, Is.EqualTo(tick));
                inspector.Refresh();
                Assert.That(b.TryGetInspectionBounds(enemy.Id, out var bounds));
                Assert.That(ScreenRect(card).Overlaps(bounds), Is.False, $"tick {tick}: {ScreenRect(card)} / {bounds}");
                if (bounds.center.x > Screen.width / 2f) crossed = true;
                if (last != card.anchoredPosition) moves++;
                last = card.anchoredPosition;
                if (tick == 51 || tick == 200 || tick == 300)
                {
                    AssertUncovered(b, enemy, path, "natural-" + tick);
                    yield return IconFrame(path, "natural-" + tick);
                }
                if (tick != 51) continue;
                UiStrings.SetLanguage(UiLanguage.English);
                inspector.Refresh();
                Assert.That(inspector.Details, Does.StartWith(UiStrings.Get("enemy.armored_shade")));
                Assert.That(inspector.Select(enemy.Id));
                Assert.That(card.anchoredPosition, Is.EqualTo(last));
                AssertUncovered(b, enemy, path, "natural-en");
                yield return IconFrame(path, "natural-en");
                Assert.That(hud.HandleBackAction());
                Assert.That(inspector.SelectedEnemyId, Is.Null);
                Assert.That(card.gameObject.activeSelf, Is.False);
                Assert.That(inspector.Select(enemy.Id));
            }
            Assert.That(crossed);
            Assert.That(moves, Is.LessThanOrEqualTo(4));
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            close.OnPointerDown(pointer);
            var position = close.transform.position;
            for (int i = 0; i < 310; i++) b.AdvanceFrame(1f / 30);
            inspector.Refresh();
            Assert.That(close.transform.position, Is.EqualTo(position));
            close.OnPointerUp(pointer);
            close.OnPointerClick(pointer);
            Assert.That(inspector.SelectedEnemyId, Is.Null);
            Assert.That(card.gameObject.activeSelf, Is.False);
        }

        private static Rect ScreenRect(RectTransform rect, Camera camera = null)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            var max = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            return new Rect(min, max - min);
        }

        private static void AssertUncovered(BattleSceneController battle, EnemyState enemy, string path, string name)
        {
            Canvas.ForceUpdateCanvases();
            var camera = Camera.main;
            var close = (RectTransform)Button("Close Inspector Button").transform;
            var card = (RectTransform)close.parent;
            var panel = ScreenRect(card);
            var safe = ScreenRect((RectTransform)card.parent);
            Assert.That(safe.Contains(panel.min) && safe.Contains(panel.max));
            Assert.That(panel.Contains(ScreenRect(close).min) && panel.Contains(ScreenRect(close).max));
            foreach (var hud in new[] { "Ability Button", "Battle Speed Button", "Pause Button", "Stats Panel", "Boss Panel" })
            {
                var other = GameObject.Find(hud);
                if (other != null) Assert.That(panel.Overlaps(ScreenRect((RectTransform)other.transform)), Is.False, hud);
            }
            var root = battle.GetComponentsInChildren<EnemyHealthBarView>()
                .Single(v => v.transform.position == battle.EnemyRootPosition(enemy.Id));
            var sprite = root.GetComponentInChildren<InkEnemyView>().Body;
            var bar = root.ScreenBounds(camera);
            Assert.That(panel.Overlaps(bar), Is.False);
            var vertices = sprite.sprite.vertices.Select(v => (Vector2)camera.WorldToScreenPoint(sprite.transform.TransformPoint(v))).ToArray();
            var body = Rect.MinMaxRect(vertices.Min(v => v.x), vertices.Min(v => v.y), vertices.Max(v => v.x), vertices.Max(v => v.y));
            Assert.That(panel.Overlaps(body), Is.False, $"{name}: {panel} / {body}");
            var slots = root.GetComponentsInChildren<UnityEngine.UI.Image>().Where(v => v.isActiveAndEnabled)
                .Select(v => ScreenRect(v.rectTransform, camera)).ToArray();
            foreach (var slot in slots) Assert.That(panel.Overlaps(slot), Is.False);
            if (path == null) return;
            File.AppendAllText(Path.Combine(path, "inspection.txt"),
                $"{name} {battle.Simulation.State.Tick} panel={panel} body={body} hp={bar} badges={string.Join(" ", slots)}\n");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator EnemyProcession()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_ER1");
            var scale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                UiStrings.SetLanguage(UiLanguage.Russian);
                if (string.IsNullOrEmpty(output)) yield return Procession(null);
                else yield return CampaignMenuTestUi.AtGameViewSizes(aspect => Procession(Path.Combine(output, aspect)));
            }
            finally { Time.timeScale = scale; }
        }

        private IEnumerator Procession(string path)
        {
            bool capture = path != null;
            if (capture)
            {
                Directory.CreateDirectory(path);
                foreach (var lang in new[] { UiLanguage.Russian, UiLanguage.English })
                {
                    UiStrings.SetLanguage(lang);
                    yield return ArmorSequence(Path.Combine(path, lang.ToString()), false);
                }
                UiStrings.SetLanguage(UiLanguage.Russian);
                yield return ArmorSequence(path, true);
            }
            foreach (int speed in new[] { 1, 2 })
            {
                yield return ParadeWave(path, speed, Observatory7, 5, "swarm", 126, 276);
                if (!capture) continue;
                yield return ParadeWave(path, speed, Sanctuary8, 1, "shade", 168, 490);
                yield return ParadeWave(path, speed, "mist-terraces-v5", 3, "flyer", 102, 210);
                yield return ParadeWave(path, speed, Sanctuary8, 8, "rift-warden", 456, 748);
                yield return ParadeWave(path, speed, Observatory7, 4, "armored-shade", 132, 318);
            }
        }

        private IEnumerator ParadeWave(string path, int speed, string mission, int wave, string kind, int shot, int end)
        {
            yield return Load(mission);
            var b = Battle;
            b.OpeningFoxBanner.Dismiss();
            var sim = b.Simulation;
            if (wave >= 4) PrepareFinalWaves(sim, wave - 1);
            else if (wave > 1)
            {
                var cp = sim.ExportCheckpoint();
                cp.waveIndex = wave - 1;
                sim.RestoreCheckpoint(cp);
            }
            if (kind == "armored-shade")
            {
                Assert.That(b.PlaceTower(new TowerDefinitionId("flame"), new GridCoordinate(-4, 0)).Success);
                Assert.That(b.PlaceTower(new TowerDefinitionId("stone"), new GridCoordinate(-2, -3)).Success);
                yield return null;
            }
            Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            if (speed == 2) Assert.That(b.TryToggleBattleSpeed());
            b.AdvanceFrame(0);
            string take = $"{kind}-{speed}";
            bool video = path != null && path.EndsWith("20x9") && Environment.GetEnvironmentVariable("VEILWARD_ER1_FILM") == "1";
            var cycle = 0;
            var order = new[] { "0", "1", "0", "2" };
            using var trace = path == null ? null : new StreamWriter(Path.Combine(path, take + ".csv"));
            trace?.WriteLine("tick,id,enemy,distance,x,y,z,hp");
            for (int tick = speed; tick <= end; tick += speed)
            {
                b.AdvanceFrame(1f / 30);
                Assert.That(sim.State.Tick, Is.EqualTo(tick), take);
                if (trace != null)
                    foreach (var e in sim.State.Enemies)
                    {
                        var p = b.EnemyRootPosition(e.Id);
                        trace.WriteLine(FormattableString.Invariant($"{tick},{e.Id.Value},{e.Definition.Id.Value},{e.DistanceAlongPath:R},{p.x:R},{p.y:R},{p.z:R},{e.Health}"));
                    }
                if (tick == shot)
                {
                    Assert.That(sim.State.Enemies.Any(e => e.Definition.Id.Value == kind), take);
                    yield return IconFrame(path, take);
                    if (path != null && kind == "swarm") yield return WaveCost(path, b, take);
                }
                if (path == null) continue;
                if (kind == "rift-warden" && tick is 342 or 560 or 740 ||
                    kind == "swarm" && tick == 240 || kind == "shade" && tick is 16 or 270 or 468)
                    yield return IconFrame(path, take + "-" + tick);

                if (speed == 1 && tick >= shot && cycle < order.Length)
                {
                    var subject = sim.State.Enemies.First(e => e.Definition.Id.Value == kind);
                    var root = b.EnemyRootPosition(subject.Id);
                    var body = b.GetComponentsInChildren<EnemyHealthBarView>().Single(v => v.transform.position == root)
                        .GetComponentInChildren<InkEnemyView>().Body;
                    if (body.sprite.name.EndsWith("Stride" + order[cycle], StringComparison.Ordinal))
                    {
                        var point = body.bounds.center;
                        var size = kind == "rift-warden" ? 202 : kind == "swarm" ? 78 : 150;
                        var capture = Path.Combine(path, "cycle");
                        yield return CampaignMenuTestUi.Capture(capture, kind + "-" + cycle, point, size, size);
                        File.AppendAllText(Path.Combine(capture, "poses.csv"),
                            $"{kind},{subject.Id.Value},{tick},{cycle},{body.sprite.name}\n");
                        cycle++;
                    }
                }
                if (video && FilmTick(kind, tick))
                {
                    yield return new WaitForEndOfFrame();
                    var dir = Path.Combine(path, "film", speed.ToString(), kind);
                    Directory.CreateDirectory(dir);
                    var frame = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(dir, $"{tick:D4}.jpg"), frame.EncodeToJPG(94));
                    Object.Destroy(frame);
                    yield return null;
                }
            }
            if (speed == 1 && path != null) Assert.That(cycle, Is.EqualTo(4), kind);
        }

        private static bool FilmTick(string kind, int tick) => kind switch
        {
            "shade" => tick <= 60 || tick is >= 142 and <= 228 || tick >= 430,
            "swarm" => tick <= 270,
            "flyer" => tick >= 42,
            "rift-warden" => tick is >= 318 and <= 406 or >= 454 and <= 572 or >= 686,
            _ => tick <= 225
        };

        private static IEnumerator WaveCost(string path, BattleSceneController b, string take)
        {
            using var rows = new StreamWriter(Path.Combine(path, take + "-cost.csv"));
            rows.WriteLine("frame,batches,draws,triangles,bodies,passes,materials,bytes15");
            var textures = AssetDatabase.FindAssets("Stride t:Texture2D", new[] { "Assets/_Game/Art/Sprites/InkAndLanterns" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
            Assert.That(textures.Length, Is.EqualTo(15));
            var bytes = textures.Sum(t => Profiler.GetRuntimeMemorySizeLong(t));
            var bodies = b.GetComponentsInChildren<InkEnemyView>();
            var passes = bodies.SelectMany(v => v.GetComponentsInChildren<SpriteRenderer>()).ToArray();
            var materials = passes.Select(r => r.sharedMaterial).Distinct().Count();
            Assert.That(passes.Length, Is.EqualTo(2 * bodies.Length));
            Assert.That(materials, Is.EqualTo(2));
            for (int i = 0; i < 24; i++)
            {
                yield return new WaitForEndOfFrame();
                if (i >= 4) rows.WriteLine($"{i},{UnityStats.batches},{UnityStats.drawCalls},{UnityStats.triangles},{bodies.Length},{passes.Length},{materials},{bytes}");
            }
        }
    }
}
#endif
