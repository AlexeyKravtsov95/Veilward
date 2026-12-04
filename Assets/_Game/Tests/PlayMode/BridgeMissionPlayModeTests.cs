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
    public sealed class BridgeMissionPlayModeTests
    {
        private const float StepSeconds = 1f / SimulationTiming.TicksPerSecond;
        private const string Evidence = "Docs/review/BRIDGE";
        private WaveCheckpointStore _store;
        private float _previousTimeScale;

        [SetUp]
        public void SetUp()
        {
            BattleSessionContext.Clear();
            _previousTimeScale = Time.timeScale;
            // Тики подаёт тест. LateUpdate и рендер продолжают работать, включая виды башен.
            Time.timeScale = 0f;
            _store = new WaveCheckpointStore(Path.Combine(Path.GetTempPath(), "veilward-bridge-" + Guid.NewGuid()));
            MainMenuController.CheckpointStoreFactory = () => _store;
        }

        [TearDown]
        public void TearDown()
        {
            BattleSessionContext.Clear();
            Time.timeScale = _previousTimeScale;
            MainMenuController.CheckpointStoreFactory = null;
            if (Directory.Exists(_store.RootDirectory)) Directory.Delete(_store.RootDirectory, true);
        }

        [UnityTest]
        public IEnumerator CrossingDefense_WinsThroughBattleScene() =>
            WinBridge("crossing", new[]
            {
                (1, "flame", -4, -1), (1, "flame", -2, -1), (2, "flame", -3, 1),
                (4, "tide", -2, 1), (5, "steam", -4, 1)
            }, new[] { (3, 1), (6, 0), (6, 2) }, 2f, 447);

        [UnityTest]
        public IEnumerator HeartDefense_WinsThroughBattleScene() =>
            WinBridge("heart", new[]
            {
                (1, "flame", 2, 1), (1, "flame", 4, 1), (2, "flame", 3, -1),
                (3, "flame", 5, 1), (4, "tide", 2, -1), (4, "steam", 4, 3)
            }, new[] { (5, 0), (6, 1) }, 10.4f, 660);

        private IEnumerator WinBridge(string name, (int Wave, string Type, int X, int Y)[] placements,
            (int Wave, int Tower)[] upgrades, float castDistance, int finalFrame)
        {
            if (name == "crossing")
            {
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return Capture("mission-menu");
            }

            yield return StartMission(bridge: true);
            var battle = Battle;
            var simulation = battle.Simulation;
            Assert.That(simulation.State.WaveCount, Is.EqualTo(6));
            Assert.That(simulation.Path.TotalLength, Is.EqualTo(14));
            AssertBridgeFitsLandscapeProfiles();
            Assert.That(battle.SpawnPortal.transform.position.x, Is.EqualTo(-5));
            Assert.That(battle.SealHeart.transform.position.x, Is.EqualTo(5));

            Choose(battle, "flame");
            var waveOneGold = simulation.State.Gold;
            foreach (var cell in new[] { new GridCoordinate(0, 0), new GridCoordinate(0, 1) })
                Assert.That(battle.PlaceTower(new TowerDefinitionId("flame"), cell).FailureReason,
                    Is.EqualTo(PlaceTowerFailureReason.Blocked));
            Assert.That(simulation.State.Gold, Is.EqualTo(waveOneGold));
            var towers = new TowerId[placements.Length];
            battle.OpeningFoxBanner.Dismiss();
            if (name == "crossing") yield return Capture("bridge-board");

            for (var wave = 1; wave <= 6; wave++)
            {
                for (var index = 0; index < placements.Length; index++)
                    if (placements[index].Wave == wave)
                    {
                        var placement = placements[index];
                        towers[index] = Place(battle, placement.Type, (placement.X, placement.Y));
                    }
                foreach (var upgrade in upgrades)
                    if (upgrade.Wave == wave) Upgrade(battle, towers[upgrade.Tower]);

                var startTick = simulation.State.Tick;
                var startGold = simulation.State.Gold;
                var startKills = simulation.State.Kills;
                var startHeart = simulation.State.BaseHealth;
                if (wave == 6 && Capturing)
                    File.Copy(_store.PrimaryPath, Path.Combine(Evidence, name + "-wave-6-preparation.json"), true);
                var cast = false;
                var lastWardenHp = 0;
                long firstKillTick = 0;
                StartCombat(battle);
                for (var frame = 0; frame < 1300 && simulation.State.Phase == BattlePhase.Combat; frame++)
                {
                    var elapsed = simulation.State.Tick - startTick;
                    if (wave == 6)
                    {
                        var warden = simulation.State.Enemies.FirstOrDefault(e => e.Definition.Id.Value == "rift-warden");
                        if (warden != null) lastWardenHp = warden.Health;
                        if (!cast && warden != null && warden.DistanceAlongPath >= castDistance)
                        {
                            Cast(battle, simulation.Path.GetPosition(warden.DistanceAlongPath));
                            cast = true;
                        }
                    }
                    if ((wave == 5 && elapsed == 240) || (wave == 6 && elapsed == finalFrame))
                        yield return Capture($"{name}-wave-{wave}");
                    battle.AdvanceFrame(StepSeconds);
                    if (firstKillTick == 0 && simulation.State.Kills > startKills)
                        firstKillTick = simulation.State.Tick - startTick;
                }
                var kills = simulation.State.Kills - startKills;
                Debug.Log($"BRIDGE {name} wave={wave} ticks={simulation.State.Tick - startTick} kills={kills} " +
                          $"heart={startHeart}->{simulation.State.BaseHealth} gold={startGold}->{simulation.State.Gold} " +
                          $"firstKill={firstKillTick} lastWardenHp={lastWardenHp}");
                var phase = simulation.State.Phase;
                Assert.That(phase, Is.EqualTo(wave == 6 ? BattlePhase.Victory : BattlePhase.WaveComplete));
                var wardenReward = wave == 6 ? 50 : 0;
                Assert.That(simulation.State.Gold - startGold, Is.EqualTo(52 + (kills - (wave == 6 ? 1 : 0)) * 9 + wardenReward));
                if (wave == 6)
                {
                    Assert.That(cast, Is.True);
                    break;
                }
                if (wave == 3) Choose(battle, "tide");
                Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }

            yield return null;
            yield return null;
            AssertResult("Victory");
            yield return Capture(name + "-victory");
            yield return RetryAndCheck(bridge: true);
        }

        [UnityTest]
        public IEnumerator EachMission_ContinueRollsBackCombatAndDefeatCanRetry()
        {
            foreach (var bridge in new[] { false, true })
            {
                yield return StartMission(bridge);
                Choose(Battle, "flame");
                var count = Battle.Simulation.State.WaveCount;
                var initialGold = Battle.Simulation.State.Gold;
                StartCombat(Battle);
                for (var i = 0; i < 70; i++) Battle.AdvanceFrame(StepSeconds);
                Assert.That(Battle.Simulation.State.Enemies, Is.Not.Empty);
                var safeBytes = File.ReadAllBytes(_store.PrimaryPath);

                Battle.ReturnToMenu();
                yield return null;
                yield return null;
                var menu = Object.FindFirstObjectByType<MainMenuController>();
                Assert.That(menu.ContinueButton.interactable, Is.True);
                if (bridge) Assert.That(menu.StatusText.text, Does.Contain("Bridge Between Islands"));
                menu.ContinueButton.onClick.Invoke();
                yield return null;
                yield return null;

                var battle = Battle;
                var state = battle.Simulation.State;
                Assert.That(state.WaveCount, Is.EqualTo(count));
                Assert.That(state.Tick, Is.Zero);
                Assert.That(state.Phase, Is.EqualTo(BattlePhase.Preparation));
                Assert.That(state.Enemies, Is.Empty);
                Assert.That(state.Gold, Is.EqualTo(initialGold));
                Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(safeBytes));

                PlayToDefeatWithoutTowers(battle);
                yield return null;
                AssertResult("Defeat");
                if (bridge) yield return Capture("bridge-defeat");
                yield return RetryAndCheck(bridge);
            }
        }

        [UnityTest]
        public IEnumerator LegacySanctuaryContinue_RetryStartsCurrentSanctuaryWithElementChoice()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var production = Resources.FindObjectsOfTypeAll<BattleScenarioConfig>()
                .Single(config => config.ScenarioContentId == WaveCheckpointCompatibility.ProductionAbilityBossContentId);
            var legacy = production.CreateHistoricalAllOpenSimulation();
            var save = new WaveCheckpointEnvelope
            {
                schemaVersion = WaveCheckpointStore.CurrentSchemaVersion,
                scenarioContentId = WaveCheckpointCompatibility.LegacyEightWaveContentId,
                state = legacy.ExportCheckpoint()
            };
            Assert.That(_store.TrySave(save, legacy.TryValidateCheckpoint, out var error,
                production.CreateSimulationForCheckpoint), Is.True, error);

            var menu = Object.FindFirstObjectByType<MainMenuController>();
            menu.RefreshCheckpointStatus();
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;

            Assert.That(Battle.Simulation.State.ElementProgression.RulesId, Is.EqualTo("legacy-all-open-v1"));
            PlayToDefeatWithoutTowers(Battle);
            yield return null;
            AssertResult("Defeat");
            yield return RetryAndCheck(bridge: false);
        }

        [UnityTest]
        public IEnumerator Continue_PrefersSanctuaryV3PrimaryAndCanRecoverBridgeBackup()
        {
            yield return StartMission(bridge: true);
            Choose(Battle, "flame");
            Place(Battle, "flame", (-2, 1));
            var bridgeBytes = File.ReadAllBytes(_store.PrimaryPath);
            var sanctuaryBytes = File.ReadAllBytes(Path.Combine(Evidence, "sanctuary-v3-baseline.json"));
            File.WriteAllBytes(_store.PrimaryPath, sanctuaryBytes);
            File.WriteAllBytes(_store.BackupPath, bridgeBytes);

            Battle.ReturnToMenu();
            yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.StatusText.text, Is.EqualTo("Saved at wave 2."));
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;

            var simulation = Battle.Simulation;
            Assert.That(simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(simulation.State.WaveCount, Is.EqualTo(8));
            Assert.That(simulation.State.WaveIndex, Is.EqualTo(1));
            Assert.That(simulation.State.Tick, Is.EqualTo(586));
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(18));
            Assert.That(simulation.State.Gold, Is.EqualTo(45));
            Assert.That(simulation.State.Towers.Select(tower => tower.Coordinate),
                Is.EqualTo(new[] { new GridCoordinate(-1, -1), new GridCoordinate(1, 1) }));
            Assert.That(simulation.Path.Points[1], Is.EqualTo(new GridCoordinate(0, -2)));
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(sanctuaryBytes));
            Assert.That(File.ReadAllBytes(_store.BackupPath), Is.EqualTo(bridgeBytes));

            File.WriteAllText(_store.PrimaryPath, "{");
            Battle.ReturnToMenu();
            yield return null;
            yield return null;
            menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.StatusText.text, Does.Contain("Bridge Between Islands").And.Contain("backup"));
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;

            simulation = Battle.Simulation;
            Assert.That(simulation.State.WaveCount, Is.EqualTo(6));
            Assert.That(simulation.State.Gold, Is.EqualTo(100));
            var placement = new GridCoordinate(-2, 1);
            Assert.That(simulation.State.Towers.Single().Coordinate, Is.EqualTo(placement));
            Assert.That(simulation.Grid.GetState(placement), Is.EqualTo(GridCellState.Occupied));
            Assert.That(simulation.Grid.GetState(new GridCoordinate(0, 1)), Is.EqualTo(GridCellState.Blocked));
            Assert.That(File.ReadAllText(_store.PrimaryPath), Is.EqualTo("{"));
            Assert.That(File.ReadAllBytes(_store.BackupPath), Is.EqualTo(bridgeBytes));
        }

        [UnityTest]
        public IEnumerator SanctuaryVictory_RetryRetainsSanctuary()
        {
            yield return StartMission(bridge: false);
            var battle = Battle;
            var simulation = battle.Simulation;
            var script = JsonUtility.FromJson<BossMissionScript>(
                File.ReadAllText("Docs/review/BALANCE.1/inputs/flame-experienced.commands.json"));
            Choose(battle, script.start);
            for (var wave = 1; wave <= 8; wave++)
            {
                foreach (var cmd in script.commands.Where(command => command.wave == wave))
                    Place(battle, cmd.type, (cmd.x, cmd.y));
                StartCombat(battle);
                for (var frame = 0; frame < 1300 && simulation.State.Phase == BattlePhase.Combat; frame++)
                {
                    if (script.TryCenter(simulation, out var center)) Cast(battle, center);
                    battle.AdvanceFrame(StepSeconds);
                }

                if (wave == 8) break;
                Assert.That(simulation.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
                if (wave == 3) Choose(battle, script.after3);
                if (wave == 6) Choose(battle, script.after6);
                Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }

            Assert.That(simulation.State.Phase, Is.EqualTo(BattlePhase.Victory));
            yield return null;
            AssertResult("Victory");
            yield return RetryAndCheck(bridge: false);
        }

        private IEnumerator RetryAndCheck(bool bridge)
        {
            var terminalBattle = Battle;
            Assert.That(Envelope.state.phase, Is.EqualTo(terminalBattle.Simulation.State.Phase));
            var terminalBytes = File.ReadAllBytes(_store.PrimaryPath);
            var retry = Find<Button>("Retry Battle Button");
            retry.onClick.Invoke();
            retry.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(Battle, Is.Not.SameAs(terminalBattle));
            Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(Battle.Simulation.State.WaveIndex, Is.Zero);
            Assert.That(Battle.Simulation.State.WaveCount, Is.EqualTo(bridge ? 6 : 8));
            Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(bridge ? 170 : 150));
            Assert.That(Battle.Simulation.State.Towers, Is.Empty);
            Assert.That(Battle.Simulation.State.ElementProgression.PendingChoiceId, Is.EqualTo("start-resonance"));
            Assert.That(Envelope.scenarioContentId, Is.EqualTo(bridge
                ? WaveCheckpointCompatibility.BridgeContentId
                : WaveCheckpointCompatibility.ProductionAbilityBossContentId));

            Battle.ReturnToMenu();
            yield return null;
            yield return null;
            File.WriteAllBytes(_store.PrimaryPath, terminalBytes);
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            menu.RefreshCheckpointStatus();
            Assert.That(menu.ContinueButton.interactable, Is.False);
        }

        private static void AssertBridgeFitsLandscapeProfiles()
        {
            var camera = Camera.main;
            var framing = camera.GetComponent<BattleCameraFraming>();
            try
            {
                foreach (var aspect in new[] { 4f / 3, 16f / 9, 20f / 9 })
                {
                    camera.aspect = aspect;
                    framing.ApplyForAspect(aspect);
                    foreach (var name in new[] { "Gate Island", "Heart Island", "Bridge" })
                    foreach (var renderer in GameObject.Find(name).GetComponentsInChildren<MeshRenderer>())
                    {
                        var bounds = renderer.bounds;
                        for (var corner = 0; corner < 8; corner++)
                        {
                            var viewport = camera.WorldToViewportPoint(new Vector3(
                                (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                                (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                                (corner & 4) == 0 ? bounds.min.z : bounds.max.z));
                            Assert.That(viewport.x, Is.InRange(.02f, .98f), $"{name} at {aspect}");
                            Assert.That(viewport.y, Is.InRange(.02f, .98f), $"{name} at {aspect}");
                        }
                    }
                }
            }
            finally
            {
                camera.ResetAspect();
                framing.ApplyForAspect(camera.aspect);
            }
        }

        private WaveCheckpointEnvelope Envelope =>
            WaveCheckpointJson.Deserialize(File.ReadAllText(_store.PrimaryPath));

        private static IEnumerator StartMission(bool bridge)
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            (bridge ? menu.BridgeButton : menu.NewGameButton).onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(Battle.Simulation.State.WaveCount, Is.EqualTo(bridge ? 6 : 8));
        }

        private static void StartCombat(BattleSceneController battle)
        {
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            battle.FreezePresentationClock();
            battle.AdvanceFrame(0);
        }

        private static void FinishCombat(BattleSceneController battle)
        {
            for (var i = 0; i < 1300 && battle.Simulation.State.Phase == BattlePhase.Combat; i++)
                battle.AdvanceFrame(StepSeconds);
            Assert.That(battle.Simulation.State.Phase, Is.Not.EqualTo(BattlePhase.Combat));
        }

        private static void PlayToDefeatWithoutTowers(BattleSceneController battle)
        {
            var state = battle.Simulation.State;
            while (state.Phase == BattlePhase.Preparation)
            {
                StartCombat(battle);
                FinishCombat(battle);
                if (state.Phase == BattlePhase.Defeat) break;
                Assert.That(state.Phase, Is.EqualTo(BattlePhase.WaveComplete));
                if (state.ElementProgression.PendingChoiceId != "none") Choose(battle, "tide");
                Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
            Assert.That(state.Phase, Is.EqualTo(BattlePhase.Defeat));
        }

        private static void Cast(BattleSceneController battle, PathPosition position)
        {
            var ability = battle.GetComponent<AbilityController>();
            Assert.That(ability.BeginPreview() && ability.SelectTarget(position) && ability.ConfirmPreview(), Is.True);
            ability.DispatchIntent();
            Assert.That(ability.LastCast?.Succeeded, Is.True);
        }

        private static void Choose(BattleSceneController battle, string option) =>
            Assert.That(battle.ChooseElement(new ChooseElementCommand(
                battle.Simulation.State.ElementProgression.PendingChoiceId, option)).Success, Is.True);

        private static TowerId Place(BattleSceneController battle, string type, (int X, int Y) cell)
        {
            var result = battle.PlaceTower(new TowerDefinitionId(type), new GridCoordinate(cell.X, cell.Y));
            Assert.That(result.Success, Is.True, $"{type} at {cell}: {result.FailureReason}");
            return result.Tower.Id;
        }

        private static void Upgrade(BattleSceneController battle, TowerId tower) =>
            Assert.That(battle.UpgradeTower(tower).Success, Is.True);

        private static void AssertResult(string title)
        {
            Assert.That(Find<Text>("Result Title").text, Is.EqualTo(title));
            Assert.That(Find<Button>("Retry Battle Button").interactable, Is.True);
        }

        private static IEnumerator Capture(string label)
        {
            if (!Capturing) yield break;
            yield return null;
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            Assert.That(image, Is.Not.Null);
            Directory.CreateDirectory(Evidence);
            File.WriteAllBytes(Path.Combine(Evidence, label + ".png"), image.EncodeToPNG());
            Object.Destroy(image);
        }

        private static bool Capturing => Environment.GetEnvironmentVariable("VEILWARD_BRIDGE_CAPTURE") == "1";
        private static BattleSceneController Battle => Object.FindFirstObjectByType<BattleSceneController>();
        private static T Find<T>(string name) where T : Component =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Single(component => component.name == name);
    }
}
