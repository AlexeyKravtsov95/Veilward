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
using Veilward.Tests.Shared;
using Object = UnityEngine.Object;

namespace Veilward.Tests.PlayMode
{
    public sealed class BridgeHeartAltarPlayModeTests : HistoricalCampaignFixture
    {
        private const float StepSeconds = 1f / SimulationTiming.TicksPerSecond;
        private static readonly Vector3 RoadJoinCropCenter = new Vector3(4.5f, 0.72f, 2f);
        private const int RoadJoinCropWidth = 400;
        private const int RoadJoinCropHeight = 300;
        private static readonly GridCoordinate[] ExpectedBuildCells =
        {
            new GridCoordinate(-5, -1), new GridCoordinate(-4, -1), new GridCoordinate(-4, 1),
            new GridCoordinate(-3, 1), new GridCoordinate(-2, -1), new GridCoordinate(-2, 1),
            new GridCoordinate(2, -1), new GridCoordinate(2, 1), new GridCoordinate(3, -1),
            new GridCoordinate(4, -1), new GridCoordinate(4, 1), new GridCoordinate(4, 3),
            new GridCoordinate(5, 1), new GridCoordinate(5, 3), new GridCoordinate(6, 2)
        };

        private string _profile;
        private WaveCheckpointStore _store;
        private UiLanguage _language;

        [SetUp]
        public void SetUp()
        {
            _language = UiStrings.Language;
            UiStrings.SetLanguage(UiLanguage.Russian);
            _profile = Path.Combine(Path.GetTempPath(), "veilward-bridge-heart-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_profile);
            _store = new WaveCheckpointStore(_profile);
            MainMenuController.CheckpointStoreFactory = () => _store;
            BattleSessionContext.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            MainMenuController.CheckpointStoreFactory = null;
            BattleSessionContext.Clear();
            UiStrings.SetLanguage(_language);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            if (Directory.Exists(_profile)) Directory.Delete(_profile, recursive: true);
        }

        [UnityTest]
        public IEnumerator Bridge_MapToBattle_EndsAtTheAltarAndPulsesOnLeak()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_BRIDGE_HEART_CAPTURE_DIR");
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(output) && Environment.GetEnvironmentVariable("VEILWARD_BRIDGE_HEART_CAPTURE_PROFILES") == "1")
            {
                yield return CampaignMenuTestUi.AtGameViewSizes(aspect => RunBridge(Path.Combine(output, aspect), captureClip: false));
                yield break;
            }
#endif
            yield return RunBridge(output, captureClip: true);
        }

        private IEnumerator RunBridge(string output, bool captureClip)
        {
            var progress = new CampaignProgressStore(_profile);
            Assert.That(progress.TryUnlockBridge(), Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId, 3), Is.True);
            Assert.That(new TutorialProgressStore(_profile).TryWrite(TutorialProgress.Skipped), Is.True);

            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Open();
            var view = CampaignMenuTestUi.View;
            view.Node(1).Button.onClick.Invoke();
            yield return null;
            Assert.That(view.Node(1).IsSelected, Is.True);
            Assert.That(view.MissionTitle.text, Is.EqualTo(UiStrings.Get("mission.bridge")));
            yield return CampaignMenuTestUi.Capture(output, "01-campaign-node2");

            view.StartButton.onClick.Invoke();
            yield return null;
            yield return null;

            var battle = ResumeBattle();
            AssertBridgeAltarState(battle);

            var simulation = battle.Simulation;
            Assert.That(simulation.Path.Points, Is.EqualTo(new[]
            {
                new GridCoordinate(-5, -2), new GridCoordinate(-3, -2), new GridCoordinate(-3, 0),
                new GridCoordinate(3, 0), new GridCoordinate(3, 2), new GridCoordinate(5, 2)
            }));
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(12));
            Assert.That(simulation.State.Gold, Is.EqualTo(170));
            Assert.That(simulation.State.WaveCount, Is.EqualTo(6));
            AssertBuildMaskPreserved(simulation);

            Assert.That(battle.ChooseElement(new ChooseElementCommand(
                simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            battle.OpeningFoxBanner.Dismiss();
            yield return null;
            yield return CampaignMenuTestUi.Capture(output, "02-battle-preparation");
            yield return CampaignMenuTestUi.Capture(output, "02b-road-join-preparation",
                RoadJoinCropCenter, RoadJoinCropWidth, RoadJoinCropHeight);

            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            battle.enabled = false;
            battle.FreezePresentationClock();
            battle.AdvanceFrame(0);
            var approach = simulation.Path.TotalLength - 1.05f;
            for (var tick = 0; tick < 1800 && !simulation.State.Enemies.Any(enemy => enemy.DistanceAlongPath >= approach); tick++)
                battle.AdvanceFrame(StepSeconds);
            Assert.That(simulation.State.Enemies.Any(enemy => enemy.DistanceAlongPath >= approach), Is.True);
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(12));
            yield return CampaignMenuTestUi.Capture(output, "03-battle");
            yield return CampaignMenuTestUi.Capture(output, "04-road-join",
                RoadJoinCropCenter, RoadJoinCropWidth, RoadJoinCropHeight);

            var clip = captureClip ? Environment.GetEnvironmentVariable("VEILWARD_BRIDGE_HEART_CLIP_DIR") : null;
            var frame = 0;
            for (var tick = 0; tick < 1800 && simulation.State.BaseHealth == 12; tick++)
            {
                if (!string.IsNullOrEmpty(clip) && tick % 2 == 0)
                    yield return CampaignMenuTestUi.Capture(clip, $"frame-{frame++:000}");
                battle.AdvanceFrame(StepSeconds);
            }
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(11));
            Assert.That(battle.SealHeart.LeakPulseCount, Is.EqualTo(1));
            Assert.That(battle.SealHeart.IsLeakPulseActive, Is.True);
            for (var tick = 0; tick < 5; tick++)
            {
                if (!string.IsNullOrEmpty(clip) && tick % 2 == 0)
                    yield return CampaignMenuTestUi.Capture(clip, $"frame-{frame++:000}");
                battle.AdvanceFrame(StepSeconds);
            }
            yield return CampaignMenuTestUi.Capture(output, "05-leak");
            if (!string.IsNullOrEmpty(clip))
                for (var i = 0; i < 16; i++)
                {
                    yield return CampaignMenuTestUi.Capture(clip, $"frame-{frame++:000}");
                    battle.AdvanceFrame(StepSeconds);
                    battle.AdvanceFrame(StepSeconds);
                }

            for (var tick = 0; tick < 25; tick++) battle.AdvanceFrame(StepSeconds);
            Assert.That(battle.SealHeart.IsLeakPulseActive, Is.False);
        }

        [UnityTest]
        public IEnumerator Bridge_NeighborCellsAroundAltarAcceptTowers()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_BRIDGE_HEART_CAPTURE_DIR");
            Assert.That(new CampaignProgressStore(_profile).TryUnlockBridge(), Is.True);
            Assert.That(new TutorialProgressStore(_profile).TryWrite(TutorialProgress.Skipped), Is.True);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Start(1);
            yield return null;
            yield return null;

            var battle = ResumeBattle();
            AssertBridgeAltarState(battle);
            AssertBuildMaskPreserved(battle.Simulation);

            Assert.That(battle.ChooseElement(new ChooseElementCommand(
                battle.Simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            battle.OpeningFoxBanner.Dismiss();
            yield return null;

            foreach (var cell in new[] { new GridCoordinate(5, 1), new GridCoordinate(6, 2) })
                Assert.That(battle.PlaceTower(new TowerDefinitionId("flame"), cell).Success, Is.True, cell.ToString());
            yield return null;
            Assert.That(battle.Simulation.State.Towers.Count, Is.EqualTo(2));
            foreach (var tower in battle.Simulation.State.Towers)
                Assert.That(battle.transform.Find($"Tower {tower.Id.Value}").position,
                    Is.EqualTo(battle.GetCellCenter(tower.Coordinate)));
            yield return CampaignMenuTestUi.Capture(output, "06-neighbor-towers");
        }

        [UnityTest]
        public IEnumerator SanctuaryVictory_NextMissionOpensBridgeWithAltar()
        {
            Assert.That(new TutorialProgressStore(_profile).TryWrite(TutorialProgress.Skipped), Is.True);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Start(0);
            yield return null;
            yield return null;

            var sanctuary = ResumeBattle();
            Assert.That(sanctuary.SealHeart.transform.Find("Sanctuary Temple").gameObject.activeInHierarchy, Is.True);
            Assert.That(sanctuary.SealHeart.transform.Find("Bridge Altar"), Is.Null);
            PlaySanctuaryToVictory(sanctuary);
            yield return null;

            var nextButton = Resources.FindObjectsOfTypeAll<Button>()
                .Single(b => b.gameObject.scene.IsValid() && b.name == "Next Mission Button");
            Assert.That(nextButton.gameObject.activeInHierarchy, Is.True);
            nextButton.onClick.Invoke();
            yield return null;
            yield return null;

            var bridge = ResumeBattle();
            AssertBridgeAltarState(bridge);
            Assert.That(bridge.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(bridge.Simulation.State.WaveIndex, Is.Zero);
            Assert.That(bridge.Simulation.State.WaveCount, Is.EqualTo(6));
            Assert.That(bridge.Simulation.State.BaseHealth, Is.EqualTo(12));
            Assert.That(bridge.Simulation.State.Gold, Is.EqualTo(170));
            Assert.That(bridge.Simulation.State.ElementProgression.PendingChoiceId, Is.EqualTo("start-resonance"));
            Assert.That(WaveCheckpointJson.Deserialize(File.ReadAllText(_store.PrimaryPath)).scenarioContentId,
                Is.EqualTo(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId));
        }

        [UnityTest]
        public IEnumerator Bridge_ContinueFromExistingSave_RestoresStateAndBridgeAltar()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_BRIDGE_HEART_CAPTURE_DIR");
            Assert.That(new TutorialProgressStore(_profile).TryWrite(TutorialProgress.Skipped), Is.True);

            // 1. Существующий legacy-сейв Моста (Docs/review/BRIDGE/heart-wave-6-preparation.json).
            var legacyBytes = File.ReadAllBytes("Docs/review/BRIDGE/heart-wave-6-preparation.json");
            File.WriteAllBytes(_store.PrimaryPath, legacyBytes);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;

            var battle = ResumeBattle();
            AssertBridgeAltarState(battle);
            Assert.That(battle.SealHeart.IsLeakPulseActive, Is.False);
            Assert.That(battle.Simulation.State.WaveIndex, Is.EqualTo(5));
            Assert.That(battle.Simulation.State.BaseHealth, Is.EqualTo(7));
            Assert.That(battle.Simulation.State.Gold, Is.EqualTo(85));
            Assert.That(battle.Simulation.State.Towers.Count, Is.EqualTo(6));
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(legacyBytes));
            yield return CampaignMenuTestUi.Capture(output, "07-continue-existing-save");

            // 2. Актуальный сейв Моста v3 после строительства и возврата в меню.
            Assert.That(new CampaignProgressStore(_profile).TryUnlockBridge(), Is.True);
            battle.ReturnToMenu();
            yield return null;
            yield return null;
            CampaignMenuTestUi.Start(1);
            yield return null;
            yield return null;
            battle = ResumeBattle();
            Assert.That(battle.ChooseElement(new ChooseElementCommand(
                battle.Simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            Assert.That(battle.PlaceTower(new TowerDefinitionId("flame"), new GridCoordinate(5, 1)).Success, Is.True);
            var savedV3 = File.ReadAllBytes(_store.PrimaryPath);

            battle.ReturnToMenu();
            yield return null;
            yield return null;
            menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;

            battle = ResumeBattle();
            AssertBridgeAltarState(battle);
            Assert.That(battle.SealHeart.IsLeakPulseActive, Is.False);
            Assert.That(battle.Simulation.State.WaveCount, Is.EqualTo(6));
            Assert.That(battle.Simulation.State.BaseHealth, Is.EqualTo(12));
            Assert.That(battle.Simulation.State.Gold, Is.EqualTo(100));
            Assert.That(battle.Simulation.State.Towers.Single().Coordinate, Is.EqualTo(new GridCoordinate(5, 1)));
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(savedV3));
        }

        [UnityTest]
        public IEnumerator SanctuaryAndObservatory_DoNotInheritBridgeAltar()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_BRIDGE_HEART_CAPTURE_DIR");
            var progress = new CampaignProgressStore(_profile);
            Assert.That(progress.TryUnlockObservatory(), Is.True);
            Assert.That(new TutorialProgressStore(_profile).TryWrite(TutorialProgress.Skipped), Is.True);

            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Start(0);
            yield return null;
            yield return null;
            var sanctuary = ResumeBattle();
            Assert.That(sanctuary.SealHeart.transform.Find("Sanctuary Temple").gameObject.activeInHierarchy, Is.True);
            Assert.That(sanctuary.SealHeart.transform.Find("Bridge Altar"), Is.Null);
            Assert.That(sanctuary.ChooseElement(new ChooseElementCommand(
                sanctuary.Simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            sanctuary.OpeningFoxBanner.Dismiss();
            yield return null;
            yield return CampaignMenuTestUi.Capture(output, "08-sanctuary-control");

            sanctuary.ReturnToMenu();
            yield return null;
            yield return null;
            CampaignMenuTestUi.Start(2);
            yield return null;
            yield return null;
            var observatory = ResumeBattle();
            Assert.That(observatory.SealHeart.transform.Find("Bridge Altar"), Is.Null);
            Assert.That(observatory.SealHeart.transform.Find("Sanctuary Temple"), Is.Null);
            Assert.That(observatory.SealHeart.transform.Find("Observatory Armillary").gameObject.activeInHierarchy, Is.True);
            Assert.That(observatory.ChooseElement(new ChooseElementCommand(
                observatory.Simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            observatory.OpeningFoxBanner.Dismiss();
            yield return null;
            yield return CampaignMenuTestUi.Capture(output, "09-observatory-control");
        }

        private static BattleSceneController ResumeBattle()
        {
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var pause = battle.GetComponent<BattlePauseController>();
            pause.OnApplicationFocus(true);
            if (pause.CanResume) pause.Resume();
            return battle;
        }

        private static void AssertBridgeAltarState(BattleSceneController battle)
        {
            var heart = battle.SealHeart.transform;
            Assert.That(heart.position, Is.EqualTo(new Vector3(5, 0, 2)));
            Assert.That(heart.Find("Bridge Altar").gameObject.activeInHierarchy, Is.True);
            Assert.That(heart.Find("Bridge Contact Shadow").gameObject.activeInHierarchy, Is.True);
            Assert.That(heart.Find("Sanctuary Temple"), Is.Null);
            Assert.That(heart.Find("Sanctuary Stairs").gameObject.activeSelf, Is.False);
            Assert.That(battle.SealHeart.BillboardTransform.Find("Dais").gameObject.activeSelf, Is.False);
            Assert.That(battle.SealHeart.CrystalTransform.Find("Crystal").GetComponent<SpriteRenderer>().sprite, Is.Not.Null);
        }

        private static void AssertBuildMaskPreserved(BattleSimulation simulation)
        {
            var map = simulation.Grid.Map;
            var actual = (from y in Enumerable.Range(map.Origin.Y, map.Height)
                          from x in Enumerable.Range(map.Origin.X, map.Width)
                          let cell = new GridCoordinate(x, y)
                          where simulation.Grid.GetState(cell) == GridCellState.Available
                          select cell).ToArray();
            Assert.That(actual, Is.EquivalentTo(ExpectedBuildCells));
        }

        private static void PlaySanctuaryToVictory(BattleSceneController battle)
        {
            var simulation = battle.Simulation;
            var script = JsonUtility.FromJson<BossMissionScript>(
                File.ReadAllText("Docs/review/BALANCE.1/inputs/flame-experienced.commands.json"));
            Assert.That(battle.ChooseElement(new ChooseElementCommand(
                simulation.State.ElementProgression.PendingChoiceId, script.start)).Success, Is.True);
            for (var wave = 1; wave <= 8; wave++)
            {
                foreach (var cmd in script.commands.Where(c => c.wave == wave))
                    Assert.That(battle.PlaceTower(new TowerDefinitionId(cmd.type), new GridCoordinate(cmd.x, cmd.y)).Success, Is.True);
                Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                battle.FreezePresentationClock();
                battle.AdvanceFrame(0);
                for (var frame = 0; frame < 1300 && simulation.State.Phase == BattlePhase.Combat; frame++)
                {
                    if (script.TryCenter(simulation, out var center))
                    {
                        var ability = battle.GetComponent<AbilityController>();
                        Assert.That(ability.BeginPreview() && ability.SelectTarget(center) && ability.ConfirmPreview(), Is.True);
                        ability.DispatchIntent();
                        Assert.That(ability.LastCast?.Succeeded, Is.True);
                    }
                    battle.AdvanceFrame(StepSeconds);
                }
                if (wave == 8) break;
                Assert.That(simulation.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
                if (wave == 3)
                    Assert.That(battle.ChooseElement(new ChooseElementCommand(
                        simulation.State.ElementProgression.PendingChoiceId, script.after3)).Success, Is.True);
                if (wave == 6)
                    Assert.That(battle.ChooseElement(new ChooseElementCommand(
                        simulation.State.ElementProgression.PendingChoiceId, script.after6)).Success, Is.True);
                Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
            Assert.That(simulation.State.Phase, Is.EqualTo(BattlePhase.Victory));
        }
    }
}
