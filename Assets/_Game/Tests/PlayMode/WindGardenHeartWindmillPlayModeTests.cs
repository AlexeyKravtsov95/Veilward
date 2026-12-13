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
    public sealed class WindGardenHeartWindmillPlayModeTests : HistoricalCampaignFixture
    {
        private const float StepSeconds = 1f / SimulationTiming.TicksPerSecond;
        private static readonly Vector3 RoadJoinCropCenter = new Vector3(1.40f, 0.78f, 2f);
        private const int RoadJoinCropWidth = 400;
        private const int RoadJoinCropHeight = 300;
        private static readonly GridCoordinate[] ExpectedBuildCells =
        {
            new GridCoordinate(-5, 0), new GridCoordinate(-5, -2),
            new GridCoordinate(-3, 0), new GridCoordinate(-3, -2),
            new GridCoordinate(-1, 0), new GridCoordinate(-1, -2),
            new GridCoordinate(1, -2), new GridCoordinate(2, 0),
            new GridCoordinate(3, 0), new GridCoordinate(4, 0),
            new GridCoordinate(4, 1), new GridCoordinate(3, 1),
            new GridCoordinate(3, 3), new GridCoordinate(5, 3),
            new GridCoordinate(0, 1)
        };

        private string _profile;
        private WaveCheckpointStore _store;
        private UiLanguage _language;

        [SetUp]
        public void SetUp()
        {
            _language = UiStrings.Language;
            UiStrings.SetLanguage(UiLanguage.Russian);
            _profile = Path.Combine(Path.GetTempPath(), "veilward-wind-garden-heart-" + Guid.NewGuid().ToString("N"));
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
        public IEnumerator WindGarden_MapToBattle_WaveFiveAtWindmillAndLeakPulse()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_WIND_GARDEN_HEART_CAPTURE_DIR");
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(output) && Environment.GetEnvironmentVariable("VEILWARD_WIND_GARDEN_HEART_CAPTURE_PROFILES") == "1")
            {
                yield return CampaignMenuTestUi.AtGameViewSizes(aspect => RunWindGarden(Path.Combine(output, aspect), captureClip: false));
                yield break;
            }
#endif
            yield return RunWindGarden(output, captureClip: true);
        }

        private IEnumerator RunWindGarden(string output, bool captureClip)
        {
            var progress = new CampaignProgressStore(_profile);
            Assert.That(progress.TryUnlockObservatory(), Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId, 3), Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId, 3), Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId, 3), Is.True);
            Assert.That(new TutorialProgressStore(_profile).TryWrite(TutorialProgress.Skipped), Is.True);

            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Open();
            var view = CampaignMenuTestUi.View;
            view.Node(3).Button.onClick.Invoke();
            yield return null;
            Assert.That(view.Node(3).IsSelected, Is.True);
            Assert.That(view.MissionTitle.text, Is.EqualTo(UiStrings.Get("mission.wind_garden")));
            yield return CampaignMenuTestUi.Capture(output, "01-campaign-node4");

            view.StartButton.onClick.Invoke();
            yield return null;
            yield return null;

            var battle = ResumeBattle();
            AssertWindGardenMillState(battle);

            var simulation = battle.Simulation;
            Assert.That(simulation.Path.Points, Is.EqualTo(new[]
            {
                new GridCoordinate(-6, -1), new GridCoordinate(5, -1),
                new GridCoordinate(5, 2), new GridCoordinate(1, 2)
            }));
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(14));
            Assert.That(simulation.State.Gold, Is.EqualTo(245));
            Assert.That(simulation.State.WaveCount, Is.EqualTo(6));
            Assert.That(WaveCheckpointJson.Deserialize(File.ReadAllText(_store.PrimaryPath)).scenarioContentId,
                Is.EqualTo(WaveCheckpointCompatibility.WindGardenContentId));
            AssertBuildMaskPreserved(simulation);

            Assert.That(battle.ChooseElement(new ChooseElementCommand(
                simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            battle.OpeningFoxBanner.Dismiss();
            yield return null;
            yield return CampaignMenuTestUi.Capture(output, "02-battle-preparation");
            yield return CampaignMenuTestUi.Capture(output, "02b-road-join-preparation",
                RoadJoinCropCenter, RoadJoinCropWidth, RoadJoinCropHeight);

            // Пропускаем первую Тень волны 1 без башен точно на порог раскрытой арки (x ≈ 1.68, z = 2.0),
            // чтобы на штатной камере было видно, как дорога ведёт врага внутрь проёма к Сердцу.
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            battle.enabled = false;
            battle.FreezePresentationClock();
            battle.AdvanceFrame(0);
            var thresholdTarget = simulation.Path.TotalLength - 0.68f;
            for (var tick = 0; tick < 2000 && !simulation.State.Enemies.Any(e => e.DistanceAlongPath >= thresholdTarget); tick++)
                battle.AdvanceFrame(StepSeconds);
            Assert.That(simulation.State.Enemies.Any(e => e.DistanceAlongPath >= thresholdTarget), Is.True);
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(14));
            yield return CampaignMenuTestUi.Capture(output, "02c-first-shade-threshold",
                RoadJoinCropCenter, RoadJoinCropWidth, RoadJoinCropHeight);
            battle.enabled = true;

            // Восстанавливаем валидную подготовку пятой волны wind-garden-v1 с башнями рядом с финишем ((0,1), (3,1), (3,3)),
            // чтобы плотная волна подошла справа к порогу мельницы, а прорыв вызвал реальный импульс Сердца.
            var config = Resources.FindObjectsOfTypeAll<BattleScenarioConfig>()
                .Single(c => c.ScenarioContentId == WaveCheckpointCompatibility.WindGardenContentId);
            var waveFiveSlot = BuildWaveFiveCheckpoint(config, new[]
            {
                ("flame", new GridCoordinate(-1, 0)),
                ("flame", new GridCoordinate(0, 1)),
                ("tide", new GridCoordinate(3, 1)),
                ("flame", new GridCoordinate(3, 3))
            });
            Assert.That(_store.TrySave(waveFiveSlot, config.CreateSimulationForCheckpoint(waveFiveSlot).TryValidateCheckpoint,
                out var error), Is.True, error);

            battle.ReturnToMenu();
            yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;

            battle = ResumeBattle();
            AssertWindGardenMillState(battle);
            battle.OpeningFoxBanner.Dismiss();
            simulation = battle.Simulation;
            Assert.That(simulation.State.WaveIndex, Is.EqualTo(4));
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(14));
            Assert.That(simulation.Waves[4].Groups.Select(g => (g.Enemy.Id.Value, g.Count)),
                Is.EquivalentTo(new[] { ("shade", 11), ("armored-shade", 4) }));

            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            battle.enabled = false;
            battle.FreezePresentationClock();
            battle.AdvanceFrame(0);
            var approach = simulation.Path.TotalLength - 1.15f;
            for (var tick = 0; tick < 2000 && !simulation.State.Enemies.Any(enemy => enemy.DistanceAlongPath >= approach); tick++)
                battle.AdvanceFrame(StepSeconds);
            Assert.That(simulation.State.Enemies.Any(enemy => enemy.DistanceAlongPath >= approach), Is.True);
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(14));
            yield return CampaignMenuTestUi.Capture(output, "03-battle");
            yield return CampaignMenuTestUi.Capture(output, "04-road-join",
                RoadJoinCropCenter, RoadJoinCropWidth, RoadJoinCropHeight);

            var clip = captureClip ? Environment.GetEnvironmentVariable("VEILWARD_WIND_GARDEN_HEART_CLIP_DIR") : null;
            var frame = 0;
            for (var tick = 0; tick < 1800 && simulation.State.BaseHealth == 14; tick++)
            {
                if (!string.IsNullOrEmpty(clip) && tick % 2 == 0)
                    yield return CampaignMenuTestUi.Capture(clip, $"frame-{frame++:000}");
                battle.AdvanceFrame(StepSeconds);
            }
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(13));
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

            var pulseCountBeforeDecay = battle.SealHeart.LeakPulseCount;
            var healthBeforeDecay = simulation.State.BaseHealth;
            var decayed = false;
            for (var tick = 0; tick < 25; tick++)
            {
                battle.AdvanceFrame(StepSeconds);
                if (!battle.SealHeart.IsLeakPulseActive)
                {
                    decayed = true;
                    break;
                }
            }
            if (!decayed && battle.SealHeart.LeakPulseCount > pulseCountBeforeDecay)
            {
                for (var tick = 0; tick < 1200 && (simulation.State.Phase == BattlePhase.Combat || battle.SealHeart.IsLeakPulseActive); tick++)
                {
                    if (simulation.State.Phase == BattlePhase.Combat) battle.AdvanceFrame(StepSeconds);
                    else battle.SealHeart.Advance(StepSeconds);
                }
                decayed = !battle.SealHeart.IsLeakPulseActive;
            }
            Assert.That(decayed, Is.True, $"Leak pulse did not decay (hp={healthBeforeDecay}->{simulation.State.BaseHealth}).");
        }

        [UnityTest]
        public IEnumerator WindGarden_NeighborCellsAroundApproachAcceptTowers()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_WIND_GARDEN_HEART_CAPTURE_DIR");
            var progress = new CampaignProgressStore(_profile);
            Assert.That(progress.TryUnlockObservatory(), Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId, 3), Is.True);
            Assert.That(new TutorialProgressStore(_profile).TryWrite(TutorialProgress.Skipped), Is.True);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Start(3);
            yield return null;
            yield return null;

            var battle = ResumeBattle();
            AssertWindGardenMillState(battle);
            AssertBuildMaskPreserved(battle.Simulation);

            Assert.That(battle.ChooseElement(new ChooseElementCommand(
                battle.Simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            battle.OpeningFoxBanner.Dismiss();
            yield return null;

            foreach (var cell in new[] { new GridCoordinate(0, 1), new GridCoordinate(3, 1), new GridCoordinate(3, 3) })
                Assert.That(battle.PlaceTower(new TowerDefinitionId("flame"), cell).Success, Is.True, cell.ToString());
            yield return null;
            Assert.That(battle.Simulation.State.Towers.Count, Is.EqualTo(3));
            foreach (var tower in battle.Simulation.State.Towers)
                Assert.That(battle.transform.Find($"Tower {tower.Id.Value}").position,
                    Is.EqualTo(battle.GetCellCenter(tower.Coordinate)));
            yield return CampaignMenuTestUi.Capture(output, "06-neighbor-towers");
        }

        [UnityTest]
        public IEnumerator ObservatoryVictory_NextMissionOpensWindGardenWithMill()
        {
            Assert.That(new CampaignProgressStore(_profile).TryUnlockObservatory(), Is.True);
            Assert.That(new TutorialProgressStore(_profile).TryWrite(TutorialProgress.Skipped), Is.True);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Start(2);
            yield return null;
            yield return null;

            var observatory = ResumeBattle();
            Assert.That(observatory.SealHeart.transform.Find("Observatory Armillary").gameObject.activeInHierarchy, Is.True);
            Assert.That(observatory.SealHeart.transform.Find("Wind Garden Mill"), Is.Null);
            PlayObservatoryToVictory(observatory);
            yield return null;
            yield return null;

            var nextButton = Resources.FindObjectsOfTypeAll<Button>()
                .Single(b => b.gameObject.scene.IsValid() && b.name == "Next Mission Button");
            Assert.That(nextButton.gameObject.activeInHierarchy, Is.True);
            nextButton.onClick.Invoke();
            yield return null;
            yield return null;

            var windGarden = ResumeBattle();
            AssertWindGardenMillState(windGarden);
            Assert.That(windGarden.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(windGarden.Simulation.State.WaveIndex, Is.Zero);
            Assert.That(windGarden.Simulation.State.WaveCount, Is.EqualTo(6));
            Assert.That(windGarden.Simulation.State.BaseHealth, Is.EqualTo(14));
            Assert.That(windGarden.Simulation.State.Gold, Is.EqualTo(245));
            Assert.That(windGarden.Simulation.State.ElementProgression.PendingChoiceId, Is.EqualTo("start-resonance"));
            Assert.That(WaveCheckpointJson.Deserialize(File.ReadAllText(_store.PrimaryPath)).scenarioContentId,
                Is.EqualTo(WaveCheckpointCompatibility.WindGardenContentId));
            AssertBuildMaskPreserved(windGarden.Simulation);
        }

        [UnityTest]
        public IEnumerator WindGarden_ContinueFromExistingV1Slot_PreservesOriginalRulesAndMill()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_WIND_GARDEN_HEART_CAPTURE_DIR");
            Assert.That(new TutorialProgressStore(_profile).TryWrite(TutorialProgress.Skipped), Is.True);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;

            var config = Resources.FindObjectsOfTypeAll<BattleScenarioConfig>()
                .Single(c => c.ScenarioContentId == WaveCheckpointCompatibility.WindGardenContentId);
            var existingSlot = BuildWaveFiveCheckpoint(config, new[]
            {
                ("flame", new GridCoordinate(4, 0)),
                ("flame", new GridCoordinate(4, 1)),
                ("flame", new GridCoordinate(3, 1)),
                ("tide", new GridCoordinate(3, 0)),
                ("steam", new GridCoordinate(3, 3)),
                ("flame", new GridCoordinate(0, 1))
            });
            Assert.That(_store.TrySave(existingSlot, config.CreateSimulationForCheckpoint(existingSlot).TryValidateCheckpoint,
                out var error), Is.True, error);
            var expectedBytes = File.ReadAllBytes(_store.PrimaryPath);

            var menu = Object.FindFirstObjectByType<MainMenuController>();
            menu.RefreshCheckpointStatus();
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;

            var battle = ResumeBattle();
            AssertWindGardenMillState(battle);
            Assert.That(battle.SealHeart.IsLeakPulseActive, Is.False);
            Assert.That(battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(battle.Simulation.State.WaveIndex, Is.EqualTo(4));
            Assert.That(battle.Simulation.State.BaseHealth, Is.EqualTo(14));
            Assert.That(battle.Simulation.State.Gold, Is.EqualTo(existingSlot.state.gold));
            Assert.That(battle.Simulation.State.Towers.Count, Is.EqualTo(6));
            Assert.That(battle.Simulation.Waves[4].Groups.Select(g => (g.Enemy.Id.Value, g.Count)),
                Is.EquivalentTo(new[] { ("shade", 11), ("armored-shade", 4) }));
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(expectedBytes));
            battle.OpeningFoxBanner.Dismiss();
            yield return CampaignMenuTestUi.Capture(output, "07-continue-v1");
        }

        [UnityTest]
        public IEnumerator OtherMissions_DoNotInheritWindGardenMill()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_WIND_GARDEN_HEART_CAPTURE_DIR");
            var progress = new CampaignProgressStore(_profile);
            Assert.That(progress.TryUnlockObservatory(), Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId, 3), Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.WindGardenContentId, 3), Is.True);
            Assert.That(new TutorialProgressStore(_profile).TryWrite(TutorialProgress.Skipped), Is.True);

            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Start(0);
            yield return null;
            yield return null;
            var sanctuary = ResumeBattle();
            Assert.That(sanctuary.SealHeart.transform.Find("Sanctuary Temple").gameObject.activeInHierarchy, Is.True);
            Assert.That(sanctuary.SealHeart.transform.Find("Wind Garden Mill"), Is.Null);
            Assert.That(sanctuary.ChooseElement(new ChooseElementCommand(
                sanctuary.Simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            sanctuary.OpeningFoxBanner.Dismiss();
            yield return null;
            yield return CampaignMenuTestUi.Capture(output, "08-sanctuary-control");

            sanctuary.ReturnToMenu();
            yield return null;
            yield return null;
            CampaignMenuTestUi.Start(1);
            yield return null;
            yield return null;
            var bridge = ResumeBattle();
            Assert.That(bridge.SealHeart.transform.Find("Bridge Altar").gameObject.activeInHierarchy, Is.True);
            Assert.That(bridge.SealHeart.transform.Find("Wind Garden Mill"), Is.Null);
            Assert.That(bridge.ChooseElement(new ChooseElementCommand(
                bridge.Simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            bridge.OpeningFoxBanner.Dismiss();
            yield return null;
            yield return CampaignMenuTestUi.Capture(output, "09-bridge-control");

            bridge.ReturnToMenu();
            yield return null;
            yield return null;
            CampaignMenuTestUi.Start(2);
            yield return null;
            yield return null;
            var observatory = ResumeBattle();
            Assert.That(observatory.SealHeart.transform.Find("Observatory Armillary").gameObject.activeInHierarchy, Is.True);
            Assert.That(observatory.SealHeart.transform.Find("Wind Garden Mill"), Is.Null);
            Assert.That(observatory.ChooseElement(new ChooseElementCommand(
                observatory.Simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            observatory.OpeningFoxBanner.Dismiss();
            yield return null;
            yield return CampaignMenuTestUi.Capture(output, "10-observatory-control");

            observatory.ReturnToMenu();
            yield return null;
            yield return null;
            CampaignMenuTestUi.Start(4);
            yield return null;
            yield return null;
            var mistTerraces = ResumeBattle();
            Assert.That(mistTerraces.SealHeart.transform.Find("Wind Garden Mill"), Is.Null);
            Assert.That(mistTerraces.SealHeart.transform.Find("Observatory Armillary"), Is.Null);
            Assert.That(mistTerraces.SealHeart.transform.Find("Bridge Altar"), Is.Null);
            Assert.That(mistTerraces.SealHeart.transform.Find("Sanctuary Temple"), Is.Null);
            Assert.That(mistTerraces.SealHeart.transform.Find("Sanctuary Stairs").gameObject.activeInHierarchy, Is.True);
            Assert.That(mistTerraces.ChooseElement(new ChooseElementCommand(
                mistTerraces.Simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            mistTerraces.OpeningFoxBanner.Dismiss();
            yield return null;
            yield return CampaignMenuTestUi.Capture(output, "11-mist-terraces-control");
        }

        private static WaveCheckpointEnvelope BuildWaveFiveCheckpoint(BattleScenarioConfig config,
            (string Tower, GridCoordinate Cell)[] towers)
        {
            var sim = config.CreateSessionSimulation(WaveCheckpointCompatibility.WindGardenContentId);
            var cp = sim.ExportCheckpoint();
            cp.waveIndex = 4;
            cp.baseHealth = 14;
            cp.gold = 640;
            cp.elementProgression = new ElementProgressionCheckpoint
            {
                rulesId = "wave-unlocks-v1",
                startResonanceId = "flame",
                unlockedElementIds = new[] { "flame", "tide" },
                choicesEarned = 1,
                choicesSpent = 1,
                spentChoices = new[] { new SpentElementChoiceCheckpoint { choiceId = "after-wave-3", elementId = "tide" } },
                pendingChoiceId = "none"
            };
            sim.RestoreCheckpoint(cp);
            foreach (var (tower, cell) in towers)
                Assert.That(sim.PlaceTower(new PlaceTowerCommand(new TowerDefinitionId(tower), cell)).Success, Is.True,
                    $"{tower} at {cell}");
            return new WaveCheckpointEnvelope
            {
                schemaVersion = WaveCheckpointStore.CurrentSchemaVersion,
                scenarioContentId = WaveCheckpointCompatibility.WindGardenContentId,
                state = sim.ExportCheckpoint()
            };
        }

        private static BattleSceneController ResumeBattle()
        {
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var pause = battle.GetComponent<BattlePauseController>();
            pause.OnApplicationFocus(true);
            if (pause.CanResume) pause.Resume();
            return battle;
        }

        private static void AssertWindGardenMillState(BattleSceneController battle)
        {
            var heart = battle.SealHeart.transform;
            Assert.That(heart.position, Is.EqualTo(new Vector3(1, 0, 2)));
            Assert.That(heart.Find("Wind Garden Mill").gameObject.activeInHierarchy, Is.True);
            Assert.That(heart.Find("Wind Garden Mill Crown").gameObject.activeInHierarchy, Is.True);
            Assert.That(heart.Find("Wind Garden Contact Shadow").gameObject.activeInHierarchy, Is.True);
            Assert.That(heart.Find("Observatory Armillary"), Is.Null);
            Assert.That(heart.Find("Bridge Altar"), Is.Null);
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

        private static void PlayObservatoryToVictory(BattleSceneController battle)
        {
            var placements = new[]
            {
                (1, "flame", -1, 0), (1, "flame", 2, -1), (2, "flame", 1, 0), (3, "flame", 0, -1),
                (4, "steam", -1, 2), (4, "tide", 1, 2), (5, "steam", 3, 2),
                (6, "flame", 4, 0), (6, "steam", 3, 4), (6, "flame", -4, 0)
            };
            var sim = battle.Simulation;
            Assert.That(battle.ChooseElement(new ChooseElementCommand(
                sim.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            battle.OpeningFoxBanner.Dismiss();
            for (var wave = 1; wave <= 6; wave++)
            {
                foreach (var p in placements.Where(x => x.Item1 == wave))
                    Assert.That(battle.PlaceTower(new TowerDefinitionId(p.Item2), new GridCoordinate(p.Item3, p.Item4)).Success, Is.True,
                        $"wave {wave}: {p}");
                Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                battle.FreezePresentationClock();
                battle.AdvanceFrame(0);
                var cast = false;
                for (var frame = 0; frame < 2000 && sim.State.Phase == BattlePhase.Combat; frame++)
                {
                    if (wave == 6 && !cast)
                    {
                        var warden = sim.State.Enemies.FirstOrDefault(e => e.Definition.Id.Value == "rift-warden");
                        if (warden != null && warden.DistanceAlongPath >= 14f)
                        {
                            var ability = battle.GetComponent<AbilityController>();
                            Assert.That(ability.BeginPreview() &&
                                        ability.SelectTarget(sim.Path.GetPosition(warden.DistanceAlongPath)) &&
                                        ability.ConfirmPreview(), Is.True);
                            ability.DispatchIntent();
                            Assert.That(ability.LastCast?.Succeeded, Is.True);
                            cast = true;
                        }
                    }
                    battle.AdvanceFrame(StepSeconds);
                }
                if (wave == 6) break;
                Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
                if (wave == 3)
                    Assert.That(battle.ChooseElement(new ChooseElementCommand(
                        sim.State.ElementProgression.PendingChoiceId, "tide")).Success, Is.True);
                Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
            Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.Victory));
        }
    }
}
