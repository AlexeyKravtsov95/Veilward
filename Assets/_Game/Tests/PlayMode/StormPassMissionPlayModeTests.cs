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
    public sealed class StormPassMissionPlayModeTests
    {
        private const string ContentId = WaveCheckpointCompatibility.StormPassContentId;
        private const string RestartRoot = "VEILWARD_STORM_RESTART_ROOT";
        private const float StepSeconds = 1f / SimulationTiming.TicksPerSecond;
        private static readonly GridCoordinate KeyCell = new GridCoordinate(-1, 0);

        // Команды выполняются по порядку. Пустой ID означает улучшение башни на этой площадке.
        private static readonly (int Wave, string Tower, int X, int Y)[] CentralUpgrade =
        {
            (1, "flame", -1, 0), (1, "flame", -5, 0),
            (2, null, -1, 0), (3, "flame", 4, -1),
            (4, "stone", -2, 0), (4, "stone", 1, -1),
            (5, null, -1, 0), (6, "flame", 5, 1)
        };

        private static readonly (int Wave, string Tower, int X, int Y)[] HeartIntercept =
        {
            (1, "gale", -5, 0), (1, "gale", -2, 0),
            (2, "gale", -1, 0), (3, "gale", 4, -1),
            (4, "stone", 1, 0), (4, "stone", 2, -1),
            (5, null, 1, 0), (6, null, -2, 0)
        };

        private string _temporaryRoot;
        private WaveCheckpointStore _store;
        private UiLanguage _previousLanguage;
        private float _previousTimeScale;
        private static BattleSceneController Battle => Object.FindFirstObjectByType<BattleSceneController>();
        private WaveCheckpointEnvelope Checkpoint => WaveCheckpointJson.Deserialize(File.ReadAllText(_store.PrimaryPath));
        private static string CaptureDirectory => Environment.GetEnvironmentVariable("VEILWARD_STORM_CAPTURE_DIR");

        [SetUp]
        public void SetUp()
        {
            _previousLanguage = UiStrings.Language;
            UiStrings.SetLanguage(UiLanguage.English);
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            _temporaryRoot = Path.Combine(Path.GetTempPath(), "veilward-storm-pass-" + Guid.NewGuid());
            UseProfile(_temporaryRoot);
            BattleSessionContext.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            UiStrings.SetLanguage(_previousLanguage);
            Time.timeScale = _previousTimeScale;
            BattleSessionContext.Clear();
            MainMenuController.CheckpointStoreFactory = null;
            if (Directory.Exists(_temporaryRoot)) Directory.Delete(_temporaryRoot, true);
        }

        [UnityTest]
        public IEnumerator SixWaves_TwoDeploymentsWithoutSeal([Values("central-upgrade", "heart-intercept")] string strategy)
        {
            yield return OpenFromMap();
            var central = strategy == "central-upgrade";
            var plan = central ? CentralUpgrade : HeartIntercept;
            var battle = Battle;
            var sim = battle.Simulation;
            battle.FreezePresentationClock();
            Choose(battle, central ? "flame" : "gale");
            battle.OpeningFoxBanner.Dismiss();
            Assert.That(sim.Waves.Take(3).SelectMany(w => w.Schedule).All(spawn => spawn.Enemy.Id.Value == "shade"), Is.True);
            foreach (var wave in sim.Waves.Skip(3))
                Assert.That(wave.Schedule.Select(spawn => spawn.Enemy.Id.Value), Does.Contain("armored-shade").And.Contain("flyer"));

            for (var wave = 1; wave <= 6; wave++)
            {
                if (central && wave == 1)
                {
                    var placement = battle.GetComponent<BattlePlacementController>();
                    Assert.That(placement.TrySelectCell(KeyCell), Is.True);
                    placement.SelectTowerType(new TowerDefinitionId("flame"));
                    yield return Capture("battle-preparation");
                    placement.ClearSelection();
                }
                var captureUpgrade = central && wave == 2;
                Deploy(battle, wave, plan, captureUpgrade);
                if (captureUpgrade)
                {
                    Assert.That(TowerAt(sim, KeyCell).Level, Is.EqualTo(2));
                    var samplingRange = TowerAt(sim, KeyCell).Definition.Range;
                    var center = sim.Grid.Map.GetCellCenter(KeyCell);
                    var coverage = 0f;
                    for (var distance = .025f; distance < sim.Path.TotalLength; distance += .05f)
                    {
                        var point = sim.Path.GetPosition(distance);
                        var offset = new Vector2(point.X - center.X, point.Y - center.Y);
                        if (offset.sqrMagnitude <= samplingRange * samplingRange) coverage += .05f;
                    }
                    Assert.That(coverage, Is.GreaterThan(sim.Path.TotalLength * .5f));
                    TestContext.WriteLine($"SP centre L2 covers {coverage:F2} / {sim.Path.TotalLength:F2} route units");
                    yield return Capture("battle-central-upgrade");
                    battle.GetComponent<BattlePlacementController>().ClearSelection();
                }
                if (wave == 6) SaveReplayCheckpoint(strategy);
                yield return CompleteWave(battle, strategy, captureMixed: central && wave == 6);
                if (wave == 3) Choose(battle, "stone");
                if (wave < 6) Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }

            const int stars = 3;
            Assert.That(sim.VictoryStars, Is.EqualTo(stars));
            Assert.That(sim.AbilityState.NextCastSequence, Is.EqualTo(1));
            Assert.That(new CampaignProgressStore(_store.RootDirectory).GetBestStars(ContentId), Is.EqualTo(stars));
            if (central) CompareWithoutCentralUpgrade();
            yield return Capture($"battle-{strategy}-victory");
            yield return null;
            if (central)
            {
                var next = FindButton("Next Mission Button");
                Assert.That(next.isActiveAndEnabled && next.interactable, Is.True);
                next.onClick.Invoke();
            }
            else
            {
                var victory = File.ReadAllBytes(_store.PrimaryPath);
                var retry = FindButton("Retry Battle Button");
                Assert.That(retry.isActiveAndEnabled && retry.interactable, Is.True);
                retry.onClick.Invoke();
                yield return WaitForBattle();
                AssertFresh();

                File.Delete(Path.Combine(_store.RootDirectory, "campaign-stars-v1-" + ContentId));
                File.WriteAllBytes(_store.BackupPath, victory);
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return null;
                CampaignMenuTestUi.Open();
                var map = CampaignMenuTestUi.View;
                map.NextPageButton.onClick.Invoke();
                Assert.That(map.Node(7).IsLocked, Is.False);
                Assert.That(new CampaignProgressStore(_store.RootDirectory).GetBestStars(ContentId), Is.EqualTo(3));
                map.Node(7).Button.onClick.Invoke();
                map.StartButton.onClick.Invoke();
            }
            yield return WaitForBattle();
            Assert.That(Checkpoint.scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.SunkenArchiveContentId));
            Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(Battle.Simulation.State.WaveIndex, Is.Zero);
            Assert.That(Battle.SpawnPortal.transform.parent.name, Does.StartWith("P_Environment_SunkenArchive"));
        }

        private static Button FindButton(string name) =>
            Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Single(button => button.name == name);

        [UnityTest]
        public IEnumerator Restart_WritePreparationBeforeFinal()
        {
            var profile = Environment.GetEnvironmentVariable(RestartRoot);
            if (!string.IsNullOrEmpty(profile)) UseProfile(profile);
            yield return OpenFromMap();
            var battle = Battle;
            Choose(battle, "flame");
            battle.OpeningFoxBanner.Dismiss();
            for (var wave = 1; wave < 6; wave++)
            {
                Deploy(battle, wave, CentralUpgrade);
                yield return CompleteWave(battle, "checkpoint");
                if (wave == 3) Choose(battle, "stone");
                Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
            Deploy(battle, 6, CentralUpgrade);
            Assert.That(Checkpoint.scenarioContentId, Is.EqualTo(ContentId));
            Assert.That(Checkpoint.state.waveIndex, Is.EqualTo(5));
            Assert.That(Checkpoint.state.phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(Checkpoint.state.towers.Count(t => t.x == KeyCell.X && t.y == KeyCell.Y && t.level > 1), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Restart_ContinuesExactPreparationAndFinishes()
        {
            var profile = Environment.GetEnvironmentVariable(RestartRoot);
            if (string.IsNullOrEmpty(profile)) yield return Restart_WritePreparationBeforeFinal();
            else UseProfile(profile);
            var saved = Checkpoint;
            Assert.That(saved.scenarioContentId, Is.EqualTo(ContentId));
            Assert.That(saved.state.waveIndex, Is.EqualTo(5));
            var bytes = File.ReadAllBytes(_store.PrimaryPath);
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            for (var frame = 0; frame < 60 && SceneManager.GetActiveScene().name != "MainMenu"; frame++)
                yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.ContinueButton.interactable, Is.True, menu.StatusText.text);
            Assert.That(menu.StatusText.text, Does.Contain("Storm Pass"));
            menu.ContinueButton.onClick.Invoke();
            yield return WaitForBattle();
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(bytes));
            var sim = Battle.Simulation;
            Assert.That(JsonUtility.ToJson(sim.ExportCheckpoint()), Is.EqualTo(JsonUtility.ToJson(saved.state)));
            Assert.That(Battle.SpawnPortal.transform.parent.name, Does.StartWith("P_Environment_StormPass"));
            yield return CompleteWave(Battle, "resumed");
            Assert.That(sim.VictoryStars, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator RouteAndBuildCellsAlignWithEnvironment()
        {
            yield return OpenFromMap();
            var battle = Battle;
            Choose(battle, "flame");
            battle.OpeningFoxBanner.Dismiss();
            var environment = battle.SpawnPortal.transform.parent;
            var road = environment.Find("Route").gameObject.AddComponent<MeshCollider>();
            var plateau = environment.Find("Plateau").gameObject.AddComponent<MeshCollider>();
            var path = battle.Simulation.Path;
            for (var distance = .025f; distance < path.TotalLength; distance += .05f)
            {
                var point = path.GetPosition(distance);
                Assert.That(IsOver(road, point.X, point.Y), Is.True, $"road {point}");
                Assert.That(IsOver(plateau, point.X, point.Y), Is.True, $"plateau {point}");
            }

            var start = path.GetPosition(0f);
            var end = path.GetPosition(path.TotalLength);
            var gate = battle.SpawnPortal.BillboardTransform.position;
            Assert.That(new Vector2(gate.x, gate.z), Is.EqualTo(new Vector2(start.X, start.Y)));
            var heart = battle.SealHeart.transform;
            Assert.That(heart.position, Is.EqualTo(new Vector3(end.X, 0f, end.Y)));
            Assert.That(heart.Find("Sanctuary Stairs").position.x, Is.LessThan(end.X));
            var map = battle.Simulation.Grid.Map;
            var cells = 0;
            for (var x = map.Origin.X; x < map.Origin.X + map.Width; x++)
            for (var y = map.Origin.Y; y < map.Origin.Y + map.Height; y++)
            {
                var cell = new GridCoordinate(x, y);
                if (battle.Simulation.Grid.GetState(cell) != GridCellState.Available) continue;
                cells++;
                var center = map.GetCellCenter(cell);
                Assert.That(IsOver(plateau, center.X, center.Y), Is.True, cell.ToString());
                Assert.That(IsOver(road, center.X, center.Y), Is.False, cell.ToString());
            }
            Assert.That(cells, Is.EqualTo(8));
            yield return Capture("battle-gate-joint", new Vector3(start.X + .25f, .22f, start.Y), 440, 310);
            yield return Capture("battle-heart-joint", new Vector3(end.X - .36f, .22f, end.Y), 440, 310);
        }

        private static IEnumerator CompleteWave(BattleSceneController battle, string strategy, bool captureMixed = false)
        {
            var sim = battle.Simulation;
            var wave = sim.State.WaveIndex;
            var kills = sim.State.Kills;
            var startTick = sim.State.Tick;
            var gold = sim.State.Gold;
            var mixed = false;
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            for (var frame = 0; frame < 1800 && sim.State.Phase == BattlePhase.Combat; frame++)
            {
                battle.AdvanceFrame(StepSeconds);
                if (!captureMixed || mixed || frame < 135 || !sim.State.Enemies.Any(e => e.IsAlive && e.Definition.Id.Value == "flyer") ||
                    !sim.State.Enemies.Any(e => e.IsAlive && e.Definition.Id.Value == "armored-shade")) continue;
                mixed = true;
                yield return Capture("battle-mixed-wave");
            }
            var waveKills = sim.State.Kills - kills;
            TestContext.WriteLine($"SP {strategy} wave={wave + 1} {sim.State.Phase} tick={sim.State.Tick - startTick} " +
                $"towers={sim.State.Towers.Count} gold={gold}->{sim.State.Gold} kills={waveKills} " +
                $"leaks={sim.Waves[wave].Count - waveKills} heart={sim.State.BaseHealth}");
            Assert.That(sim.State.Phase, Is.EqualTo(wave == 5 ? BattlePhase.Victory : BattlePhase.WaveComplete));
            if (captureMixed) Assert.That(mixed, Is.True);
        }

        private static void CompareWithoutCentralUpgrade()
        {
            var scenario = Resources.FindObjectsOfTypeAll<BattleScenarioConfig>().Single(c => c.ScenarioContentId == ContentId);
            var control = scenario.CreateSimulation();
            Assert.That(control.ChooseElement(new ChooseElementCommand(
                control.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            for (var wave = 1; wave <= 6; wave++)
            {
                foreach (var (_, tower, x, y) in CentralUpgrade.Where(command => command.Wave == wave))
                {
                    var cell = new GridCoordinate(x, y);
                    if (tower == null && cell == KeyCell) continue;
                    if (tower == null) Assert.That(control.UpgradeTower(TowerAt(control, cell).Id).Success, Is.True);
                    else Assert.That(control.PlaceTower(new PlaceTowerCommand(new TowerDefinitionId(tower), cell)).Success, Is.True);
                }
                var kills = control.State.Kills;
                var startTick = control.State.Tick;
                var health = control.State.BaseHealth;
                long? firstLeak = null;
                Assert.That(control.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                for (var tick = 0; tick < 1800 && control.State.Phase == BattlePhase.Combat; tick++)
                {
                    control.Step();
                    if (control.State.BaseHealth < health) firstLeak ??= control.State.Tick - startTick;
                }
                TestContext.WriteLine($"SP control wave={wave} {control.State.Phase} tick={control.State.Tick - startTick} " +
                    $"kills={control.State.Kills - kills} firstLeak={firstLeak?.ToString() ?? "-"} " +
                    $"heart={health}->{control.State.BaseHealth} gold={control.State.Gold}");
                if (control.State.Phase != BattlePhase.WaveComplete) break;
                if (wave == 3)
                    Assert.That(control.ChooseElement(new ChooseElementCommand(
                        control.State.ElementProgression.PendingChoiceId, "stone")).Success, Is.True);
                Assert.That(control.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
            Assert.That(control.State.Phase, Is.EqualTo(BattlePhase.Defeat));
            Assert.That(control.AbilityState.NextCastSequence, Is.EqualTo(1));
        }

        private static void Deploy(BattleSceneController battle, int wave, (int Wave, string Tower, int X, int Y)[] plan,
            bool useUpgradeButton = false)
        {
            foreach (var (_, tower, x, y) in plan.Where(command => command.Wave == wave))
            {
                var cell = new GridCoordinate(x, y);
                if (tower != null)
                    Assert.That(battle.PlaceTower(new TowerDefinitionId(tower), cell).Success, Is.True, $"{tower} {cell}");
                else if (useUpgradeButton && cell == KeyCell)
                {
                    var placement = battle.GetComponent<BattlePlacementController>();
                    Assert.That(placement.TrySelectCell(cell), Is.True);
                    Assert.That(placement.UpgradeButton.interactable, Is.True);
                    placement.UpgradeButton.onClick.Invoke();
                }
                else Assert.That(battle.UpgradeTower(TowerAt(battle.Simulation, cell).Id).Success, Is.True, $"upgrade {cell}");
            }
        }

        private IEnumerator OpenFromMap()
        {
            Assert.That(new CampaignProgressStore(_store.RootDirectory)
                .TryRecordVictory(WaveCheckpointCompatibility.MoonlitRuinsContentId, 3), Is.True);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Open();
            var view = CampaignMenuTestUi.View;
            view.NextPageButton.onClick.Invoke();
            view.Node(6).Button.onClick.Invoke();
            Assert.That(view.Node(6).IsSelected, Is.True);
            view.StartButton.onClick.Invoke();
            yield return WaitForBattle();
            AssertFresh();
        }

        private void AssertFresh()
        {
            Assert.That(Checkpoint.scenarioContentId, Is.EqualTo(ContentId));
            var state = Battle.Simulation.State;
            Assert.That(state.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(state.WaveIndex, Is.Zero);
            Assert.That(state.WaveCount, Is.EqualTo(6));
            Assert.That(state.Towers, Is.Empty);
        }

        private void UseProfile(string path)
        {
            _store = new WaveCheckpointStore(path);
            MainMenuController.CheckpointStoreFactory = () => _store;
        }

        private void SaveReplayCheckpoint(string strategy)
        {
            if (string.IsNullOrEmpty(CaptureDirectory)) return;
            Directory.CreateDirectory(CaptureDirectory);
            File.Copy(_store.PrimaryPath, Path.Combine(CaptureDirectory, strategy + "-wave-six.json"), true);
        }

        private static void Choose(BattleSceneController battle, string element)
        {
            var pending = battle.Simulation.State.ElementProgression.PendingChoiceId;
            Assert.That(battle.ChooseElement(new ChooseElementCommand(pending, element)).Success, Is.True);
        }

        private static TowerState TowerAt(BattleSimulation sim, GridCoordinate cell) =>
            sim.State.Towers.Single(tower => tower.Coordinate == cell);

        private static bool IsOver(MeshCollider surface, float x, float z) =>
            surface.Raycast(new Ray(new Vector3(x, 1, z), Vector3.down), out _, 2f);

        private static IEnumerator WaitForBattle()
        {
            yield return null;
            yield return null;
            Assert.That(Battle, Is.Not.Null);
        }

        private static IEnumerator Capture(string name, Vector3? crop = null, int width = 0, int height = 0) =>
            CampaignMenuTestUi.Capture(CaptureDirectory, name, crop, width, height);
    }
}
