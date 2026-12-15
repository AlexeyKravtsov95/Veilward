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
    public sealed class ObservatoryHeartArmillaryPlayModeTests : HistoricalCampaignFixture
    {
        private const float StepSeconds = 1f / SimulationTiming.TicksPerSecond;
        private static readonly Vector3 RoadJoinCropCenter = new Vector3(4.5f, 0.72f, 3f);
        private const int RoadJoinCropWidth = 400;
        private const int RoadJoinCropHeight = 300;
        private static readonly GridCoordinate[] TerraceCells =
        {
            new GridCoordinate(-1, 0), new GridCoordinate(0, -1),
            new GridCoordinate(1, 0), new GridCoordinate(2, -1)
        };
        private static readonly GridCoordinate[] ExpectedBuildCells = TerraceCells.Concat(new[]
        {
            new GridCoordinate(-5, -1), new GridCoordinate(-4, -3), new GridCoordinate(-4, 0),
            new GridCoordinate(-2, -3), new GridCoordinate(4, -1),
            new GridCoordinate(4, 0), new GridCoordinate(-1, 2), new GridCoordinate(1, 2),
            new GridCoordinate(3, 2), new GridCoordinate(0, 4), new GridCoordinate(3, 4)
        }).ToArray();

        private string _profile;
        private WaveCheckpointStore _store;
        private UiLanguage _language;

        [SetUp]
        public void SetUp()
        {
            _language = UiStrings.Language;
            UiStrings.SetLanguage(UiLanguage.Russian);
            _profile = Path.Combine(Path.GetTempPath(), "veilward-observatory-heart-" + Guid.NewGuid().ToString("N"));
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
        public IEnumerator Observatory_MapToBattle_WaveFiveSwarmAtArmillaryAndLeakPulse()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_OBSERVATORY_HEART_CAPTURE_DIR");
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(output) && Environment.GetEnvironmentVariable("VEILWARD_OBSERVATORY_HEART_CAPTURE_PROFILES") == "1")
            {
                yield return CampaignMenuTestUi.AtGameViewSizes(aspect => RunObservatory(Path.Combine(output, aspect), captureClip: false));
                yield break;
            }
#endif
            yield return RunObservatory(output, captureClip: true);
        }

        private IEnumerator RunObservatory(string output, bool captureClip)
        {
            var progress = new CampaignProgressStore(_profile);
            Assert.That(progress.TryUnlockObservatory(), Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId, 3), Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId, 3), Is.True);
            Assert.That(new TutorialProgressStore(_profile).TryWrite(TutorialProgress.Skipped), Is.True);

            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Open();
            var view = CampaignMenuTestUi.View;
            view.Node(2).Button.onClick.Invoke();
            yield return null;
            Assert.That(view.Node(2).IsSelected, Is.True);
            Assert.That(view.MissionTitle.text, Is.EqualTo(UiStrings.Get("mission.observatory")));
            yield return CampaignMenuTestUi.Capture(output, "01-campaign-node3");

            view.StartButton.onClick.Invoke();
            yield return null;
            yield return null;

            var battle = ResumeBattle();
            AssertObservatoryArmillaryState(battle);

            var simulation = battle.Simulation;
            Assert.That(simulation.Path.Points, Is.EqualTo(new[]
            {
                new GridCoordinate(-6, -2), new GridCoordinate(3, -2), new GridCoordinate(3, 1),
                new GridCoordinate(-3, 1), new GridCoordinate(-3, 3), new GridCoordinate(5, 3)
            }));
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(14));
            Assert.That(simulation.State.Gold, Is.EqualTo(175));
            Assert.That(simulation.State.WaveCount, Is.EqualTo(6));
            Assert.That(WaveCheckpointJson.Deserialize(File.ReadAllText(_store.PrimaryPath)).scenarioContentId,
                Is.EqualTo(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId));
            AssertBuildMaskPreserved(simulation);

            Assert.That(battle.ChooseElement(new ChooseElementCommand(
                simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            battle.OpeningFoxBanner.Dismiss();
            yield return null;
            yield return CampaignMenuTestUi.Capture(output, "02-battle-preparation");
            yield return CampaignMenuTestUi.Capture(output, "02b-road-join-preparation",
                RoadJoinCropCenter, RoadJoinCropWidth, RoadJoinCropHeight);

            if (!string.IsNullOrEmpty(output))
            {
                Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                battle.enabled = false;
                battle.FreezePresentationClock();
                battle.AdvanceFrame(0);
                for (int tick = 1; tick <= 28; tick++)
                {
                    battle.AdvanceFrame(StepSeconds);
                    if (tick == 6 || tick == 16 || tick == 28)
                        yield return CampaignMenuTestUi.Capture(output, $"shade-{tick:00}");
                }
            }

            AssertRiftFollowsBattleClock(battle);

            // Два профиля. Расстановка по иллюстрации для сравнения и исходная слабая оборона для проверки прорыва.
            var config = Resources.FindObjectsOfTypeAll<BattleScenarioConfig>()
                .Single(c => c.ScenarioContentId == WaveCheckpointCompatibility.ObservatoryContentId);
            if (!string.IsNullOrEmpty(output))
            {
                yield return LoadFifthWave(battle, config, concept: true);
                battle = ResumeBattle();
                Assert.That(battle.Simulation.State.Towers.Count, Is.EqualTo(6));
                for (int tick = 1; tick <= 280; tick++)
                {
                    battle.AdvanceFrame(StepSeconds);
                    if (tick == 180 || tick == 280)
                        yield return CampaignMenuTestUi.Capture(output, $"lineup-{tick}");
                }
            }

            yield return LoadFifthWave(battle, config, concept: false);
            battle = ResumeBattle();
            simulation = battle.Simulation;
            if (!string.IsNullOrEmpty(output)) yield return CaptureWave(battle, output);
            var approach = simulation.Path.TotalLength - 1.05f;
            for (var tick = 0; tick < 2000 && !simulation.State.Enemies.Any(enemy =>
                     enemy.Definition.Id.Value == BattleScenarioConfig.SwarmId && enemy.DistanceAlongPath >= approach); tick++)
                battle.AdvanceFrame(StepSeconds);
            Assert.That(simulation.State.Enemies.Any(enemy =>
                enemy.Definition.Id.Value == BattleScenarioConfig.SwarmId && enemy.DistanceAlongPath >= approach), Is.True);
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(14));
            yield return CampaignMenuTestUi.Capture(output, "03-battle");
            yield return CampaignMenuTestUi.Capture(output, "04-road-join",
                RoadJoinCropCenter, RoadJoinCropWidth, RoadJoinCropHeight);

            var clip = captureClip ? Environment.GetEnvironmentVariable("VEILWARD_OBSERVATORY_HEART_CLIP_DIR") : null;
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

            // Проверяем затухание импульса (останавливаемся до возможного следующего прорыва или проверяем через сброс/затухание на пустом поле).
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
                // Если Рой продолжил прорываться плотной пачкой, продвигаем до завершения импульса после прохода пачки.
                for (var tick = 0; tick < 1200 && (simulation.State.Phase == BattlePhase.Combat || battle.SealHeart.IsLeakPulseActive); tick++)
                {
                    if (simulation.State.Phase == BattlePhase.Combat) battle.AdvanceFrame(StepSeconds);
                    else battle.SealHeart.Advance(StepSeconds);
                }
                decayed = !battle.SealHeart.IsLeakPulseActive;
            }
            Assert.That(decayed, Is.True, $"Leak pulse did not decay (hp={healthBeforeDecay}->{simulation.State.BaseHealth}).");
        }

        private IEnumerator LoadFifthWave(BattleSceneController battle, BattleScenarioConfig config, bool concept)
        {
            var towers = concept
                ? new[]
                {
                    ("flame", new GridCoordinate(-4, 0)), ("flame", new GridCoordinate(-1, 0)),
                    ("flame", new GridCoordinate(1, 0)), ("tide", new GridCoordinate(2, -1)),
                    ("tide", new GridCoordinate(-1, 2)), ("steam", new GridCoordinate(1, 2))
                }
                : new[]
                {
                    ("flame", new GridCoordinate(-1, 0)), ("stone", new GridCoordinate(1, 0)),
                    ("stone", new GridCoordinate(3, 2)), ("flame", new GridCoordinate(3, 4))
                };
            var waveFiveSlot = BuildWaveFiveCheckpoint(config, WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId,
                towers, concept ? "tide" : "stone");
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
            AssertObservatoryArmillaryState(battle);
            battle.OpeningFoxBanner.Dismiss();
            var simulation = battle.Simulation;
            Assert.That(simulation.State.WaveIndex, Is.EqualTo(4));
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(14));
            Assert.That(simulation.Waves[4].Groups.Single(g => g.Enemy.Id.Value == BattleScenarioConfig.SwarmId).Count, Is.EqualTo(18));

            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            battle.enabled = false;
            battle.FreezePresentationClock();
            battle.AdvanceFrame(0);
        }

        private static IEnumerator CaptureWave(BattleSceneController battle, string output)
        {
            var clip = Environment.GetEnvironmentVariable("VEILWARD_OBSERVATORY_SWARM_CLIP");
            var sim = battle.Simulation;
            for (var tick = 0; tick <= 300; tick++)
            {
                if (tick > 0) battle.AdvanceFrame(StepSeconds);
                if (tick == 6 || tick == 238 || tick == 285)
                    yield return CampaignMenuTestUi.Capture(output, $"wave-{tick:000}");
                if (tick == 170)
                {
                    Assert.That(sim.State.Enemies.Count(e => e.Definition.Id.Value == BattleScenarioConfig.SwarmId), Is.GreaterThan(5));
                    Assert.That(sim.State.Enemies.Any(e => e.Definition.Id.Value == "armored-shade"), Is.True);
                    yield return CampaignMenuTestUi.Capture(output, "wave-170");
#if UNITY_EDITOR
                    yield return MeasureFrame(output, battle.SealHeart.transform.parent.gameObject);
#endif
                }
                if (!string.IsNullOrEmpty(clip) && Path.GetFileName(output) == "16x10" && tick % 2 == 0)
                    yield return CampaignMenuTestUi.Capture(clip, $"frame-{tick / 2:000}");
            }
        }

#if UNITY_EDITOR
        private static IEnumerator MeasureFrame(string output, GameObject environment)
        {
            var textures = UnityEditor.EditorUtility.CollectDependencies(new Object[] { environment })
                .OfType<Texture2D>().Distinct().ToArray();
            var bytes = textures.Sum(t => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t));
            File.WriteAllLines(Path.Combine(output, "profile.txt"), new[]
            {
                $"{Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName}",
                $"{QualitySettings.names[QualitySettings.GetQualityLevel()]} {UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name}",
                $"Environment dependencies: {textures.Length} textures, {bytes} bytes"
            });
            for (int i = 0; i < 6; i++) yield return null;
            var rows = new string[31];
            rows[0] = "frame,batches,drawCalls,triangles,vertices";
            for (var i = 1; i < rows.Length; i++)
            {
                yield return new WaitForEndOfFrame();
                rows[i] = $"{i},{UnityEditor.UnityStats.batches},{UnityEditor.UnityStats.drawCalls}," +
                    $"{UnityEditor.UnityStats.triangles},{UnityEditor.UnityStats.vertices}";
            }
            File.WriteAllLines(Path.Combine(output, "render.csv"), rows);
        }
#endif

        [UnityTest]
        public IEnumerator Observatory_TouchBuildAndReselectEveryFoundation()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_OBSERVATORY_CELLS");
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(output))
            {
                yield return CampaignMenuTestUi.AtGameViewSizes(aspect => CheckCells(Path.Combine(output, aspect)));
                yield break;
            }
#endif
            yield return CheckCells(null);
        }

        private IEnumerator CheckCells(string output)
        {
            Assert.That(new CampaignProgressStore(_profile).TryUnlockObservatory(), Is.True);
            Assert.That(new TutorialProgressStore(_profile).TryWrite(TutorialProgress.Skipped), Is.True);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var config = Resources.FindObjectsOfTypeAll<BattleScenarioConfig>()
                .Single(c => c.ScenarioContentId == WaveCheckpointCompatibility.ObservatoryContentId);
            // Только для проверки ввода. Хватает на 15 башен в одном профиле без продажи и перемотки боя.
            var slot = BuildWaveFiveCheckpoint(config, WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId,
                Array.Empty<(string, GridCoordinate)>());
            slot.state.gold = 1500;
            Assert.That(_store.TrySave(slot, config.CreateSimulationForCheckpoint(slot).TryValidateCheckpoint,
                out var error), Is.True, error);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            var battle = ResumeBattle();
            battle.OpeningFoxBanner.Dismiss();
            yield return null;
            var input = battle.GetComponent<BattlePlacementController>();
            var camera = Camera.main;
            var state = battle.Simulation.State;
            AssertBuildMaskPreserved(battle.Simulation);
            using var touch = new SyntheticTouchscreen();
            int id = 1;
            foreach (var point in new[]
                     {
                         new Vector3(-6, 0, -2), new Vector3(3, 0, -2), new Vector3(3, 0, 1),
                         new Vector3(-3, 0, 1), new Vector3(-3, 0, 3), new Vector3(5, 0, 3),
                         new Vector3(-1.6f, 0, 0), new Vector3(.56f, 0, -1), new Vector3(2.56f, 0, -1),
                         new Vector3(1f, 0, .56f), new Vector3(0, 0, -1.56f)
                     })
            {
                var ground = new Vector3(point.x, BuildCellOverlay.MarkY, point.z);
                yield return touch.Tap(battle, camera.WorldToScreenPoint(ground), id++);
                Assert.That(input.HasSelection, Is.False, point.ToString());
            }

            var rows = new System.Collections.Generic.List<string>
                { "cellX,cellZ,screenX,screenY,selectedX,selectedZ,rootX,rootY,rootZ,towerId,reselectedId" };
            yield return CampaignMenuTestUi.Capture(output, "terrace-empty");
            // Сначала застраиваем террасу, чтобы сравнить одинаковые точки на всех трёх кадрах.
            foreach (var cell in ExpectedBuildCells)
            {
                var point = new Vector3(cell.X, BuildCellOverlay.MarkY, cell.Y);
                var screen = camera.WorldToScreenPoint(point);
                yield return touch.Tap(battle, screen, id++);
                Assert.That(input.HasSelection, Is.True, $"{cell} at {screen}");
                var selected = input.SelectedCell;
                Assert.That(selected, Is.EqualTo(cell));
                input.SelectTowerType(new TowerDefinitionId("flame"));
                input.ConfirmSelection();
                yield return null;
                var tower = state.Towers.Single(t => t.Coordinate == cell);
                var root = battle.transform.Find($"Tower {tower.Id.Value}").position;
                Assert.That(root, Is.EqualTo(new Vector3(cell.X, BattleSceneController.TowerRootY, cell.Y)));
                yield return touch.Tap(battle, screen, id++);
                Assert.That(input.SelectedTowerId, Is.EqualTo(tower.Id), $"{cell} at {screen}");
                Assert.That(input.SelectedCell, Is.EqualTo(cell));
                rows.Add(FormattableString.Invariant(
                    $"{cell.X},{cell.Y},{screen.x:F2},{screen.y:F2},{selected.X},{selected.Y},{root.x},{root.y},{root.z},{tower.Id.Value},{input.SelectedTowerId.Value.Value}"));
                input.CancelSelection();
                yield return null;
                if (state.Towers.Count == TerraceCells.Length)
                {
                    Assert.That(state.Towers.Select(t => t.Coordinate), Is.EquivalentTo(TerraceCells));
                    yield return CampaignMenuTestUi.Capture(output, "terrace-four");
                }
            }
            Assert.That(state.Towers.Count, Is.EqualTo(ExpectedBuildCells.Length));
            yield return CampaignMenuTestUi.Capture(output, "all-cells");
            if (!string.IsNullOrEmpty(output)) File.WriteAllLines(Path.Combine(output, "cells.csv"), rows);
        }

        [UnityTest]
        public IEnumerator Observatory_NeighborCellsAroundApproachAcceptTowers()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_OBSERVATORY_HEART_CAPTURE_DIR");
            Assert.That(new CampaignProgressStore(_profile).TryUnlockObservatory(), Is.True);
            Assert.That(new TutorialProgressStore(_profile).TryWrite(TutorialProgress.Skipped), Is.True);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Start(2);
            yield return null;
            yield return null;

            var battle = ResumeBattle();
            AssertObservatoryArmillaryState(battle);
            AssertBuildMaskPreserved(battle.Simulation);

            Assert.That(battle.ChooseElement(new ChooseElementCommand(
                battle.Simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            battle.OpeningFoxBanner.Dismiss();
            yield return null;

            foreach (var cell in new[] { new GridCoordinate(3, 2), new GridCoordinate(3, 4) })
                Assert.That(battle.PlaceTower(new TowerDefinitionId("flame"), cell).Success, Is.True, cell.ToString());
            yield return null;
            Assert.That(battle.Simulation.State.Towers.Count, Is.EqualTo(2));
            foreach (var tower in battle.Simulation.State.Towers)
                Assert.That(battle.transform.Find($"Tower {tower.Id.Value}").position,
                    Is.EqualTo(battle.GetCellCenter(tower.Coordinate)));
            yield return CampaignMenuTestUi.Capture(output, "06-neighbor-towers");
        }

        [UnityTest]
        public IEnumerator BridgeVictory_NextMissionOpensObservatoryWithArmillary()
        {
            Assert.That(new CampaignProgressStore(_profile).TryUnlockBridge(), Is.True);
            Assert.That(new TutorialProgressStore(_profile).TryWrite(TutorialProgress.Skipped), Is.True);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Start(1);
            yield return null;
            yield return null;

            var bridge = ResumeBattle();
            Assert.That(bridge.SealHeart.transform.Find("Bridge Altar").gameObject.activeInHierarchy, Is.True);
            Assert.That(bridge.SealHeart.transform.Find("Observatory Armillary"), Is.Null);
            PlayBridgeWithGaleToVictory(bridge);
            yield return null;
            yield return null;

            var nextButton = Resources.FindObjectsOfTypeAll<Button>()
                .Single(b => b.gameObject.scene.IsValid() && b.name == "Next Mission Button");
            Assert.That(nextButton.gameObject.activeInHierarchy, Is.True);
            nextButton.onClick.Invoke();
            yield return null;
            yield return null;

            var observatory = ResumeBattle();
            AssertObservatoryArmillaryState(observatory);
            Assert.That(observatory.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(observatory.Simulation.State.WaveIndex, Is.Zero);
            Assert.That(observatory.Simulation.State.WaveCount, Is.EqualTo(6));
            Assert.That(observatory.Simulation.State.BaseHealth, Is.EqualTo(14));
            Assert.That(observatory.Simulation.State.Gold, Is.EqualTo(175));
            Assert.That(observatory.Simulation.State.ElementProgression.PendingChoiceId, Is.EqualTo("start-resonance"));
            Assert.That(WaveCheckpointJson.Deserialize(File.ReadAllText(_store.PrimaryPath)).scenarioContentId,
                Is.EqualTo(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId));
            Assert.That(observatory.Simulation.Waves[4].Groups.Single(g => g.Enemy.Id.Value == BattleScenarioConfig.SwarmId).Count,
                Is.EqualTo(18));
        }

        [UnityTest]
        public IEnumerator Observatory_ContinueFromV2AndV3Slots_PreservesOriginalRulesAndArmillary()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_OBSERVATORY_HEART_CAPTURE_DIR");
            Assert.That(new TutorialProgressStore(_profile).TryWrite(TutorialProgress.Skipped), Is.True);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;

            var config = Resources.FindObjectsOfTypeAll<BattleScenarioConfig>()
                .Single(c => c.ScenarioContentId == WaveCheckpointCompatibility.ObservatoryContentId);

            // 1. Слот observatory-v2 перед пятой волной (исходные правила: 12 Теней + 4 бронированные Тени, без Роя).
            var v2Slot = BuildWaveFiveCheckpoint(config, WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId,
                new[]
                {
                    ("flame", new GridCoordinate(-1, 0)),
                    ("flame", new GridCoordinate(1, 0)),
                    ("stone", new GridCoordinate(3, 2))
                });
            Assert.That(_store.TrySave(v2Slot, config.CreateSimulationForCheckpoint(v2Slot).TryValidateCheckpoint,
                out var error), Is.True, error);
            var v2Bytes = File.ReadAllBytes(_store.PrimaryPath);

            var menu = Object.FindFirstObjectByType<MainMenuController>();
            menu.RefreshCheckpointStatus();
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;

            var battle = ResumeBattle();
            AssertObservatoryArmillaryState(battle);
            Assert.That(battle.SealHeart.IsLeakPulseActive, Is.False);
            Assert.That(battle.Simulation.State.WaveIndex, Is.EqualTo(4));
            Assert.That(battle.Simulation.State.BaseHealth, Is.EqualTo(14));
            Assert.That(battle.Simulation.State.Towers.Count, Is.EqualTo(3));
            Assert.That(battle.Simulation.Waves[4].Groups.Select(g => (g.Enemy.Id.Value, g.Count)),
                Is.EquivalentTo(new[] { ("shade", 12), ("armored-shade", 4) }));
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(v2Bytes));
            battle.OpeningFoxBanner.Dismiss();
            yield return CampaignMenuTestUi.Capture(output, "07-continue-v2");

            // 2. Существующий слот observatory-v3 перед пятой волной (18 духов Роя по 44 ОЗ + 4 бронированные Тени).
            battle.ReturnToMenu();
            yield return null;
            yield return null;
            var v3Bytes = File.ReadAllBytes("Docs/review/ANDROID-PRERELEASE-318/replay/observatory-v3-w5-preparation.json");
            File.WriteAllBytes(_store.PrimaryPath, v3Bytes);
            menu = Object.FindFirstObjectByType<MainMenuController>();
            menu.RefreshCheckpointStatus();
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;

            battle = ResumeBattle();
            AssertObservatoryArmillaryState(battle);
            Assert.That(battle.SealHeart.IsLeakPulseActive, Is.False);
            Assert.That(battle.Simulation.State.WaveIndex, Is.EqualTo(4));
            Assert.That(battle.Simulation.State.BaseHealth, Is.EqualTo(14));
            Assert.That(battle.Simulation.State.Gold, Is.EqualTo(111));
            Assert.That(battle.Simulation.State.Towers.Count, Is.EqualTo(7));
            var swarmGroup = battle.Simulation.Waves[4].Groups.Single(g => g.Enemy.Id.Value == BattleScenarioConfig.SwarmId);
            Assert.That((swarmGroup.Count, swarmGroup.Enemy.MaxHealth), Is.EqualTo((18, 44)));
            Assert.That(battle.Simulation.Waves[4].Groups.Single(g => g.Enemy.Id.Value == "armored-shade").Count, Is.EqualTo(4));
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(v3Bytes));
            battle.OpeningFoxBanner.Dismiss();
            yield return CampaignMenuTestUi.Capture(output, "08-continue-v3");
        }

        [UnityTest]
        public IEnumerator OtherMissions_DoNotInheritObservatoryArmillary()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_OBSERVATORY_HEART_CAPTURE_DIR");
            var progress = new CampaignProgressStore(_profile);
            Assert.That(progress.TryUnlockObservatory(), Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId, 3), Is.True);
            Assert.That(new TutorialProgressStore(_profile).TryWrite(TutorialProgress.Skipped), Is.True);

            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Start(0);
            yield return null;
            yield return null;
            var sanctuary = ResumeBattle();
            Assert.That(sanctuary.SealHeart.transform.Find("Sanctuary Temple").gameObject.activeInHierarchy, Is.True);
            Assert.That(sanctuary.SealHeart.transform.Find("Observatory Armillary"), Is.Null);
            Assert.That(sanctuary.ChooseElement(new ChooseElementCommand(
                sanctuary.Simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            sanctuary.OpeningFoxBanner.Dismiss();
            yield return null;
            yield return CampaignMenuTestUi.Capture(output, "09-sanctuary-control");

            sanctuary.ReturnToMenu();
            yield return null;
            yield return null;
            CampaignMenuTestUi.Start(1);
            yield return null;
            yield return null;
            var bridge = ResumeBattle();
            Assert.That(bridge.SealHeart.transform.Find("Bridge Altar").gameObject.activeInHierarchy, Is.True);
            Assert.That(bridge.SealHeart.transform.Find("Observatory Armillary"), Is.Null);
            Assert.That(bridge.ChooseElement(new ChooseElementCommand(
                bridge.Simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            bridge.OpeningFoxBanner.Dismiss();
            yield return null;
            yield return CampaignMenuTestUi.Capture(output, "10-bridge-control");

            bridge.ReturnToMenu();
            yield return null;
            yield return null;
            CampaignMenuTestUi.Start(3);
            yield return null;
            yield return null;
            var windGarden = ResumeBattle();
            Assert.That(windGarden.SealHeart.transform.Find("Observatory Armillary"), Is.Null);
            Assert.That(windGarden.SealHeart.transform.Find("Bridge Altar"), Is.Null);
            Assert.That(windGarden.SealHeart.transform.Find("Sanctuary Temple"), Is.Null);
            Assert.That(windGarden.SealHeart.transform.Find("Wind Garden Mill").gameObject.activeInHierarchy, Is.True);
            Assert.That(windGarden.ChooseElement(new ChooseElementCommand(
                windGarden.Simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            windGarden.OpeningFoxBanner.Dismiss();
            yield return null;
            yield return CampaignMenuTestUi.Capture(output, "11-wind-garden-control");
        }

        private static WaveCheckpointEnvelope BuildWaveFiveCheckpoint(BattleScenarioConfig config, string contentId,
            (string Tower, GridCoordinate Cell)[] towers, string second = "stone")
        {
            var sim = config.CreateSessionSimulation(contentId);
            var cp = sim.ExportCheckpoint();
            cp.waveIndex = 4;
            cp.baseHealth = 14;
            cp.gold = 450;
            cp.elementProgression = new ElementProgressionCheckpoint
            {
                rulesId = "wave-unlocks-v1",
                startResonanceId = "flame",
                unlockedElementIds = new[] { "flame", second },
                choicesEarned = 1,
                choicesSpent = 1,
                spentChoices = new[] { new SpentElementChoiceCheckpoint { choiceId = "after-wave-3", elementId = second } },
                pendingChoiceId = "none"
            };
            sim.RestoreCheckpoint(cp);
            foreach (var (tower, cell) in towers)
                Assert.That(sim.PlaceTower(new PlaceTowerCommand(new TowerDefinitionId(tower), cell)).Success, Is.True,
                    $"{tower} at {cell}");
            return new WaveCheckpointEnvelope
            {
                schemaVersion = WaveCheckpointStore.CurrentSchemaVersion,
                scenarioContentId = contentId,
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

        private static void AssertRiftFollowsBattleClock(BattleSceneController battle)
        {
            var veil = battle.SpawnPortal.BillboardTransform.Find("Portal Veil").GetComponent<SpriteRenderer>();
            Assert.That(veil.sharedMaterial.shader.name, Is.EqualTo("Veilward/ObservatoryRift"));
            var block = new MaterialPropertyBlock();
            Vector4 Flow()
            {
                veil.GetPropertyBlock(block);
                return block.GetVector("_RiftFlow");
            }

            var pause = battle.GetComponent<BattlePauseController>();
            var before = Flow();
            pause.Pause();
            battle.AdvanceFrame(.1f);
            Assert.That(Flow(), Is.EqualTo(before));
            Assert.That(pause.Resume(), Is.True);
            battle.AdvanceFrame(0);
            battle.AdvanceFrame(StepSeconds);
            Assert.That(Flow().x, Is.Not.EqualTo(before.x));
        }

        private static void AssertObservatoryArmillaryState(BattleSceneController battle)
        {
            var heart = battle.SealHeart.transform;
            Assert.That(heart.position, Is.EqualTo(new Vector3(5, 0, 3)));
            Assert.That(heart.Find("Observatory Armillary").gameObject.activeInHierarchy, Is.True);
            Assert.That(heart.Find("Observatory Armillary").GetComponent<SpriteRenderer>().sprite.name,
                Is.EqualTo("ObservatoryRotunda"));
            Assert.That(heart.Find("Observatory Armillary Front"), Is.Null);
            Assert.That(heart.Find("Observatory Armillary Crown"), Is.Null);
            Assert.That(heart.Find("Observatory Contact Shadow").gameObject.activeInHierarchy, Is.True);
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

        private static void PlayBridgeWithGaleToVictory(BattleSceneController battle)
        {
            var placements = new[]
            {
                (1, "gale", 2, 1), (1, "gale", 4, 1), (2, "gale", 3, -1), (3, "gale", 5, 1),
                (4, "stone", -2, -1), (5, "stone", 4, 3)
            };
            var sim = battle.Simulation;
            Assert.That(battle.ChooseElement(new ChooseElementCommand(
                sim.State.ElementProgression.PendingChoiceId, "gale")).Success, Is.True);
            battle.OpeningFoxBanner.Dismiss();
            for (var wave = 1; wave <= 6; wave++)
            {
                foreach (var p in placements.Where(x => x.Item1 == wave))
                    Assert.That(battle.PlaceTower(new TowerDefinitionId(p.Item2), new GridCoordinate(p.Item3, p.Item4)).Success, Is.True);
                Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                battle.FreezePresentationClock();
                battle.AdvanceFrame(0);
                var cast = false;
                for (var frame = 0; frame < 1300 && sim.State.Phase == BattlePhase.Combat; frame++)
                {
                    if (wave == 6 && !cast)
                    {
                        var warden = sim.State.Enemies.FirstOrDefault(e => e.Definition.Id.Value == "rift-warden");
                        if (warden != null && warden.DistanceAlongPath >= 10.4f)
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
                        sim.State.ElementProgression.PendingChoiceId, "stone")).Success, Is.True);
                Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
            Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.Victory));
        }
    }
}
