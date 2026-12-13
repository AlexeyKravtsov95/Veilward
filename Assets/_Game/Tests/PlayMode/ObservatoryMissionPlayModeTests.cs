using System;
using System.Collections;
using System.Collections.Generic;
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
    public sealed class ObservatoryMissionPlayModeTests : HistoricalCampaignFixture
    {
        private const float StepSeconds = 1f / SimulationTiming.TicksPerSecond;
        private static readonly (int Wave, string Tower, int X, int Y)[] TerracePlacements =
        {
            (1, "flame", -1, 0), (1, "flame", 2, -1), (2, "flame", 1, 0), (3, "flame", 0, -1),
            (4, "steam", -1, 2), (4, "tide", 1, 2), (5, "steam", 3, 2),
            (6, "flame", 4, 0), (6, "steam", 3, 4), (6, "flame", -4, 0)
        };
        private WaveCheckpointStore _store;
        private float _previousTimeScale;
        private CampaignProgressStore Progress => new CampaignProgressStore(_store.RootDirectory);
        private static BattleSceneController Battle => Object.FindFirstObjectByType<BattleSceneController>();
        private WaveCheckpointEnvelope Envelope => ReadEnvelope(_store);

        private static WaveCheckpointEnvelope ReadEnvelope(WaveCheckpointStore store) =>
            WaveCheckpointJson.Deserialize(File.ReadAllText(store.PrimaryPath));

        [SetUp]
        public void SetUp()
        {
            BattleSessionContext.Clear();
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            _store = new WaveCheckpointStore(Path.Combine(Path.GetTempPath(), "veilward-observatory-" + Guid.NewGuid()));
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
        public IEnumerator UpgradeBalance_TerraceTooltipRingAndFirstHitAgree()
        {
            yield return OpenObservatory();
            Choose("flame");
            var cell = new GridCoordinate(-1, 0);
            Assert.That(Battle.PlaceTower(new TowerDefinitionId("flame"), cell).Success, Is.True);
            var placement = Battle.GetComponent<BattlePlacementController>();
            Assert.That(placement.TrySelectCell(cell), Is.True);
            var config = Resources.FindObjectsOfTypeAll<BattleScenarioConfig>()
                .Single(c => c.ScenarioContentId == WaveCheckpointCompatibility.ObservatoryContentId);
            var l1 = FirstDirectHit(config, Envelope);
            AssertRange(placement, 3f);
            yield return Capture("flame-l1");

            Assert.That(placement.UpgradeSelectedTower().Success, Is.True);
            Assert.That(Battle.Simulation.State.Gold, Is.Zero);
            Assert.That(placement.UpgradeSelectedTower().FailureReason, Is.EqualTo(TowerOperationFailureReason.InsufficientGold));
            var l2 = FirstDirectHit(config, Envelope);
            AssertRange(placement, 3.4f);
            yield return Capture("flame-l2");
            Assert.That(l2.Tick, Is.LessThan(l1.Tick));
            Assert.That(l1.TargetPosition.Y, Is.EqualTo(-2));
            Assert.That(l2.TargetPosition.Y, Is.EqualTo(-2));
            Assert.That(l1.TargetPosition.X, Is.InRange(-3.24f, -3.2f));
            Assert.That(l2.TargetPosition.X, Is.InRange(-3.75f, -3.71f));
            Debug.Log(FormattableString.Invariant(
                $"UPGRADE-04 first direct hit: L1 t{l1.Tick} ({l1.TargetPosition.X:F4},-2), L2 t{l2.Tick} ({l2.TargetPosition.X:F4},-2)"));

            var bytes = File.ReadAllBytes(_store.PrimaryPath);
            Battle.ReturnToMenu();
            yield return null;
            yield return null;
            Object.FindFirstObjectByType<MainMenuController>().ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(bytes));
            placement = Battle.GetComponent<BattlePlacementController>();
            Assert.That(placement.TrySelectCell(cell), Is.True);
            AssertRange(placement, 3.4f);
        }

        private static void AssertRange(BattlePlacementController placement, float radius)
        {
            Assert.That(placement.TowerStatsText.text, Does.Contain(TowerDisplay.CoreStats(Battle.Simulation.State.Towers.Single().Definition)));
            Assert.That(placement.TowerStatsText.text, Does.Contain(radius.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)));
            var ring = GameObject.Find("Range Preview").GetComponent<LineRenderer>();
            Assert.That(ring.positionCount, Is.GreaterThan(2));
            for (var point = 0; point < ring.positionCount; point++)
                Assert.That(ring.GetPosition(point).magnitude, Is.EqualTo(radius).Within(.0001f));
        }

        private static DamageResolvedEvent FirstDirectHit(BattleScenarioConfig config, WaveCheckpointEnvelope checkpoint)
        {
            var sim = config.CreateSimulationForCheckpoint(checkpoint);
            sim.RestoreCheckpoint(checkpoint.state);
            Assert.That(sim.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            for (var step = 0; step < 300; step++)
            {
                sim.Step();
                foreach (var hit in sim.DamageEvents)
                    if (hit.Origin == DamageOrigin.Direct) return hit;
            }
            throw new InvalidOperationException("Flame did not hit the first wave.");
        }

        [UnityTest]
        public IEnumerator UpgradeBalance_ContinuePreservesPreviousCatalog(
            [Values(WaveCheckpointCompatibility.ProductionAbilityBossContentId,
                    WaveCheckpointCompatibility.BridgeContentId,
                    WaveCheckpointCompatibility.ObservatoryContentId)] string contentId)
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var config = Resources.FindObjectsOfTypeAll<BattleScenarioConfig>().Single(c => c.ScenarioContentId == contentId);
            var old = config.CreateSimulation();
            var cell = contentId == WaveCheckpointCompatibility.ObservatoryContentId
                ? new GridCoordinate(-1, 0) : new GridCoordinate(-2, -1);
            var flame = new TowerDefinitionId("flame");
            Assert.That(old.ChooseElement(new ChooseElementCommand("start-resonance", "flame")).Success, Is.True);
            var tower = old.PlaceTower(new PlaceTowerCommand(flame, cell));
            Assert.That(tower.Success, Is.True);
            if (old.State.Gold < 105)
            {
                Assert.That(old.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                // Первая волна приносит бонус и не требует полной зачистки для этого checkpoint.
                while (old.State.Phase == BattlePhase.Combat && old.WaveElapsedTicks < 1000) old.Step();
                Assert.That(old.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
            var id = old.State.Towers.Single().Id;
            Assert.That(old.UpgradeTower(id).Success, Is.True);
            var envelope = new WaveCheckpointEnvelope
            {
                schemaVersion = WaveCheckpointStore.CurrentSchemaVersion,
                scenarioContentId = contentId,
                state = old.ExportCheckpoint()
            };
            Assert.That(_store.TrySave(envelope, old.TryValidateCheckpoint, out var error), Is.True, error);
            var bytes = File.ReadAllBytes(_store.PrimaryPath);
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            menu.RefreshCheckpointStatus();
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(Battle.Simulation.Path.Points, Is.EqualTo(old.Path.Points));
            Assert.That(Battle.Simulation.State.Towers.Single().Level, Is.EqualTo(2));
            Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(old.State.Gold));
            Assert.That(Battle.Simulation.State.BaseHealth, Is.EqualTo(old.State.BaseHealth));
            Assert.That(Battle.Simulation.State.WaveIndex, Is.EqualTo(old.State.WaveIndex));
            Assert.That(Battle.Simulation.State.Towers.Single().Definition.Range, Is.EqualTo(3f));
            Assert.That(Battle.Simulation.TowerCatalog.Get(flame).Levels[2].Range, Is.EqualTo(3.2f));
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(bytes));
            var checkpoint = Battle.GetComponent<BattleCheckpointController>();
            Assert.That(checkpoint.SaveCurrentState(), Is.True);
            Assert.That(Envelope.scenarioContentId, Is.EqualTo(contentId));
            Assert.That(File.ReadAllBytes(_store.BackupPath), Is.EqualTo(bytes));
        }

        [UnityTest]
        public IEnumerator SwarmAB_OpensMatchedPreparedBattlesAndMeasuresLeaksByEnemyType()
        {
            yield return OpenObservatory();
            var campaignBytes = File.ReadAllBytes(_store.PrimaryPath);
            var legacyStore = new WaveCheckpointStore(SwarmPlaytest.GetProfilePath(_store.RootDirectory, enabled: true));
            var config = Resources.FindObjectsOfTypeAll<BattleScenarioConfig>()
                .Single(c => c.ScenarioContentId == WaveCheckpointCompatibility.ObservatoryContentId);
            var v1 = ObservatorySwarmComparison.Parse("swarm-v1-single").CreateCheckpoint(config);
            Assert.That(legacyStore.TrySave(v1, config.CreateSimulationForCheckpoint(v1).TryValidateCheckpoint,
                out var error), Is.True, error);
            var legacyBytes = File.ReadAllBytes(legacyStore.PrimaryPath);
            var boards = new Dictionary<string, TowerCheckpoint[]>();
            foreach (var run in new[]
            {
                (preset: "original-single", ticks: 723, shade: 2, swarm: 0),
                (preset: "original-area", ticks: 1219, shade: 0, swarm: 0),
                (preset: "swarm-v1-single", ticks: 649, shade: 0, swarm: 0),
                (preset: "swarm-v1-area", ticks: 826, shade: 0, swarm: 0),
                (preset: "swarm-v2-single", ticks: 699, shade: 0, swarm: 8),
                (preset: "swarm-v2-area", ticks: 850, shade: 0, swarm: 0)
            })
            {
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return null;
                var preset = ObservatorySwarmComparison.Parse(run.preset);
                Object.FindFirstObjectByType<MainMenuController>().OpenSwarmComparison(preset, _store.RootDirectory);
                yield return null;
                yield return null;
                var battle = Battle;
                var sim = battle.Simulation;
                Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.Preparation));
                Assert.That(sim.State.WaveIndex, Is.EqualTo(4));
                Assert.That(sim.State.BaseHealth, Is.EqualTo(14));
                Assert.That(sim.State.Gold, Is.EqualTo(111));
                Assert.That(sim.State.Towers.Sum(t => t.InvestedGold), Is.EqualTo(450));
                Assert.That(battle.BattleSpeed, Is.EqualTo(1));
                Assert.That(battle.OpeningFoxBanner.IsVisible, Is.False);
                Assert.That(sim.AbilityState.NextCastSequence, Is.EqualTo(1));
                var layout = run.preset.EndsWith("-single", StringComparison.Ordinal) ? "single" : "area";
                var towers = sim.ExportCheckpoint().towers;
                if (boards.TryGetValue(layout, out var previous))
                    Assert.That(TowerLayout(towers), Is.EqualTo(TowerLayout(previous)));
                else
                    boards.Add(layout, towers);
                Assert.That(towers.Select(t => t.level), Is.All.EqualTo(1));

                var start = sim.State.Tick;
                var leaks = new List<EnemyDefinition>();
                var peak = 0;
                Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                battle.FreezePresentationClock();
                for (var step = 0; step < 1500 && sim.State.Phase == BattlePhase.Combat; step++)
                {
                    var present = sim.State.Enemies.ToArray();
                    battle.AdvanceFrame(StepSeconds);
                    // Утечка удаляет ещё живого врага. Убитый враг удаляется после обнуления ОЗ.
                    leaks.AddRange(present.Where(e => e.IsAlive && !sim.State.Enemies.Contains(e)).Select(e => e.Definition));
                    peak = Math.Max(peak, sim.State.Enemies.Count);
                    if (sim.State.Tick - start == 48) yield return Capture("ab-" + run.preset + "-gate");
                    if (sim.State.Tick - start == 126) yield return Capture("ab-" + run.preset + "-fight");
                }

                var shade = leaks.Count(e => e.Id.Value == "shade");
                var swarm = leaks.Count(e => e.Id.Value == "swarm");
                var armored = leaks.Count(e => e.Id.Value == "armored-shade");
                var loss = 14 - sim.State.BaseHealth;
                var ticks = sim.State.Tick - start;
                TestContext.WriteLine($"SWARM-02 {run.preset} id={preset.ContentId} ticks={ticks} loss={loss} " +
                    $"shade={shade} swarm={swarm} armored={armored} peak={peak} kills={sim.State.Kills}");
                Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
                Assert.That((ticks, shade, swarm, armored), Is.EqualTo(((long)run.ticks, run.shade, run.swarm, 0)));
                Assert.That(sim.State.Kills + leaks.Count, Is.EqualTo(sim.Waves[4].Count));
                Assert.That(loss, Is.EqualTo(leaks.Sum(e => e.LeakDamage)));
                Assert.That(sim.AbilityState.NextCastSequence, Is.EqualTo(1));
                Assert.That(battle.BattleSpeed, Is.EqualTo(1));
                var save = ReadEnvelope(preset.CreateStore(_store.RootDirectory));
                Assert.That(save.scenarioContentId, Is.EqualTo(preset.ContentId));
                Assert.That(save.state.phase, Is.EqualTo(BattlePhase.WaveComplete));
            }

            Assert.That(boards["single"].Select(t => (t.x, t.y)), Is.EqualTo(boards["area"].Select(t => (t.x, t.y))));
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(campaignBytes));
            Assert.That(File.ReadAllBytes(legacyStore.PrimaryPath), Is.EqualTo(legacyBytes));

            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var repeat = ObservatorySwarmComparison.Parse("swarm-v2-single");
            Object.FindFirstObjectByType<MainMenuController>().OpenSwarmComparison(repeat, _store.RootDirectory);
            yield return null;
            yield return null;
            Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(TowerLayout(Battle.Simulation.ExportCheckpoint().towers), Is.EqualTo(TowerLayout(boards["single"])));
        }

        private static IEnumerable<(int, string, int, int, int, int, long)> TowerLayout(TowerCheckpoint[] towers) =>
            towers.Select(t => (t.towerId, t.towerTypeId, t.x, t.y, t.level, t.investedGold, t.nextAttackTick));

        [UnityTest]
        public IEnumerator Swarm_WaveFiveMatchedReplaysPreserveCampaignProfile()
        {
            const string baselineId = WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId;
            Assert.That(Progress.TryUnlockObservatory(), Is.True);
            Assert.That(Progress.TryRecordVictory(baselineId, 3), Is.True);
            BattleSessionContext.SetNewGame(_store, baselineId);
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            yield return PrepareSwarmWave("flame", "tide", TerracePlacements);
            var baseline = Envelope;
            var baselineBytes = File.ReadAllBytes(_store.PrimaryPath);
            var control = new WaveCheckpointStore(Path.Combine(_store.RootDirectory, "matched-control"));
            BattleSessionContext.SetContinue(control, baseline);
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            yield return ReplaySwarmWave("original-terrace", castSeal: true);

            var trial = new WaveCheckpointStore(SwarmPlaytest.GetProfilePath(_store.RootDirectory, enabled: true));
            var candidate = new WaveCheckpointEnvelope
            {
                scenarioContentId = WaveCheckpointCompatibility.ObservatorySwarmContentId,
                schemaVersion = baseline.schemaVersion,
                state = baseline.state
            };
            Assert.That(WaveCheckpointCompatibility.TryNormalize(candidate, baseline.scenarioContentId, out _, out _), Is.False);
            Assert.That(WaveCheckpointCompatibility.TryNormalize(baseline, candidate.scenarioContentId, out _, out _), Is.False);
            BattleSessionContext.SetContinue(trial, candidate);
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(baseline.state.gold));
            Assert.That(Battle.Simulation.State.BaseHealth, Is.EqualTo(baseline.state.baseHealth));
            Assert.That(Battle.Simulation.ExportCheckpoint().towers.Select(t => (t.towerTypeId, t.x, t.y, t.level)),
                Is.EqualTo(baseline.state.towers.Select(t => (t.towerTypeId, t.x, t.y, t.level))));
            yield return ReplaySwarmWave("swarm-terrace", castSeal: true);
            Assert.That(ReadEnvelope(trial).scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.ObservatorySwarmContentId));

            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(baselineBytes));
            Assert.That(new CampaignProgressStore(trial.RootDirectory).GetBestStars(baseline.scenarioContentId), Is.Zero);
            Battle.ReturnToMenu();
            yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(CampaignMenuTestUi.View.Node(2).Title,
                Is.EqualTo(UiStrings.Get("mission.observatory")));
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(Battle.Simulation.Waves[4].Count, Is.EqualTo(16));
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(baselineBytes));

            BattleSessionContext.SetNewGame(trial, WaveCheckpointCompatibility.ObservatorySwarmContentId);
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            yield return PrepareSwarmWave("gale", "tide", new[]
            {
                (1, "gale", -1, 0), (1, "gale", 2, -1), (2, "gale", 1, 0), (3, "gale", 0, -1),
                (4, "tide", 1, 2), (4, "storm", 4, 0), (5, "storm", 3, 2)
            });
            yield return ReplaySwarmWave("swarm-chain", castSeal: false);
        }

        private static IEnumerator PrepareSwarmWave(string start, string second,
            (int Wave, string Tower, int X, int Y)[] placements)
        {
            Choose(start);
            Battle.OpeningFoxBanner.Dismiss();
            Battle.FreezePresentationClock();
            for (var wave = 1; wave <= 5; wave++)
            {
                foreach (var build in placements.Where(p => p.Wave == wave))
                {
                    var placed = Battle.PlaceTower(new TowerDefinitionId(build.Tower), new GridCoordinate(build.X, build.Y));
                    Assert.That(placed.Success, Is.True, $"{start} wave {wave}: {build} {placed.FailureReason}");
                }

                if (wave == 5) break;
                Assert.That(Battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                var sim = Battle.Simulation;
                for (var step = 0; step < 1500 && sim.State.Phase == BattlePhase.Combat; step++)
                    Battle.AdvanceFrame(StepSeconds);
                Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.WaveComplete), $"{start} wave {wave}");
                if (wave == 3) Choose(second);
                Assert.That(Battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }

            yield return null;
        }

        private static IEnumerator ReplaySwarmWave(string run, bool castSeal)
        {
            const int sealTick = 126;
            var battle = Battle;
            battle.OpeningFoxBanner.Dismiss();
            var sim = battle.Simulation;
            var startTick = sim.State.Tick;
            var startHeart = sim.State.BaseHealth;
            var startKills = sim.State.Kills;
            var castSequence = sim.AbilityState.NextCastSequence;
            var towers = string.Join(", ", sim.ExportCheckpoint().towers.Select(t => $"{t.towerTypeId} L{t.level} ({t.x},{t.y})"));
            var peak = 0;
            Assert.That(sim.State.WaveIndex, Is.EqualTo(4));
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            battle.FreezePresentationClock();
            for (var step = 0; step < 1500 && sim.State.Phase == BattlePhase.Combat; step++)
            {
                battle.AdvanceFrame(StepSeconds);
                var tick = sim.State.Tick - startTick;
                peak = Math.Max(peak, sim.State.Enemies.Count);
                if (tick == 48) yield return Capture(run + "-gate");
                if (tick == sealTick)
                {
                    yield return Capture(run + "-fight");
                    if (castSeal)
                    {
                        var ability = battle.GetComponent<AbilityController>();
                        Assert.That(ability.BeginPreview() &&
                            ability.SelectTarget(sim.Path.GetPosition(4.5f)) && ability.ConfirmPreview(), Is.True);
                        ability.DispatchIntent();
                        Assert.That(ability.LastCast?.Succeeded, Is.True);
                        if (run == "swarm-terrace") yield return Capture(run + "-seal");
                    }
                }

                if (!castSeal && tick == 185) yield return Capture(run + "-chain");
            }

            var kills = sim.State.Kills - startKills;
            var leaks = sim.Waves[4].Count - kills;
            TestContext.WriteLine($"SWARM {run} heart={startHeart}->{sim.State.BaseHealth} damage={startHeart - sim.State.BaseHealth} " +
                $"leaks={leaks} kills={kills} peak={peak} ticks={sim.State.Tick - startTick} seal={(castSeal ? sealTick : 0)} towers={towers}");
            Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
            Assert.That(sim.AbilityState.NextCastSequence - castSequence, Is.EqualTo(castSeal ? 1 : 0));
        }

        [UnityTest]
        public IEnumerator Terrace_WinsAndContinuesFromPreparation()
        {
            yield return OpenObservatory();
            yield return PlayTerraceFromPreparation(_store);
            yield return RetryAndAssertFresh();
        }

        internal static IEnumerator PlayTerraceFromPreparation(WaveCheckpointStore store) =>
            PlayToVictory(store, "terrace", "flame", "tide", TerracePlacements, 14f);

        [UnityTest]
        public IEnumerator CampaignSwarm_ContinueBeforeWaveFiveRecordsVictoryForSavedVersion(
            [Values(WaveCheckpointCompatibility.ObservatoryContentId,
                WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId)] string contentId)
        {
            const string currentId = WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId;
            var otherLegacyId = contentId == WaveCheckpointCompatibility.ObservatoryContentId
                ? WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId : WaveCheckpointCompatibility.ObservatoryContentId;
            Assert.That(Progress.TryUnlockObservatory(), Is.True);
            Assert.That(Progress.TryRecordVictory(otherLegacyId, 1), Is.True);
            BattleSessionContext.SetNewGame(_store, contentId);
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            yield return PrepareSwarmWave("flame", "tide", TerracePlacements.Where(p => p.Wave < 5).ToArray());
            Assert.That(Envelope.scenarioContentId, Is.EqualTo(contentId));
            Assert.That(Envelope.state.waveIndex, Is.EqualTo(4));
            Assert.That(Envelope.schemaVersion, Is.EqualTo(4));
            var bytes = File.ReadAllBytes(_store.PrimaryPath);

            Battle.ReturnToMenu();
            yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(CampaignMenuTestUi.View.Node(2).Title,
                Is.EqualTo(UiStrings.Get("mission.observatory")));
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(bytes));
            var oldGroups = Battle.Simulation.Waves[4].Groups;
            Assert.That(oldGroups.Select(g => (g.Enemy.Id.Value, g.Count)),
                Is.EquivalentTo(new[] { ("shade", 12), ("armored-shade", 4) }));
            yield return PlayToVictory(_store, contentId, "flame", "tide", TerracePlacements, 14f, firstWave: 5);
            Assert.That(Envelope.scenarioContentId, Is.EqualTo(contentId));
            Assert.That(Envelope.schemaVersion, Is.EqualTo(4));
            var stars = Battle.Simulation.VictoryStars;
            Assert.That(stars, Is.Positive);
            Assert.That(Progress.GetBestStars(contentId), Is.EqualTo(stars));
            Assert.That(Progress.GetBestStars(otherLegacyId), Is.EqualTo(1));
            Assert.That(Progress.GetBestStars(currentId), Is.Zero);
            TestContext.WriteLine($"SWARM-04 Continue id={contentId} wave=5 record={contentId} stars={stars}");
            yield return RetryAndAssertFresh();
        }

        [UnityTest]
        public IEnumerator WindGarden_ImportsVictoryFromAnObservatorySlotPredatingCampaignStars(
            [Values(WaveCheckpointCompatibility.ObservatoryContentId,
                WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId)] string contentId,
            [Values(false, true)] bool victoryInBackup)
        {
            Assert.That(Progress.TryUnlockObservatory(), Is.True);
            BattleSessionContext.SetNewGame(_store, contentId);
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            yield return PlayTerraceFromPreparation(_store);

            var victory = Envelope;
            Assert.That(victory.scenarioContentId, Is.EqualTo(contentId));
            Assert.That(victory.state.phase, Is.EqualTo(BattlePhase.Victory));
            var stars = Battle.Simulation.VictoryStars;
            if (victoryInBackup)
            {
                var config = Resources.FindObjectsOfTypeAll<BattleScenarioConfig>()
                    .Single(c => c.ScenarioContentId == WaveCheckpointCompatibility.ObservatoryContentId);
                var preparation = config.CreateSessionSimulation(contentId);
                File.Copy(_store.PrimaryPath, _store.BackupPath, true);
                File.WriteAllText(_store.PrimaryPath, WaveCheckpointJson.Serialize(new WaveCheckpointEnvelope
                {
                    schemaVersion = victory.schemaVersion,
                    scenarioContentId = contentId,
                    state = preparation.ExportCheckpoint()
                }));
            }

            var primary = File.ReadAllBytes(_store.PrimaryPath);
            var backup = File.ReadAllBytes(_store.BackupPath);
            var record = Path.Combine(_store.RootDirectory, "campaign-stars-v1-" + contentId);
            File.Delete(record);
            Directory.CreateDirectory(record);
            Assert.That(Progress.HasReleasedVictory(contentId), Is.False);

            Battle.ReturnToMenu();
            yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.StatusText.text, Is.EqualTo(UiStrings.Get("result.save.record_failed")));
            Assert.That(menu.PrepareContinueSession(), Is.False);
            Assert.That(menu.PrepareNewGameSession(), Is.False);
            Assert.That(CampaignMenuTestUi.View.Node(3).IsLocked, Is.True);
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(primary));
            Assert.That(File.ReadAllBytes(_store.BackupPath), Is.EqualTo(backup));

            Directory.Delete(record);
            menu.RefreshCheckpointStatus();
            Assert.That(menu.ContinueButton.interactable, Is.EqualTo(victoryInBackup));
            Assert.That(CampaignMenuTestUi.View.Node(3).IsLocked, Is.False);
            Assert.That(Progress.GetBestStars(contentId), Is.EqualTo(stars).And.Positive);
            Assert.That(Progress.GetBestStars(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId), Is.Zero);
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(primary));
            Assert.That(File.ReadAllBytes(_store.BackupPath), Is.EqualTo(backup));
            menu.RefreshCheckpointStatus();
            Assert.That(Progress.GetRewardProgress(), Is.EqualTo((stars, false)));
            TestContext.WriteLine($"WG Migrated terminal {contentId} in {(victoryInBackup ? "backup" : "primary")} stars={stars}. Primary and backup unchanged.");
        }

        [UnityTest]
        public IEnumerator Perimeter_WinsWithDistributedDefense()
        {
            yield return OpenObservatory();
            yield return PlayToVictory(_store, "distributed", "gale", "stone", new[]
            {
                (1, "gale", -5, -1), (1, "gale", 4, -1), (2, "gale", -4, 0), (3, "gale", 3, 4),
                (4, "stone", 4, 0), (4, "stone", 1, 2), (5, "stone", 0, 4),
                (6, "stone", -2, -3), (6, "stone", 3, 2)
            }, 15f);
            yield return RetryAndAssertFresh();
        }

        private static IEnumerator PlayToVictory(WaveCheckpointStore store, string layout, string start, string second,
            (int Wave, string Tower, int X, int Y)[] placements, float sealDistance, int firstWave = 1)
        {
            if (firstWave == 1) Choose(start);
            Battle.OpeningFoxBanner.Dismiss();

            for (var wave = firstWave; wave <= 6; wave++)
            {
                var sim = Battle.Simulation;
                var before = sim.State.Gold;
                foreach (var build in placements.Where(p => p.Wave == wave))
                {
                    var placed = Battle.PlaceTower(new TowerDefinitionId(build.Tower), new GridCoordinate(build.X, build.Y));
                    Assert.That(placed.Success, Is.True, $"{layout} wave {wave}: {build} {placed.FailureReason}, gold={sim.State.Gold}");
                }

                if (wave == 3 && layout == "terrace")
                {
                    var checkpoint = sim.ExportCheckpoint();
                    var bytes = File.ReadAllBytes(store.PrimaryPath);
                    Battle.ReturnToMenu();
                    yield return null;
                    yield return null;
                    var menu = Object.FindFirstObjectByType<MainMenuController>();
                    Assert.That(menu.ContinueButton.interactable, Is.True);
                    Assert.That(menu.StatusText.text, Is.EqualTo(UiStrings.Format("campaign.save.mission",
                        UiStrings.Get("mission.observatory"), UiStrings.Format("campaign.save.available", 3))));
                    menu.ContinueButton.onClick.Invoke();
                    yield return null;
                    yield return null;
                    Assert.That(File.ReadAllBytes(store.PrimaryPath), Is.EqualTo(bytes));
                    sim = Battle.Simulation;
                    CollectionAssert.AreEqual(checkpoint.towers.Select(t => (t.x, t.y, t.towerTypeId)),
                        sim.ExportCheckpoint().towers.Select(t => (t.x, t.y, t.towerTypeId)));
                    Assert.That(sim.State.WaveIndex, Is.EqualTo(2));
                    Assert.That(sim.State.Gold, Is.EqualTo(checkpoint.gold));
                    Assert.That(sim.State.BaseHealth, Is.EqualTo(checkpoint.baseHealth));
                    Assert.That(sim.ExportCheckpoint().elementProgression.unlockedElementIds,
                        Is.EqualTo(checkpoint.elementProgression.unlockedElementIds));
                    Assert.That(Battle.SpawnPortal.transform.parent.name, Does.StartWith("P_Environment_Observatory"));
                    Battle.OpeningFoxBanner.Dismiss();
                }

                if (wave == 1) yield return Capture(layout + "-preparation");

                if (wave == 6) ReportFinalWaveWithoutSeal(layout, ReadEnvelope(store));

                var initialGold = sim.State.Gold;
                var initialKills = sim.State.Kills;
                var initialHeart = sim.State.BaseHealth;
                var initialTick = sim.State.Tick;
                var sealTick = 0L;
                var peak = 0;
                var mixedPeak = 0;
                var minimumWardenHealth = int.MaxValue;
                var leakedReward = 0;
                var sawAllTypes = false;
                Assert.That(Battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                Battle.FreezePresentationClock();
                for (var step = 0; step < 2000 && sim.State.Phase == BattlePhase.Combat; step++)
                {
                    var present = sim.State.Enemies.ToArray();
                    Battle.AdvanceFrame(StepSeconds);
                    var enemies = sim.State.Enemies;
                    leakedReward += present.Where(e => e.IsAlive && !enemies.Contains(e)).Sum(e => e.Definition.Reward);
                    peak = Math.Max(peak, enemies.Count);
                    var warden = enemies.FirstOrDefault(e => e.Definition.Id.Value == "rift-warden");
                    var mixed = enemies.Any(e => e.Definition.Id.Value is "shade" or BattleScenarioConfig.SwarmId) &&
                                enemies.Any(e => e.Definition.Id.Value == "armored-shade");
                    if (mixed) mixedPeak = Math.Max(mixedPeak, enemies.Count);
                    if (warden != null)
                    {
                        sawAllTypes |= mixed;
                        minimumWardenHealth = Math.Min(minimumWardenHealth, warden.Health);
                        if (sealTick == 0 && warden.DistanceAlongPath >= sealDistance)
                        {
                            var ability = Battle.GetComponent<AbilityController>();
                            Assert.That(ability.BeginPreview() &&
                                        ability.SelectTarget(sim.Path.GetPosition(warden.DistanceAlongPath)) &&
                                        ability.ConfirmPreview(), Is.True);
                            ability.DispatchIntent();
                            Assert.That(ability.LastCast?.Succeeded, Is.True);
                            sealTick = sim.State.Tick - initialTick;
                        }
                    }

                    if (mixed && wave == 6 && warden != null && sim.State.Tick - initialTick == 228)
                        yield return Capture(layout + "-dense-wave");
                    if (wave == 5 && sim.State.Tick - initialTick == 126)
                        yield return Capture(layout + "-wave-five");
                }

                TestContext.WriteLine($"OBS {layout} wave={wave} {sim.State.Phase} ticks={sim.State.Tick - initialTick} " +
                    $"spent={before - initialGold} earn={sim.State.Gold - initialGold} gold={sim.State.Gold} " +
                    $"kills={sim.State.Kills - initialKills} heart={sim.State.BaseHealth} damage={initialHeart - sim.State.BaseHealth} " +
                    $"peak={peak} mixedPeak={mixedPeak} wardenHp={minimumWardenHealth} sealTick={sealTick}");
                if (wave >= 4) Assert.That(mixedPeak, Is.GreaterThanOrEqualTo(2));
                Assert.That(sim.State.Phase, Is.EqualTo(wave == 6 ? BattlePhase.Victory : BattlePhase.WaveComplete));
                Assert.That(sim.State.Gold - initialGold,
                    Is.EqualTo(52 + sim.Waves[wave - 1].Groups.Sum(g => g.Count * g.Enemy.Reward) - leakedReward));
                if (wave == 6)
                {
                    Assert.That(sim.State.BaseHealth, Is.Positive);
                    Assert.That(sawAllTypes, Is.True);
                    Assert.That(sealTick, Is.Positive);
                    break;
                }

                if (wave == 3) Choose(second);
                Assert.That(Battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }

            yield return null;
            Assert.That(FindButton("Next Mission Button").gameObject.activeInHierarchy, Is.True);
            yield return Capture(layout + "-victory");
        }

        private IEnumerator RetryAndAssertFresh()
        {
            FindButton("Retry Battle Button").onClick.Invoke();
            yield return null;
            yield return null;
            AssertFresh();
            TestContext.WriteLine($"SWARM-03 Retry id={Envelope.scenarioContentId}");
        }

        private static void ReportFinalWaveWithoutSeal(string layout, WaveCheckpointEnvelope checkpoint)
        {
            var config = Resources.FindObjectsOfTypeAll<BattleScenarioConfig>()
                .Single(c => c.ScenarioContentId == WaveCheckpointCompatibility.ObservatoryContentId);
            var control = config.CreateSimulationForCheckpoint(checkpoint);
            control.RestoreCheckpoint(checkpoint.state);
            Assert.That(control.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            var wardenHealth = 0;
            for (var tick = 0; tick < 2000 && control.State.Phase == BattlePhase.Combat; tick++)
            {
                var warden = control.State.Enemies.FirstOrDefault(e => e.Definition.Id.Value == "rift-warden");
                if (warden != null) wardenHealth = warden.Health;
                control.Step();
            }

            Assert.That(control.State.Phase, Is.EqualTo(BattlePhase.Victory).Or.EqualTo(BattlePhase.Defeat));
            TestContext.WriteLine($"OBS {layout} control=6 {control.State.Phase} " +
                $"ticks={control.State.Tick - checkpoint.state.tick} heart={control.State.BaseHealth} " +
                $"kills={control.State.Kills - checkpoint.state.kills} lastWardenHp={wardenHealth}");
        }

        [UnityTest]
        public IEnumerator RouteThroughGateAndLegalCells_MatchRenderedMap()
        {
            yield return OpenObservatory();
            var battle = Battle;
            var environment = battle.SpawnPortal.transform.parent;
            var route = environment.Find("Route");
            var road = route.GetComponent<MeshFilter>().sharedMesh;
            var roadHeight = route.TransformPoint(road.bounds.center).y;
            var path = battle.Simulation.Path;
            var start = path.GetPosition(0f);
            var camera = Camera.main;
            var roadStart = camera.WorldToScreenPoint(new Vector3(start.X, roadHeight, start.Y));
            var opening = camera.WorldToScreenPoint(battle.SpawnPortal.BillboardTransform.position);
            Assert.That(Vector2.Distance(roadStart, opening), Is.LessThan(.5f));

            var surface = route.gameObject.AddComponent<MeshCollider>();
            surface.sharedMesh = road;
            for (var sample = 1; sample < path.TotalLength * 20; sample++)
            {
                var point = path.GetPosition(sample / 20f);
                Assert.That(surface.Raycast(new Ray(new Vector3(point.X, roadHeight + .5f, point.Y), Vector3.down),
                    out _, 1f), Is.True, $"{point.X}, {point.Y}");
            }
            Object.Destroy(surface);

            var grid = battle.Simulation.Grid;
            var map = grid.Map;
            var pads = from y in Enumerable.Range(map.Origin.Y, map.Height)
                       from x in Enumerable.Range(map.Origin.X, map.Width)
                       where grid.GetState(new GridCoordinate(x, y)) == GridCellState.Available
                       select new Vector3(x, BuildCellOverlay.IslandSurfaceY, y);

            var framing = camera.GetComponent<BattleCameraFraming>();
            try
            {
                foreach (var aspect in new[] { 4f / 3, 16f / 9, 20f / 9 })
                {
                    camera.aspect = aspect;
                    framing.ApplyForAspect(aspect);
                    foreach (var point in pads.Append(new Vector3(start.X, roadHeight, start.Y))
                                 .Append(battle.SealHeart.transform.position))
                    {
                        var viewport = camera.WorldToViewportPoint(point);
                        Assert.That(viewport.x, Is.InRange(.02f, .98f), $"{point}, {aspect}");
                        Assert.That(viewport.y, Is.InRange(.1f, .9f), $"{point}, {aspect}");
                    }
                }
            }
            finally
            {
                camera.ResetAspect();
                framing.ApplyForAspect(camera.aspect);
            }

            Choose("flame");
            battle.OpeningFoxBanner.Dismiss();
            yield return Capture("board");
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            battle.FreezePresentationClock();
            for (var tick = 1; tick <= 20; tick++)
            {
                battle.AdvanceFrame(StepSeconds);
                if (tick != 1 && tick != 20) continue;
                var shade = battle.Simulation.State.Enemies.Single();
                var point = path.GetPosition(shade.DistanceAlongPath);
                var view = battle.GetComponentInChildren<EnemyStatusView>().transform.position;
                Assert.That(view.x, Is.EqualTo(point.X).Within(.0001f));
                Assert.That(view.z, Is.EqualTo(point.Y).Within(.0001f));
                yield return Capture($"gate-tick-{tick:00}");
            }
        }

        private IEnumerator OpenObservatory()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(CampaignMenuTestUi.View.Node(2).Button.interactable, Is.False);
            Assert.That(CampaignMenuTestUi.View.Node(2).IsLocked, Is.True);
            Assert.That(Progress.TryUnlockObservatory(), Is.True);
            menu.RefreshCheckpointStatus();
            Assert.That(CampaignMenuTestUi.View.Node(2).Button.interactable, Is.True);
            CampaignMenuTestUi.Start(2);
            yield return null;
            yield return null;
            AssertFresh();
            TestContext.WriteLine($"SWARM-03 card id={Envelope.scenarioContentId}");
        }

        private void AssertFresh()
        {
            Assert.That(Envelope.scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId));
            var battle = Battle;
            var state = battle.Simulation.State;
            Assert.That(state.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(state.WaveIndex, Is.Zero);
            Assert.That(state.WaveCount, Is.EqualTo(6));
            Assert.That(state.Gold, Is.EqualTo(175));
            Assert.That(state.Towers, Is.Empty);
            Assert.That(state.ElementProgression.PendingChoiceId, Is.EqualTo("start-resonance"));
            Assert.That(battle.SpawnPortal.transform.parent.name, Does.StartWith("P_Environment_Observatory"));
        }

        private static void Choose(string option) =>
            Assert.That(Battle.ChooseElement(new ChooseElementCommand(
                Battle.Simulation.State.ElementProgression.PendingChoiceId, option)).Success, Is.True);

        private static Button FindButton(string name) =>
            Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(b => b.name == name);

        private static IEnumerator Capture(string name)
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_OBSERVATORY_CAPTURE_DIR");
            if (string.IsNullOrEmpty(output)) yield break;
            yield return null;
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            Assert.That(image, Is.Not.Null);
            Directory.CreateDirectory(output);
            File.WriteAllBytes(Path.Combine(output, name + ".png"), image.EncodeToPNG());
            Object.Destroy(image);
        }
    }
}
