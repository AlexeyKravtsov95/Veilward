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
        public IEnumerator FlameStart_WinsWithSteamAndASecondLineOfFlame() =>
            WinBridge("flame", "tide", new[]
            {
                (1, "flame", 2, 1), (1, "flame", 4, 1), (2, "flame", 3, -1), (3, "flame", 5, 1),
                (4, "steam", -2, -1), (4, "tide", 5, 3), (5, "flame", -4, -1)
            }, new[] { 12, 11, 9, 9, 5, 5 }, new[] { 3, 1 });

        [UnityTest]
        public IEnumerator GaleStart_WinsWithStoneOnBothIslands() =>
            WinBridge("gale", "stone", new[]
            {
                (1, "gale", 2, 1), (1, "gale", 4, 1), (2, "gale", 3, -1), (3, "gale", 5, 1),
                (4, "stone", -2, -1), (5, "stone", 4, 3)
            }, new[] { 12, 12, 12, 10, 7, 7 }, new[] { 7, 3 });

        private IEnumerator WinBridge(string start, string after3, (int Wave, string Type, int X, int Y)[] placements,
            int[] expectedHeart, int[] controlHeart)
        {
            yield return StartMission(bridge: true);
            Assert.That(Envelope.scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.BridgeContentId));
            var battle = Battle;
            var simulation = battle.Simulation;
            Assert.That(simulation.Path.TotalLength, Is.EqualTo(14));
            AssertBridgeFitsLandscapeProfiles();
            Assert.That(battle.SpawnPortal.transform.position.x, Is.EqualTo(-5));
            Assert.That(battle.SealHeart.transform.position.x, Is.EqualTo(5));

            Choose(battle, start);
            var waveOneGold = simulation.State.Gold;
            foreach (var cell in new[] { new GridCoordinate(0, 0), new GridCoordinate(0, 1) })
                Assert.That(battle.PlaceTower(new TowerDefinitionId(start), cell).FailureReason,
                    Is.EqualTo(PlaceTowerFailureReason.Blocked));
            Assert.That(simulation.State.Gold, Is.EqualTo(waveOneGold));
            battle.OpeningFoxBanner.Dismiss();

            for (var wave = 1; wave <= 6; wave++)
            {
                var goldBeforePurchases = simulation.State.Gold;
                if (wave == 4 || wave == 5) CheckControl(Envelope, start, wave, controlHeart[wave - 4]);

                foreach (var placement in placements.Where(p => p.Wave == wave))
                    Place(battle, placement.Type, (placement.X, placement.Y));

                var startTick = simulation.State.Tick;
                var startGold = simulation.State.Gold;
                var startKills = simulation.State.Kills;
                var startHeart = simulation.State.BaseHealth;
                var cast = false;
                var castTick = 0L;
                StartCombat(battle);
                if (wave == 4)
                {
                    Assert.That(simulation.State.Enemies.Single().Definition.Id.Value, Is.EqualTo("armored-shade"));
                    AssertArmoredShadeView(battle);
                }
                for (var frame = 0; frame < 1300 && simulation.State.Phase == BattlePhase.Combat; frame++)
                {
                    var elapsed = simulation.State.Tick - startTick;
                    if (wave == 6 && !cast)
                    {
                        var warden = simulation.State.Enemies.FirstOrDefault(e => e.Definition.Id.Value == "rift-warden");
                        if (warden != null && warden.DistanceAlongPath >= 10.4f)
                        {
                            Cast(battle, simulation.Path.GetPosition(warden.DistanceAlongPath));
                            cast = true;
                            castTick = elapsed;
                        }
                    }
                    if (wave == 5 && start == "gale" && elapsed == 146)
                    {
                        Assert.That(simulation.State.Enemies.Select(e => e.Definition.Id.Value).Distinct(),
                            Is.EquivalentTo(new[] { "shade", "armored-shade" }));
                        yield return CaptureMixedWave();
                    }
                    battle.AdvanceFrame(StepSeconds);
                }

                var phase = simulation.State.Phase;
                Assert.That(phase, Is.EqualTo(wave == 6 ? BattlePhase.Victory : BattlePhase.WaveComplete));
                Assert.That(simulation.State.BaseHealth, Is.EqualTo(expectedHeart[wave - 1]), $"Wave {wave}");
                var kills = simulation.State.Kills - startKills;
                var wardenReward = wave == 6 ? 50 : 0;
                Assert.That(simulation.State.Gold - startGold, Is.EqualTo(52 + (kills - (wave == 6 ? 1 : 0)) * 9 + wardenReward));
                TestContext.WriteLine($"BRIDGE {start} wave={wave} ticks={simulation.State.Tick - startTick} " +
                    $"spent={goldBeforePurchases - startGold} {WaveResult(simulation, startKills, startHeart, startGold)} sealTick={castTick}");
                if (wave == 6)
                {
                    Assert.That(cast, Is.True);
                    break;
                }
                if (wave == 3) Choose(battle, after3);
                Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }

            yield return null;
            yield return null;
            AssertResult("Victory");
            yield return RetryAndCheck(bridge: true);
        }

        private static void AssertArmoredShadeView(BattleSceneController battle)
        {
            var enemy = battle.Simulation.State.Enemies.Single();
            var armoredPrefab = battle.SelectEnemyPrefab(enemy.Definition.Id);
            Assert.That(armoredPrefab, Is.Not.SameAs(battle.SelectEnemyPrefab(new EnemyDefinitionId("shade"))));
            Assert.That(armoredPrefab, Is.Not.SameAs(battle.SelectEnemyPrefab(new EnemyDefinitionId("rift-warden"))));
            Assert.That(armoredPrefab.GetComponentInChildren<InkEnemyView>(), Is.Not.Null);
            var inspector = battle.GetComponent<EnemyInspectorController>();
            Assert.That(inspector.Select(enemy.Id), Is.True);
            Assert.That(inspector.Details, Does.StartWith("ARMORED SHADE").And.Contain("Armor 8"));
            inspector.Close();
        }

        private static void CheckControl(WaveCheckpointEnvelope checkpoint, string start, int wave, int expectedHeart)
        {
            var config = Resources.FindObjectsOfTypeAll<BattleScenarioConfig>()
                .Single(c => c.ScenarioContentId == WaveCheckpointCompatibility.BridgeContentId);
            var control = config.CreateSimulationForCheckpoint(checkpoint);
            control.RestoreCheckpoint(checkpoint.state);
            Assert.That(control.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            for (var frame = 0; frame < 1300 && control.State.Phase == BattlePhase.Combat; frame++) control.Step();
            Assert.That(control.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
            Assert.That(control.State.BaseHealth, Is.EqualTo(expectedHeart), $"Control wave {wave}");
            TestContext.WriteLine($"BRIDGE {start} control={wave} ticks={control.State.Tick - checkpoint.state.tick} " +
                WaveResult(control, checkpoint.state.kills, checkpoint.state.baseHealth, checkpoint.state.gold));
        }

        private static string WaveResult(BattleSimulation simulation, int startKills, int startHeart, int startGold)
        {
            var wave = simulation.Waves[simulation.State.WaveIndex];
            var kills = simulation.State.Kills - startKills;
            var leaks = wave.Count - kills;
            // После зачистки волны каждое очко сверх числа утечек приходится на броню (2 HP).
            // Страж стоит 20 HP, поэтому в Victory он всегда убит.
            var armoredLeaks = startHeart - simulation.State.BaseHealth - leaks;
            Assert.That(armoredLeaks, Is.InRange(0, wave.Schedule.Count(s => s.Enemy.Id.Value == "armored-shade")));
            Assert.That(armoredLeaks, Is.LessThanOrEqualTo(leaks));
            return $"kills={kills} shadeLeaks={leaks - armoredLeaks} armoredLeaks={armoredLeaks} " +
                   $"heart={startHeart}->{simulation.State.BaseHealth} gold={startGold}->{simulation.State.Gold}";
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
                yield return RetryAndCheck(bridge);
            }
        }

        [UnityTest]
        public IEnumerator BridgeV1Continue_PreservesRules_AndNewGameStartsV2()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var original = File.ReadAllBytes(Path.Combine(Evidence, "heart-wave-6-preparation.json"));
            Directory.CreateDirectory(_store.RootDirectory);
            File.WriteAllBytes(_store.PrimaryPath, original);
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            menu.RefreshCheckpointStatus();
            Assert.That(menu.StatusText.text, Does.Contain("Bridge Between Islands").And.Contain("wave 6"));
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;

            var battle = Battle;
            var simulation = battle.Simulation;
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(original));
            Assert.That(simulation.State.WaveIndex, Is.EqualTo(5));
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(7));
            Assert.That(simulation.State.Gold, Is.EqualTo(85));
            Assert.That(simulation.State.Towers.Count, Is.EqualTo(6));
            Assert.That(simulation.Path.Points[1], Is.EqualTo(new GridCoordinate(-3, -2)));
            Assert.That(simulation.Waves[3].Schedule.Select(s => s.Enemy.Id.Value), Is.EqualTo(Enumerable.Repeat("shade", 10)));
            Assert.That(simulation.Waves[4].Schedule.Select(s => s.Enemy.Id.Value), Is.EqualTo(Enumerable.Repeat("shade", 12)));

            StartCombat(battle);
            FinishCombat(battle);
            yield return null;
            AssertResult("Victory");
            Assert.That(Envelope.scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.LegacyBridgeContentId));
            yield return RetryAndCheck(bridge: true);

            File.WriteAllBytes(_store.PrimaryPath, original);
            menu = Object.FindFirstObjectByType<MainMenuController>();
            menu.RefreshCheckpointStatus();
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.BridgeButton.onClick.Invoke();
            yield return null;
            yield return null;

            simulation = Battle.Simulation;
            Assert.That(Envelope.scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.BridgeContentId));
            Assert.That(simulation.State.WaveIndex, Is.Zero);
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(12));
            Assert.That(simulation.State.Gold, Is.EqualTo(170));
            Assert.That(simulation.State.Towers, Is.Empty);
            Assert.That(simulation.Waves[3].Schedule.Count(s => s.Enemy.Id.Value == "armored-shade"), Is.EqualTo(2));
            Assert.That(simulation.Waves[4].Schedule.Count(s => s.Enemy.Id.Value == "armored-shade"), Is.EqualTo(3));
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

        private static void AssertResult(string title)
        {
            Assert.That(Find<Text>("Result Title").text, Is.EqualTo(title));
            Assert.That(Find<Button>("Retry Battle Button").interactable, Is.True);
        }

        private static IEnumerator CaptureMixedWave()
        {
            if (Environment.GetEnvironmentVariable("VEILWARD_ARMORED_SHADE_CAPTURE") != "1") yield break;
            yield return null;
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            Assert.That(image, Is.Not.Null);
            const string evidence = "Docs/review/BRIDGE.V2";
            Directory.CreateDirectory(evidence);
            File.WriteAllBytes(Path.Combine(evidence, "wave-5-shades.png"), image.EncodeToPNG());
            Object.Destroy(image);
        }

        private static BattleSceneController Battle => Object.FindFirstObjectByType<BattleSceneController>();
        private static T Find<T>(string name) where T : Component =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Single(component => component.name == name);
    }
}
