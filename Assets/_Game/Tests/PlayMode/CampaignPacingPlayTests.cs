#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;
using Object = UnityEngine.Object;

namespace Veilward.Tests.PlayMode
{
    public sealed partial class HybridPanelTests
    {
        // Реальные покупки из серии passive. Косая черта отделяет подготовки.
        private static readonly (string Choice, string Orders, int End)[] Routes =
        {
            ("far_sight", "G(-2:0) S(-1:0)/G(1:0)//S(2:0)/G(-2:-1)/S(2:1)//G(-1:-1)", 3238),
            ("breach", "F(-2:-1) S(2:1)/m1/G(-2:-2)/S(2:2) G(-4:0)/S(4:0)/G(-4:-1)/S(4:1)/+1", 3488),
            ("far_sight", "F(1:0) T(1:-1)/G(1:2)/+1/G(-1:2)/G(0:2) S(2:2)/S(-1:0)/+1/+2", 5708),
            ("pact", "F(3:0) S(3:1) m1/G(4:0)/S(4:1)/G(2:0)/S(2:1)/G(1:0)/S(1:1)/+3/F(0:0)", 4085),
            ("far_sight", "G(3:1) G(3:0) S(-1:-1)/S(-1:0)//S(2:1)/G(2:0)/S(4:0)/G(4:1) S(-2:0)/S(0:0)/+1", 4139),
            ("lantern_gift", "F(3:0) S(3:-1) m1 G(-1:0)//S(-1:1)/G(2:0)/S(2:-1) G(4:-1)/S(0:0)/+3/+5/+2", 4954),
            ("far_sight", "G(1:0) S(2:0)/G(-2:-1)/S(-1:-1)/G(-2:0)/S(-1:0)/G(1:-1)/S(2:-1)/G(-4:1)/S(1:1)/+1", 4619),
            ("pact", "F(1:-2) T(2:-1) e1/G(-2:0)//S(-3:-1)/S(2:-2)//S(-1:0)//+1/G(0:-2)", 8077),
            ("lantern_gift", "G(-2:0) G(-1:0)/S(1:0)/S(2:0)/S(-2:-1)/G(-1:-1)/S(1:-1) G(2:-1)/S(-4:1)/S(-4:0)/+1/+2", 3771),
            ("resolve", "F(-1:-1) T(-2:0) G(-1:0)/G(-2:-1)/S(-4:1)/S(-4:0)/S(-1:2)/S(-5:1) G(-5:0)/S(0:0)/+2 F(1:0)/+2/+3 T(2:0)", 3425),
        };

        private IEnumerator ColdCampaignMenu(string id)
        {
            foreach (var point in new[] { "before", "pending", "accepted", "last", "victory" })
            {
                var store = new WaveCheckpointStore(Path.Combine(_root, id, point));
                var source = new WaveCheckpointStore(Path.Combine("TestResults/Bal91/cold", id, point));
                Directory.CreateDirectory(store.RootDirectory);
                File.Copy(source.PrimaryPath, store.PrimaryPath);
                var expected = WaveCheckpointJson.Deserialize(File.ReadAllText(source.PrimaryPath));
                if (point == "victory")
                {
                    yield return SceneManager.LoadSceneAsync("MainMenu");
                    yield return null;
                    var menu = Object.FindFirstObjectByType<MainMenuController>();
                    menu.ConfigureStore(store);
                    menu.RefreshCheckpointStatus();
                    Assert.That(menu.ContinueButton.interactable, Is.False);
                    // У двух вводных карт свои файлы открытия. Импорт рекорда из слота идёт с Обсерватории.
                    if (CampaignCatalog.MissionIndex(id) >= 2)
                        Assert.That(new CampaignProgressStore(store.RootDirectory).GetBestStars(id), Is.EqualTo(3), id);
                }
                else
                {
                    yield return ThroughMenu(store.RootDirectory);
                    var sim = Battle.Simulation;
                    Assert.That(sim.Blessings.ContentId, Is.EqualTo(id));
                    Assert.That(sim.State.WaveIndex, Is.EqualTo(expected.state.waveIndex));
                    Assert.That(sim.State.Gold, Is.EqualTo(expected.state.gold));
                    Assert.That(sim.BlessingState, Is.EqualTo(expected.state.blessing.phase));
                    Assert.That(sim.AbilityState.CooldownRemainingTicks, Is.EqualTo(expected.state.ability.CooldownRemainingTicks));
                }
                TestContext.WriteLine($"Continue {id} {point} wave={expected.state.waveIndex+1}");
            }
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator CampaignPacingTouch()
        {
            if (Environment.GetEnvironmentVariable("VEILWARD_PACING_COLD") == "read")
            {
                for (int map = 1; map <= Routes.Length; map++)
                {
                    yield return ColdCampaignMenu(FinalId(map));
                    yield return ColdCampaignMenu(CampaignCatalog.Latest(FinalId(map)));
                }
            }
            var output = Environment.GetEnvironmentVariable("VEILWARD_PACING_FRAMES");
            if (string.IsNullOrEmpty(output)) yield return PlayCampaign(null, false);
            else yield return CampaignMenuTestUi.AtGameViewSizes(aspect =>
                PlayCampaign(Path.Combine(output, aspect), aspect == "16x10"));
        }

        private IEnumerator PlayCampaign(string folder, bool english)
        {
            UiStrings.SetLanguage(english ? UiLanguage.English : UiLanguage.Russian);
            using var touch = new SyntheticTouchscreen();
            int finger = 0;
            var scale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                foreach (int m in new[] { 10, 8, 1, 3, 2, 4, 5, 6, 7, 9 })
                {
                    if (folder != null && m == 10)
                    {
                        yield return Load(FinalId(m));
                        Insets();
                        yield return CampaignMenuTestUi.Capture(folder, "before");
                    }
                    var route = Routes[m - 1];
                    var orders = route.Orders.Split('/');
                    var id = CampaignCatalog.Latest(FinalId(m));
                    if (m == 1) Assert.That(new TutorialProgressStore(_root).TryWrite(TutorialProgress.InProgress));
                    yield return Load(id);
                    var b = Battle;
                    var sim = b.Simulation;
                    var state = sim.State;
                    Assert.That(sim.Blessings.ContentId, Is.EqualTo(id));
                    Assert.That(state.WaveCount, Is.EqualTo(orders.Length));
                    Insets();
                    yield return null;
                    var counter = GameObject.Find("Wave Value").GetComponent<Text>();
                    var phase = GameObject.Find("Battle Phase").GetComponent<Text>();
                    int enemies = 0, shots = 0, flame = 0, hybrid = 0, marks = 0, effects = 0;
                    var reactions = b.GetComponentsInChildren<ReactionEffectView>(true);
                    IEnumerator Tap(Button button)
                    {
                        Assert.That(button.isActiveAndEnabled && button.interactable, Is.True, button.name);
                        yield return touch.Tap(b, Center(button), ++finger);
                    }
                    for (int w = 0; w < orders.Length; w++)
                    {
                        var last = w + 1 == orders.Length;
                        string label = $"{id} W{w+1}";
                        Assert.That(state.Phase, Is.EqualTo(BattlePhase.Preparation), label);
                        Assert.That(state.WaveIndex, Is.EqualTo(w), label);
                        Assert.That(counter.text, Is.EqualTo(UiStrings.Format("battle.wave.counter", w + 1, orders.Length)));
                        if (m == 1 && (w == 0 || last))
                            Assert.That(b.OpeningFoxBanner.IsVisible, Is.True, label);
                        if (w != 0)
                        {
                            Assert.That(phase.text, Does.Contain("×"), label);
                            if (m == 10 && last)
                                Assert.That(phase.text, Is.EqualTo(UiStrings.Language == UiLanguage.Russian
                                    ? "Латник ×7 · Рой ×15\nСтраж · Летун ×11"
                                    : "Armor ×7 · Swarm ×15\nWarden · Flyer ×11"));
                            Assert.That(phase.cachedTextGenerator.lineCount, Is.LessThanOrEqualTo(2), label + phase.text);
                        }
                        if (last)
                            Assert.That(GameObject.Find("Boss Panel") != null,
                                Is.EqualTo(sim.Waves[w].Groups.Any(g => g.Enemy.Id.Value == BossHudController.BossId)), label);
                        if (w == 0 || last || w == 8 && m == 10)
                            yield return CampaignMenuTestUi.Capture(folder, $"{m}-prepare-{w+1}");
                        foreach (var order in orders[w].Split(' ', StringSplitOptions.RemoveEmptyEntries))
                        {
                            var op = order[0];
                            bool build = char.IsUpper(op);
                            var args = order.Substring(1).Trim('(', ')').Split(':');
                            var cell = build ? new GridCoordinate(int.Parse(args[0]), int.Parse(args[1])) :
                                state.Towers[int.Parse(args[0])-1].Coordinate;
                            var oldGold = state.Gold;
                            yield return touch.Tap(b, Camera.main.WorldToScreenPoint(b.GetCellCenter(cell)), ++finger);
                            Assert.That(Placement.SelectedCell, Is.EqualTo(cell), label + order);
                            if (build)
                            {
                                yield return Tap(Placement.CatalogButtons["FTGS".IndexOf(op)]);
                                yield return Tap(Button("Confirm Button"));
                            }
                            else
                            {
                                yield return Tap(Option(op switch { '+' => 0, 'e' => 1, 'm' => 3, _ => throw new ArgumentException(order) }));
                                yield return Tap(Confirm);
                            }
                            Assert.That(state.Gold, Is.InRange(0, oldGold-1), label + order);
                        }
                        var speed = (english || folder == null && w % 2 == 1) ? 2 : 1;
                        if (speed == 2) yield return Tap(Button("Battle Speed Button"));
                        yield return Tap(Button("Start Wave Button"));
                        Assert.That(state.Phase, Is.EqualTo(BattlePhase.Combat), label);
                        Assert.That(b.BattleSpeed, Is.EqualTo(speed));
                        bool snapped = false;
                        for (var frame = 0; frame < 2500 && state.Phase == BattlePhase.Combat; frame++)
                        {
                            b.AdvanceFrame(1f / 30);
                            int basic = 0, fire = 0, evolved = 0, active = 0;
                            for (int k = 0; k < BasicProjectilePool.Capacity; k++)
                                if (b.BasicProjectiles.GetView(k).Remaining > 0) basic++;
                            for (int k = 0; k < FlameProjectilePool.Capacity; k++)
                                if (b.FlameProjectiles.GetView(k).Remaining > 0) fire++;
                            for (int k = 0; k < HybridProjectilePool.Capacity; k++)
                                if (b.HybridProjectiles.GetView(k).Remaining > 0) evolved++;
                            foreach (var effect in reactions) if (effect.RemainingSeconds > 0) active++;
                            shots = Math.Max(shots, basic);
                            flame = Math.Max(flame, fire);
                            hybrid = Math.Max(hybrid, evolved);
                            effects = Math.Max(effects, active);
                            if (state.Enemies.Count > enemies || frame % 30 == 0)
                            {
                                enemies = Math.Max(enemies, state.Enemies.Count);
                                var views = b.GetComponentsInChildren<EnemyStatusView>();
                                marks = Math.Max(marks, views.Sum(v => v.VisibleSlotCount));
                                // Метки Стража принадлежат отдельной панели над полем.
                                var ordinary = state.Enemies.Count(e => e.Definition.Id.Value != BossHudController.BossId);
                                Assert.That(views.Length, Is.GreaterThanOrEqualTo(ordinary), label);
                            }
                            if (last && !snapped && sim.WaveElapsedTicks >=
                                Math.Max(100, sim.Waves[w].Groups.Max(g => g.FirstSpawnTick) + 32))
                            {
                                snapped = true;
                                yield return CampaignMenuTestUi.Capture(folder, $"{m}-combat");
                            }
                            else if (frame % 120 == 0) yield return null;
                        }
                        yield return null;
                        Assert.That(state.Phase, Is.EqualTo(last ? BattlePhase.Victory : BattlePhase.WaveComplete), label);
                        if (w + 1 == sim.Blessings.Wave)
                        {
                            Assert.That(sim.PendingBlessing, Is.Not.Null);
                            yield return Tap(Button("Blessing " + route.Choice));
                            yield return CampaignMenuTestUi.Capture(folder, $"{m}-choice");
                            yield return Tap(Button("Accept Blessing"));
                            Assert.That(sim.ActiveBlessing, Is.EqualTo(route.Choice));
                        }
                        if (!last) yield return Tap(Button("Next Wave Button"));
                    }
                    Assert.That(sim.VictoryStars, Is.EqualTo(3), id);
                    Assert.That(state.Tick, Is.EqualTo(route.End), id);
                    TestContext.WriteLine($"{id} tick={state.Tick} enemies={enemies} marks={marks} basic={shots} flame={flame} hybrid={hybrid} reactions={effects}");
                    yield return CampaignMenuTestUi.Capture(folder, $"{m}-result");

                    void Insets()
                    {
                        if (english || folder == null) return;
                        var area = Object.FindFirstObjectByType<BattleHudSafeArea>();
                        area.enabled = false;
                        typeof(BattleHudSafeArea).GetMethod("ApplySafeArea", System.Reflection.BindingFlags.Instance |
                            System.Reflection.BindingFlags.NonPublic).Invoke(area,
                            new object[] { new Rect(44, 20, 1512, 680), new Vector2(1600, 720), 1f });
                    }
                }
            }
            finally { Time.timeScale = scale; }
        }
    }
}
#endif
