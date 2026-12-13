#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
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
    public sealed partial class HybridPanelTests
    {
        private const string Sanctuary7 = "eight-wave-ability-boss-v7";

        private static void SetPending(BattleSimulation sim)
        {
            var cp = sim.ExportCheckpoint();
            cp.phase = BattlePhase.WaveComplete;
            cp.waveIndex = sim.Blessings.Wave - 1;
            cp.blessing.phase = BlessingPhase.Pending;
            sim.RestoreCheckpoint(cp);
        }

        private IEnumerator ThroughMenu(string root)
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            menu.ConfigureStore(new WaveCheckpointStore(root));
            Assert.That(menu.ContinueButton.interactable, Is.True, menu.StatusText.text);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(Battle.Simulation.Blessings, Is.Not.Null);
        }

        private static void FirstFour(BattleSceneController b)
        {
            var cells = new[] { Left, new GridCoordinate(-1, 0), new GridCoordinate(1, 0), Right,
                new GridCoordinate(-2, -1), new GridCoordinate(2, 1) };
            var names = new[] { "gale", "tide", "gale", "gale", "stone", "stone" };
            var sim = b.Simulation;
            for (int w = 1; w <= 4; w++)
            {
                int i = sim.State.Towers.Count;
                while (i < names.Length && b.PlaceTower(new TowerDefinitionId(names[i]), cells[i]).Success) i++;
                Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                for (int tick = 0; tick < 2000 && sim.State.Phase == BattlePhase.Combat; tick++)
                    b.AdvanceFrame(1f / 30);
                Assert.That(sim.State.BaseHealth, Is.EqualTo(20));
                if (w < 4) Assert.That(b.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
            Assert.That(sim.PendingBlessing, Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator BlessingRangeMatchesBuildUpgradeAndEvolutionPreview()
        {
            yield return Load(Sanctuary7);
            var battle = Battle;
            var sim = battle.Simulation;
            SetPending(sim);
            Assert.That(sim.AcceptBlessing(sim.PendingBlessing, Blessing.Sight));
            Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            yield return null;
            var ring = (LineRenderer)typeof(BattlePlacementController).GetField("rangePreview",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(Placement);
            void Check(string id, int level, bool preview = true)
            {
                var definition = sim.TowerCatalog.Get(new TowerDefinitionId(id)).Levels[level - 1];
                Assert.That(ring.GetPosition(0).x, Is.EqualTo(definition.Range + .2f).Within(.00001f));
                if (preview)
                    Assert.That(GameObject.Find("Evolution/Stats").GetComponent<Text>().text,
                        Is.EqualTo(TowerDisplay.CoreStats(definition, true, sim)));
            }
            Assert.That(Placement.TrySelectCell(Left));
            Placement.CatalogButtons[0].onClick.Invoke();
            Check("flame", 1, false);
            Placement.ConfirmSelection();
            yield return null;
            Assert.That(Placement.TrySelectCell(Left));
            Check("flame", 2);
            Option(1).onClick.Invoke();
            Check("steam", 1);
        }

        [UnityTest]
        public IEnumerator BlessingInteraction()
        {
            if (string.IsNullOrEmpty(Evidence)) yield return ShowBlessings(null);
            else yield return CampaignMenuTestUi.AtGameViewSizes(ShowBlessings);
        }

        private IEnumerator ShowBlessings(string aspect)
        {
            using var touch = new SyntheticTouchscreen();
            foreach (var language in new[] { UiLanguage.Russian, UiLanguage.English })
            foreach (var map in new[] { Sanctuary7, "bridge-between-islands-v6", "last-seal-v4" })
            {
                bool opening = map == Sanctuary7;
                var path = aspect == null ? null : Path.Combine(Evidence, aspect, language.ToString());
                var record = opening && aspect == "20x9" && language == UiLanguage.Russian;
                UiStrings.SetLanguage(language);
                yield return Load(map);
                if (opening)
                {
                    FirstFour(Battle);
                    yield return null;
                    yield return ThroughMenu(_root);
                }
                else SetPending(Battle.Simulation);
                var b = Battle;
                var sim = b.Simulation;
                var area = Object.FindFirstObjectByType<BattleHudSafeArea>();
                area.enabled = false;
                var size = new Vector2(Screen.width, Screen.height);
                var safe = new Rect(44, 20, size.x - 88, size.y - 40);
                typeof(BattleHudSafeArea).GetMethod("ApplySafeArea", System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic).Invoke(area, new object[] { safe, size, 1f });
                yield return null;
                yield return null;
                var accept = Button("Accept Blessing");
                Assert.That(accept.interactable, Is.False);
                Assert.That(b.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.RejectedPendingBlessing));
                Assert.That(Placement.TrySelectCell(Left), Is.False);
                var gold = sim.State.Gold;
                var id = opening ? Blessing.Gift : map == "last-seal-v4" ? Blessing.Resolve : Blessing.Seal;
                var card = Button("Blessing " + id);
                if (opening) yield return Hold(path, "continued", record);
                yield return touch.Tap(b, Center(card), 1);
                Assert.That(accept.interactable);
                Assert.That(sim.ActiveBlessing, Is.Null);
                Assert.That(sim.State.Gold, Is.EqualTo(gold));
                yield return Hold(path, map, record);
                foreach (var text in accept.transform.parent.GetComponentsInChildren<Text>())
                    Assert.That(text.cachedTextGenerator.characterCountVisible, Is.GreaterThan(0), text.text);
                if (opening)
                {
                    touch.Press(Center(accept), 2);
                    yield return null;
                    yield return touch.Tap(b, Center(Button("Blessing pact")), 3);
                    touch.Release(Center(accept), 2);
                    yield return null;
                    yield return null;
                    Assert.That(sim.ActiveBlessing, Is.Null);
                    Assert.That(sim.State.Gold, Is.EqualTo(gold));
                    var hud = Object.FindFirstObjectByType<BattlePlayerHud>();
                    Assert.That(hud.HandleBackAction());
                    yield return null;
                    Assert.That(b.IsPaused && sim.PendingBlessing != null);
                    var pause = b.GetComponent<BattlePauseController>();
                    pause.OnApplicationPause(true);
                    Assert.That(pause.Resume(), Is.False);
                    pause.OnApplicationPause(false);
                    Assert.That(hud.HandleBackAction());
                    UiStrings.SetLanguage(language == UiLanguage.English ? UiLanguage.Russian : UiLanguage.English);
                    yield return null;
                    Assert.That(accept.GetComponentInChildren<Text>().text, Is.EqualTo(UiStrings.Get("blessing.confirm")));
                    UiStrings.SetLanguage(language);
                    yield return null;
                    yield return touch.Tap(b, Center(card), 4);
                }
                yield return touch.Tap(b, Center(accept), 5);
                accept.onClick.Invoke();
                Assert.That(sim.ActiveBlessing, Is.EqualTo(id));
                Assert.That(sim.State.Gold, Is.EqualTo(gold + (opening ? Blessing.Gold : 0)));
                Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
                Assert.That(Placement.HasSelection, Is.False);
                if (opening) yield return Hold(path, "accepted", record);
                Assert.That(b.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
                yield return null;
                yield return touch.Tap(b, Center(Button("Active Blessing")), 6);
                Assert.That(GameObject.Find("Blessing Details"), Is.Not.Null);
                yield return Hold(path, "active-" + map, record, 25);
            }
        }

        private sealed class FailingWriter : IWaveCheckpointWriter
        {
            private readonly FileWaveCheckpointWriter _disk = new();
            public bool Fail;
            public void WriteTemporary(string path, string json)
            {
                if (Fail) throw new IOException("H3 IO");
                _disk.WriteTemporary(path, json);
            }
            public void Commit(string temporary, string primary, string backup) => _disk.Commit(temporary, primary, backup);
        }

        [UnityTest]
        public IEnumerator BlessingRetryDoesNotPayTwice()
        {
            var writer = new FailingWriter();
            var slot = new WaveCheckpointStore(_root, writer);
            BattleSessionContext.SetNewGame(slot, Sanctuary7);
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            var b = Battle;
            var sim = b.Simulation;
            SetPending(sim);
            writer.Fail = true;
            LogAssert.Expect(LogType.Error, "Checkpoint save failed: H3 IO");
            Assert.That(b.GetComponent<BattleCheckpointController>().ObservePhaseTransition(), Is.False);
            yield return null;
            Assert.That(GameObject.Find("Accept Blessing"), Is.Null);
            writer.Fail = false;
            Button("Retry Blessing Save").onClick.Invoke();
            yield return null;
            var prior = File.ReadAllText(slot.PrimaryPath);
            var gold = sim.State.Gold;
            Button("Blessing lantern_gift").onClick.Invoke();
            writer.Fail = true;
            LogAssert.Expect(LogType.Error, "Checkpoint save failed: H3 IO");
            Button("Accept Blessing").onClick.Invoke();
            Assert.That(b.ContinueToNextWave(), Is.Not.EqualTo(WaveTransitionResult.Continued));
            Assert.That(File.ReadAllText(slot.PrimaryPath), Is.EqualTo(prior));
            writer.Fail = false;
            Button("Retry Blessing Save").onClick.Invoke();
            Assert.That(sim.State.Gold, Is.EqualTo(gold + Blessing.Gold));
            yield return ThroughMenu(_root);
            Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(gold + Blessing.Gold));
            Assert.That(Battle.Simulation.ActiveBlessing, Is.EqualTo(Blessing.Gift));
        }

        [UnityTest]
        public IEnumerator BlessingColdSlots()
        {
            var stage = Environment.GetEnvironmentVariable("VEILWARD_H3_COLD");
            var directory = stage is "write" or "read" ? Path.GetFullPath("TestResults/HYBRID.3/cold") : _root;
            foreach (var name in new[] { "pending", "accepted", "prep", "spent", "backup", "wildfire", "magma" })
            {
                var root = Path.Combine(directory, name);
                var slot = new WaveCheckpointStore(root);
                var hybrid = name is "wildfire" or "magma";
                if (stage != "read")
                {
                    Assert.That(new TutorialProgressStore(root).TryWrite(TutorialProgress.Skipped));
                    BattleSessionContext.SetNewGame(slot, Sanctuary7);
                    yield return SceneManager.LoadSceneAsync("Battle");
                    yield return null;
                    var b = Battle;
                    if (hybrid)
                        ConvertTower(Left, Right, "flame", name == "magma" ? "stone" : "gale", name == "magma" ? 3 : 2);
                    else
                    {
                        FirstFour(b);
                        yield return null;
                        if (name != "pending")
                        {
                            Button("Blessing lantern_gift").onClick.Invoke();
                            Button("Accept Blessing").onClick.Invoke();
                            if (name != "accepted")
                            {
                                Assert.That(b.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
                                if (name is "spent" or "backup")
                                    Assert.That(b.PlaceTower(new TowerDefinitionId("tide"), new GridCoordinate(-3, 0)).Success);
                            }
                        }
                    }
                    if (name == "backup") File.WriteAllText(slot.PrimaryPath, "{");
                    if (stage == "write") continue;
                }
                var bytes = File.ReadAllBytes(slot.PrimaryPath);
                yield return ThroughMenu(root);
                var sim = Battle.Simulation;
                Assert.That(File.ReadAllBytes(slot.PrimaryPath), Is.EqualTo(bytes));
                if (hybrid)
                {
                    Assert.That(sim.State.Towers.Single().Definition.Id.Value, Is.EqualTo(name));
                    Assert.That(sim.State.Gold, Is.EqualTo(name == "wildfire" ? 106 : 103));
                    Assert.That(sim.BlessingState, Is.EqualTo(BlessingPhase.Before));
                    continue;
                }
                bool pending = name == "pending";
                Assert.That(sim.BlessingState, Is.EqualTo(pending ? BlessingPhase.Pending : BlessingPhase.Accepted));
                Assert.That(sim.State.Phase, Is.EqualTo(pending || name == "accepted" ? BattlePhase.WaveComplete : BattlePhase.Preparation));
                Assert.That(sim.State.Gold, Is.EqualTo(240 + 4 * 20 + 26 * 5 -
                    sim.State.Towers.Sum(t => t.InvestedGold) + (pending ? 0 : Blessing.Gold)), name);
                Assert.That(sim.State.Towers.Any(t => t.Coordinate == new GridCoordinate(-3, 0)), Is.EqualTo(name == "spent"));
                if (pending) Assert.That(Button("Accept Blessing").interactable, Is.False);
                else Assert.That(sim.ActiveBlessing, Is.EqualTo(Blessing.Gift));
            }
        }

        [UnityTest]
        public IEnumerator BlessingFoxAndAffordableFinalPurchase()
        {
            Assert.That(new TutorialProgressStore(_root).TryWrite(TutorialProgress.InProgress));
            yield return Load(Sanctuary7);
            var b = Battle;
            var fox = b.OpeningFoxBanner;
            var sim = b.Simulation;
            Assert.That(fox.Message, Is.EqualTo(UiStrings.Get("blessing.road")));
            Assert.That(b.PlaceTower(new TowerDefinitionId("flame"), Left).Success);
            fox.Refresh();
            Assert.That(fox.Message, Is.EqualTo(UiStrings.Get("blessing.second")));
            Assert.That(b.PlaceTower(new TowerDefinitionId("tide"), Right).Success);
            fox.Refresh();
            Assert.That(fox.Message, Is.EqualTo(UiStrings.Get("blessing.pair")));
            fox.Dismiss();
            fox.Refresh();
            Assert.That(fox.IsVisible, Is.False);
            yield return ThroughMenu(_root);
            b = Battle;
            fox = b.OpeningFoxBanner;
            sim = b.Simulation;
            fox.Refresh();
            Assert.That(fox.IsVisible, Is.False);
            Assert.That(sim.State.Towers.Count, Is.EqualTo(2));
            var cp = sim.ExportCheckpoint();
            cp.waveIndex = 3;
            sim.RestoreCheckpoint(cp);
            fox.Refresh();
            Assert.That(fox.Message, Is.EqualTo(UiStrings.Get("blessing.once")));
            SetPending(sim);
            sim.AcceptBlessing(sim.PendingBlessing, Blessing.Sight);
            sim.ContinueToNextWave();
            cp = sim.ExportCheckpoint();
            cp.waveIndex = 7;
            cp.gold = 0;
            sim.RestoreCheckpoint(cp);
            fox.Refresh();
            Assert.That(fox.IsVisible, Is.False);
            var checks = fox.SpendChecks;
            Assert.That(checks, Is.Positive);
            for (int i = 0; i < 64; i++) fox.Refresh();
            Assert.That(fox.SpendChecks, Is.EqualTo(checks));
            var pause = b.GetComponent<BattlePauseController>();
            pause.Pause();
            cp.gold = 40;
            sim.RestoreCheckpoint(cp);
            fox.Refresh();
            Assert.That(fox.SpendChecks, Is.EqualTo(checks));
            Assert.That(pause.Resume());
            fox.Refresh();
            Assert.That(fox.SpendChecks, Is.EqualTo(checks + 1));
            Assert.That(fox.IsVisible);
            Assert.That(fox.Message, Is.EqualTo(UiStrings.Get("blessing.spend")));
            Assert.That(sim.TryPreviewEvolution(sim.State.Towers[0].Id, new TowerDefinitionId("steam"), out var proposal));
            Assert.That(sim.EvolveTower(proposal).Success);
            fox.Refresh();
            Assert.That(fox.SpendChecks, Is.EqualTo(checks + 2));
            Assert.That(fox.IsVisible, Is.False);
            sim.RestoreCheckpoint(cp);
            fox.Refresh();
            Assert.That(fox.IsVisible);
            fox.Dismiss();
            checks = fox.SpendChecks;
            sim.RestoreCheckpoint(cp);
            fox.Refresh();
            Assert.That(fox.SpendChecks, Is.EqualTo(checks));
            Assert.That(fox.IsVisible, Is.False);
        }
    }
}
#endif
