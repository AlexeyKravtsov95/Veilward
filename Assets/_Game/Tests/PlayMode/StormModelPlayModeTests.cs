using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
    public sealed class StormModelPlayModeTests
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        private string _root;
        private WaveCheckpointStore _store;
        private readonly List<string> _trace = new List<string>();
        private readonly List<string> _console = new List<string>();
        private bool Capture => Environment.GetEnvironmentVariable("ART3F_CAPTURE") == "1";
        private const string Output = "TestResults/ART3F";
        private BattleSceneController Battle => Object.FindFirstObjectByType<BattleSceneController>();
        private static void Call(object target, string method) => target.GetType().GetMethod(method, Flags).Invoke(target, null);

        private object _gameView;
        private PropertyInfo _gameViewSizeProperty;
        private int _previousGameViewSize = -1;

        [OneTimeSetUp] public void BeginConsoleReport()
        {
            Directory.CreateDirectory(Output);
            File.WriteAllText(Output + "/console.txt", string.Empty);
        }

        [SetUp] public void Setup()
        {
            _root = Path.GetFullPath(Path.Combine("TestResults", "Art3fSaves", Guid.NewGuid().ToString("N")));
            _store = new WaveCheckpointStore(_root);
            MainMenuController.CheckpointStoreFactory = () => _store;
            BattleSessionContext.Clear(); _trace.Clear(); _console.Clear(); _intrinsicObserved = false; _secondaryObserved = false;
            UnityEngine.Application.logMessageReceived += Log;
            if (Capture) ConfigureGameView();
        }
        private void Log(string message, string stack, LogType kind)
        {
            if (kind == LogType.Warning || kind == LogType.Error || kind == LogType.Exception || kind == LogType.Assert)
                _console.Add(kind + "|" + message);
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            UnityEngine.Application.logMessageReceived -= Log;
            Directory.CreateDirectory(Output);
            File.WriteAllLines(Output + "/" + (TestContext.CurrentContext.Test.Name.StartsWith("Art3F04") ? "natural-trace" : "binding-trace") + ".txt", _trace);
            var testName = TestContext.CurrentContext.Test.Name;
            File.WriteAllLines(Output + "/" + testName + ".console.txt", _console);
            File.AppendAllLines(Output + "/console.txt", new[] { "BEGIN|" + testName }
                .Concat(_console).Concat(new[] { "END|" + testName }));
            RestoreGameView();
            MainMenuController.CheckpointStoreFactory = null; BattleSessionContext.Clear();
            yield return SceneManager.LoadSceneAsync("Battle"); yield return null;
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private TowerId _stormId;

        [UnityTest] public IEnumerator Art3F04_EarnedStormLevelsFileContinueCombatRollbackSellAndRestart()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu"); yield return null;
            Object.FindFirstObjectByType<MainMenuController>().NewGameButton.onClick.Invoke();
            yield return null; yield return null; Battle.enabled = false; Label();
            Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(150));
            Assert.That(Battle.ChooseElement(new ChooseElementCommand("start-resonance", "gale")).Success, Is.True);
            var locked = AbilityBossTrace.Wire(Battle.Simulation);
            Assert.That(Battle.PlaceTower(new TowerDefinitionId("storm"), new GridCoordinate(2, 1)).Success, Is.False, "TIDE still locked");
            Assert.That(AbilityBossTrace.Wire(Battle.Simulation), Is.EqualTo(locked));
            var script = JsonUtility.FromJson<BossMissionScript>(File.ReadAllText("Docs/review/ART.3f/inputs/earned.commands.json"));
            var savedLevels = new HashSet<int>();
            for (var wave = 1; wave <= 8; wave++)
            {
                foreach (var command in script.commands.Where(c => c.wave == wave))
                {
                    if (command.op == "place") Assert.That(Battle.PlaceTower(new TowerDefinitionId(command.type), new GridCoordinate(command.x, command.y)).Success, Is.True);
                    else if (command.op == "upgrade") Assert.That(Battle.UpgradeTower(new TowerId(command.id)).Success, Is.True);
                    else if (command.op == "sell") Assert.That(Battle.SellTower(new TowerId(command.id)).Success, Is.True);
                    else Assert.Fail("unknown public script command");
                    Call(Battle, "LateUpdate");
                    var storm = Battle.Simulation.State.Towers.FirstOrDefault(t => t.Definition.Id.Value == "storm");
                    if (storm != null && savedLevels.Add(storm.Level))
                    {
                        _stormId = storm.Id; CheckLevel(_stormId, storm.Level); SaveEarnedCheckpoint(storm.Level);
                        yield return Shot("natural-STORM-L" + storm.Level);
                        yield return ContinueAndCheck(storm.Level);
                    }
                    Record("public " + command.op + " " + command.type);
                }
                if (wave == 8) break;
                var simulation = Battle.Simulation;
                Assert.That(Battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                var startTick = simulation.State.Tick; var guard = 0;
                while (simulation.State.Phase == BattlePhase.Combat && guard++ < 20000)
                {
                    simulation.Step();
                    foreach (var cast in script.casts.Where(c => c.wave == wave && c.relativeTick == simulation.State.Tick - startTick))
                        Assert.That(simulation.CastAbility(new CastAbilityCommand(simulation.AbilityState.AbilityId,
                            new PathPosition(cast.x, cast.y), simulation.State.WaveIndex, simulation.State.Tick,
                            simulation.AbilityState.NextCastSequence)).Succeeded, Is.True);
                    ObserveIntrinsic(simulation);
                    Call(Battle, "ProcessAttackEvents"); Call(Battle, "LateUpdate");
                    if (guard % 120 == 0) yield return null;
                }
                Assert.That(guard, Is.LessThan(20000));
                Assert.That(simulation.State.Phase, Is.EqualTo(BattlePhase.WaveComplete)); Record("earned wave complete");
                if (simulation.State.ElementProgression.PendingChoiceId != "none")
                    Assert.That(Battle.ChooseElement(new ChooseElementCommand(simulation.State.ElementProgression.PendingChoiceId,
                        wave == 3 ? script.after3 : script.after6)).Success, Is.True);
                Assert.That(Battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
            Assert.That(savedLevels, Is.EquivalentTo(new[] {1,2,3}));
            Assert.That(Battle.Simulation.State.Towers.Single().InvestedGold, Is.EqualTo(495));
            var coordinate = Battle.Simulation.State.Towers.Single().Coordinate;
            var beforeDuplicate = AbilityBossTrace.Wire(Battle.Simulation);
            Assert.That(Battle.PlaceTower(new TowerDefinitionId("storm"), coordinate).Success, Is.False);
            Assert.That(AbilityBossTrace.Wire(Battle.Simulation), Is.EqualTo(beforeDuplicate));
            Call(Battle, "LateUpdate"); CheckLevel(_stormId, 3);
            var saved = AbilityBossTrace.Snapshot(Battle.Simulation);
            Assert.That(Battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            _intrinsicObserved = false; _secondaryObserved = false;
            var start = Battle.Simulation.State.Tick; var intrinsic = false; var secondary = false;
            for (var tick = 0; tick < 180 && Battle.Simulation.State.Phase == BattlePhase.Combat; tick++)
            {
                Battle.Simulation.Step();
                ObserveIntrinsic(Battle.Simulation);
                intrinsic |= _intrinsicObserved; secondary |= _secondaryObserved;
                Call(Battle, "ProcessAttackEvents"); Call(Battle, "LateUpdate");
                if (tick % 15 == 0) yield return null;
            }
            Assert.That(Battle.Simulation.State.Tick, Is.GreaterThan(start));
            Assert.That(intrinsic && secondary, Is.True, "actual intrinsic Storm + additional target HP loss");
            Assert.That(Battle.Simulation.State.Towers.Single().Definition.StatusEffect, Is.Null);
            Assert.That(Battle.Simulation.State.Enemies.All(e => e.Statuses.Count == 0), Is.True, "STORM does not apply basic statuses");
            yield return Shot("04-natural-STORM-interrupted-combat");
            yield return ContinueAndCheck(3);
            Assert.That(AbilityBossTrace.Snapshot(Battle.Simulation), Is.EqualTo(saved), "full safe snapshot + live Grid Combat rollback");
            var beforeMax = AbilityBossTrace.Wire(Battle.Simulation);
            Assert.That(Battle.UpgradeTower(_stormId).Success, Is.False);
            Assert.That(AbilityBossTrace.Wire(Battle.Simulation), Is.EqualTo(beforeMax)); CheckLevel(_stormId, 3);
            var old = GameObject.Find("Tower " + _stormId.Value);
            Battle.ResetPresentation();
            Assert.That(old.activeSelf, Is.False); CheckLevel(_stormId, 3);
            yield return null; CheckLevel(_stormId, 3);
            Assert.That(Battle.SellTower(_stormId).Success, Is.True);
            var afterSell = AbilityBossTrace.Wire(Battle.Simulation);
            Assert.That(Battle.SellTower(_stormId).Success, Is.False);
            Assert.That(AbilityBossTrace.Wire(Battle.Simulation), Is.EqualTo(afterSell));
            yield return null;
            Assert.That(Object.FindObjectsByType<FlameModelBinding>(FindObjectsSortMode.None), Is.Empty);
            yield return Shot("05-natural-sold-no-model-roots");
            Battle.ReturnToMenu(); yield return null; yield return null;
            Object.FindFirstObjectByType<MainMenuController>().NewGameButton.onClick.Invoke();
            yield return null; yield return null;
            Assert.That(Battle.Simulation.State.Towers, Is.Empty);
            Assert.That(Object.FindObjectsByType<FlameModelBinding>(FindObjectsSortMode.None), Is.Empty);
            Assert.That(_console.Any(c => c.StartsWith("Error|") || c.StartsWith("Exception|") || c.StartsWith("Assert|")), Is.False, string.Join("\n", _console));
        }

        [UnityTest] public IEnumerator Art3F02_DeferredFamilyReplacementHidesOldRootsSynchronously()
        {
            yield return SceneManager.LoadSceneAsync("Battle"); yield return null;
            Battle.enabled = false;
            var source = (Transform)typeof(BattleSceneController).GetField("towerPrefab", Flags).GetValue(Battle);
            var root = Object.Instantiate(source.gameObject);
            try
            {
                var binding = root.GetComponent<FlameModelBinding>();
                var families = new[] { "flame", "tide", "gale", "stone", "steam", "storm" };
                var types = Enumerable.Range(1,3).SelectMany(_ => families).ToArray();
                var levels = Enumerable.Range(1,3).SelectMany(l => families.Select(_ => l)).ToArray();
                Transform previous = null;
                for (var i = 0; i < types.Length; i++)
                {
                    Assert.That(binding.Apply(new TowerDefinitionId(types[i]), levels[i]), Is.True);
                    if (previous != null) Assert.That(previous.gameObject.activeSelf, Is.False, "deferred old root must stop rendering in the same frame");
                    previous = binding.Model;
                    Assert.That(binding.Apply(new TowerDefinitionId(types[i]), levels[i]), Is.True);
                    Assert.That(binding.Model, Is.SameAs(previous));
                    Assert.That(root.transform.Cast<Transform>().Count(t => t.gameObject.activeSelf && (t.name.StartsWith("FLAME L") || t.name.StartsWith("TIDE L") || t.name.StartsWith("STORM L") || t.name.StartsWith("STEAM L") || t.name.StartsWith("STONE L") || t.name.StartsWith("GALE L"))), Is.EqualTo(1));
                }
                Assert.That(binding.Apply(new TowerDefinitionId("unknown-storm"), 1), Is.False);
                Assert.That(previous.gameObject.activeSelf, Is.False);
                Assert.That(root.transform.Find("Foundation").GetComponent<Renderer>().enabled, Is.True);
                Assert.That(binding.Apply(new TowerDefinitionId("storm"), 3), Is.True);
                yield return null;
                Assert.That(root.transform.Cast<Transform>().Count(t => t.name.StartsWith("FLAME L") || t.name.StartsWith("TIDE L") || t.name.StartsWith("STORM L") || t.name.StartsWith("STEAM L") || t.name.StartsWith("STONE L") || t.name.StartsWith("GALE L")), Is.EqualTo(1));
                Assert.That(root.GetComponentsInChildren<MeshFilter>().Length, Is.EqualTo(4));
            }
            finally { Object.Destroy(root); }
        }

        [UnityTest]
        public IEnumerator Ar1e03_StormPreviewMatchesBuiltGroundedBaseUpgradesCleanlySellsAndUnloads()
        {
            yield return SceneManager.LoadSceneAsync("Battle"); yield return null;
            var battle = Battle;
            var placement = battle.GetComponent<BattlePlacementController>();
            var scenario = (BattleScenarioConfig)typeof(BattleSceneController).GetField("scenario", Flags).GetValue(battle);
            var simulation = scenario.CreateHistoricalAllOpenSimulation();
            var checkpoint = simulation.ExportCheckpoint();
            checkpoint.gold = 2000;
            simulation.RestoreCheckpoint(checkpoint);
            typeof(BattleSceneController).GetField("_simulation", Flags).SetValue(battle, simulation);
            battle.GetComponent<BattleCheckpointController>().Configure(_store, simulation, "eight-wave-v1");
            battle.ResetPresentation();
            yield return null;

            var cell = new GridCoordinate(2, 1);
            Assert.That(placement.TrySelectCell(cell), Is.True);
            placement.SelectTowerType(new TowerDefinitionId("storm"));
            yield return null;

            var preview = (Transform)typeof(BattlePlacementController).GetField("towerPreview", Flags).GetValue(placement);
            Assert.That(preview.gameObject.activeSelf, Is.True);
            var previewView = preview.GetComponentInChildren<InkStormView>();
            Assert.That(previewView, Is.Not.Null);
            var previewSprites = previewView.GetComponentsInChildren<SpriteRenderer>().Select(r => r.sprite).ToArray();
            var previewFoundation = previewView.GetComponentInChildren<MeshFilter>().sharedMesh;
            Assert.That(previewView.transform.position.y, Is.EqualTo(BuildCellOverlay.IslandSurfaceY).Within(.001f));

            placement.ConfirmSelection();
            yield return null;
            Assert.That(preview.gameObject.activeSelf, Is.False);
            var builtId = battle.Simulation.State.Towers.Single().Id;
            var builtRoot = GameObject.Find("Tower " + builtId.Value).transform;
            var builtView = builtRoot.GetComponentInChildren<InkStormView>();
            Assert.That(builtView, Is.Not.Null);
            CollectionAssert.AreEquivalent(previewSprites, builtView.GetComponentsInChildren<SpriteRenderer>().Select(r => r.sprite));
            Assert.That(builtView.GetComponentInChildren<MeshFilter>().sharedMesh, Is.SameAs(previewFoundation));
            Assert.That(builtView.transform.position.y, Is.EqualTo(BuildCellOverlay.IslandSurfaceY).Within(.001f));

            var sharedMaterial = builtView.GetComponentInChildren<SpriteRenderer>().sharedMaterial;
            for (var level = 2; level <= 3; level++)
            {
                Assert.That(battle.UpgradeTower(builtId).Success, Is.True);
                yield return null;
                var upgraded = builtRoot.GetComponentsInChildren<InkStormView>();
                Assert.That(upgraded.Length, Is.EqualTo(1));
                Assert.That(upgraded[0].GetComponentsInChildren<SpriteRenderer>().Select(r => r.sprite.name),
                    Is.EquivalentTo(new[] { $"Storm{level}Base", $"Storm{level}Crest", $"Storm{level}Carp" }));
                Assert.That(upgraded[0].GetComponentsInChildren<SpriteRenderer>().All(r => r.sharedMaterial == sharedMaterial), Is.True);
            }

            Assert.That(battle.SellTower(builtId).Success, Is.True);
            yield return null;
            Assert.That(Object.FindObjectsByType<InkStormView>(FindObjectsInactive.Exclude, FindObjectsSortMode.None), Is.Empty);

            battle.ReturnToMenu(); yield return null; yield return null;
            Assert.That(Object.FindObjectsByType<InkStormView>(FindObjectsInactive.Include, FindObjectsSortMode.None), Is.Empty);
        }

        [UnityTest]
        public IEnumerator Ar1e04_StormAnimatesOnClockScalesAt2xFreezesInPauseResumesWithoutJumpCapturesMuzzleIgnoresForeignStatusPairAndCleansUpOnResult()
        {
            yield return SceneManager.LoadSceneAsync("Battle"); yield return null;
            var battle = Battle;
            var scenario = (BattleScenarioConfig)typeof(BattleSceneController).GetField("scenario", Flags).GetValue(battle);
            var simulation = scenario.CreateHistoricalAllOpenSimulation();
            var checkpoint = simulation.ExportCheckpoint();
            checkpoint.gold = 2000;
            simulation.RestoreCheckpoint(checkpoint);
            typeof(BattleSceneController).GetField("_simulation", Flags).SetValue(battle, simulation);
            battle.GetComponent<BattleCheckpointController>().Configure(null, simulation, "eight-wave-v1");
            battle.ResetPresentation();

            // Place TIDE + GALE upstream near spawn to create a genuine foreign Storm StatusPair reaction,
            // and place STORM far downstream so it has NOT fired when StatusPair triggers.
            Assert.That(battle.PlaceTower(new TowerDefinitionId("tide"), new GridCoordinate(-4, -1)).Success, Is.True);
            Assert.That(battle.PlaceTower(new TowerDefinitionId("gale"), new GridCoordinate(-3, -1)).Success, Is.True);
            Assert.That(battle.PlaceTower(new TowerDefinitionId("storm"), new GridCoordinate(4, 1)).Success, Is.True);
            yield return null;

            var stormTowerId = battle.Simulation.State.Towers.Single(t => t.Definition.Id.Value == "storm").Id;
            var view = battle.GetComponentInChildren<InkStormView>();
            Assert.That(view, Is.Not.Null);
            var pause = battle.GetComponent<BattlePauseController>();
            var originalSpeed = Time.timeScale;
            try
            {
                // Measure clock and pose progression over comparable unscaled durations at 1x vs 2x.
                Time.timeScale = 1f;
                yield return null;
                var clock1Start = view.Clock;
                var wall1Start = Time.realtimeSinceStartup;
                var pose1Travel = 0f;
                var prevCrest1 = view.Crest.localPosition;
                while (Time.realtimeSinceStartup - wall1Start < .28f)
                {
                    yield return null;
                    pose1Travel += Vector3.Distance(view.Crest.localPosition, prevCrest1);
                    prevCrest1 = view.Crest.localPosition;
                }
                var wall1Elapsed = Time.realtimeSinceStartup - wall1Start;
                var clock1Rate = (view.Clock - clock1Start) / wall1Elapsed;
                var pose1Rate = pose1Travel / wall1Elapsed;

                Time.timeScale = 2f;
                yield return null;
                var clock2Start = view.Clock;
                var wall2Start = Time.realtimeSinceStartup;
                var pose2Travel = 0f;
                var prevCrest2 = view.Crest.localPosition;
                var carpStart = view.Carp.localPosition;
                while (Time.realtimeSinceStartup - wall2Start < .28f)
                {
                    yield return null;
                    pose2Travel += Vector3.Distance(view.Crest.localPosition, prevCrest2);
                    prevCrest2 = view.Crest.localPosition;
                }
                var wall2Elapsed = Time.realtimeSinceStartup - wall2Start;
                var clock2Rate = (view.Clock - clock2Start) / wall2Elapsed;
                var pose2Rate = pose2Travel / wall2Elapsed;
                Assert.That(clock1Rate, Is.GreaterThan(.5f));
                Assert.That(clock2Rate / clock1Rate, Is.InRange(1.5f, 2.6f), "2x timeScale must advance InkStormView clock at ~2x rate");
                Assert.That(pose2Rate, Is.GreaterThan(pose1Rate * 1.25f), "2x timeScale must increase crest motion rate");
                Assert.That(view.Carp.localPosition, Is.Not.EqualTo(carpStart));

                // Pause completely freezes clock and both animated transforms.
                pause.Pause();
                var frozenClock = view.Clock;
                var frozenCrestPos = view.Crest.localPosition;
                var frozenCrestRot = view.Crest.localRotation;
                var frozenCrestScale = view.Crest.localScale;
                var frozenCarpPos = view.Carp.localPosition;
                var frozenCarpRot = view.Carp.localRotation;
                for (var i = 0; i < 6; i++) yield return null;
                Assert.That(view.Clock, Is.EqualTo(frozenClock));
                Assert.That(view.Crest.localPosition, Is.EqualTo(frozenCrestPos));
                Assert.That(view.Crest.localRotation, Is.EqualTo(frozenCrestRot));
                Assert.That(view.Crest.localScale, Is.EqualTo(frozenCrestScale));
                Assert.That(view.Carp.localPosition, Is.EqualTo(frozenCarpPos));
                Assert.That(view.Carp.localRotation, Is.EqualTo(frozenCarpRot));

                // First frame after Resume skips delta without any jump; subsequent frames resume cleanly.
                pause.OnApplicationFocus(true);
                Assert.That(pause.Resume(), Is.True);
                yield return null;
                Assert.That(view.Clock, Is.EqualTo(frozenClock), "first frame after Resume must not jump clock");
                Assert.That(view.Crest.localPosition, Is.EqualTo(frozenCrestPos), "first frame after Resume must not jump crest");
                Assert.That(view.Crest.localRotation, Is.EqualTo(frozenCrestRot));
                Assert.That(view.Crest.localScale, Is.EqualTo(frozenCrestScale));
                Assert.That(view.Carp.localPosition, Is.EqualTo(frozenCarpPos), "first frame after Resume must not jump carp");
                Assert.That(view.Carp.localRotation, Is.EqualTo(frozenCarpRot));

                for (var i = 0; i < 6; i++) yield return null;
                Assert.That(view.Clock, Is.GreaterThan(frozenClock));
                Assert.That(view.Crest.localPosition, Is.Not.EqualTo(frozenCrestPos));
                Assert.That(view.Carp.localPosition, Is.Not.EqualTo(frozenCarpPos));

                // Verify foreign Storm StatusPair (TIDE+GALE) does NOT trigger idle downstream STORM tower's shot response.
                Time.timeScale = 1f;
                Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                var observedForeignStatusPair = false;
                var foreignDeadline = Time.realtimeSinceStartup + 15f;
                while (!observedForeignStatusPair && Time.realtimeSinceStartup < foreignDeadline)
                {
                    yield return null;
                    foreach (var effect in battle.GetComponentsInChildren<ReactionEffectView>())
                    {
                        if (effect.Event.Kind == ReactionKind.Storm &&
                            effect.Event.TriggerKind == ReactionTriggerKind.StatusPair &&
                            effect.Event.SourceTowerId != stormTowerId &&
                            effect.HitCount > 0)
                        {
                            observedForeignStatusPair = true;
                            Assert.That(view.RecoilRemaining, Is.EqualTo(0f), "foreign Storm StatusPair must not trigger STORM tower shot reaction");
                            Assert.That(view.SurgeRemaining, Is.EqualTo(0f), "foreign Storm StatusPair must not trigger STORM crest surge");
                            Assert.That(battle.Simulation.State.Towers.Single(t => t.Id == stormTowerId).NextAttackTick, Is.EqualTo(0), "downstream STORM tower has not fired");
                            break;
                        }
                    }
                }
                Assert.That(observedForeignStatusPair, Is.True, "TIDE+GALE must still trigger genuine Storm StatusPair reaction");

                // Now start a clean battle with STORM upstream so STORM fires its own direct HybridShotKind.Storm
                // from Muzzle (captured before further model motion) + Intrinsic Storm chain on distinct secondary targets.
                var sim2 = scenario.CreateHistoricalAllOpenSimulation();
                var cp2 = sim2.ExportCheckpoint();
                cp2.gold = 2000;
                sim2.RestoreCheckpoint(cp2);
                typeof(BattleSceneController).GetField("_simulation", Flags).SetValue(battle, sim2);
                battle.GetComponent<BattleCheckpointController>().Configure(null, sim2, "eight-wave-v1");
                battle.ResetPresentation();
                Assert.That(battle.PlaceTower(new TowerDefinitionId("storm"), new GridCoordinate(-3, -1)).Success, Is.True);
                yield return null;
                var prepCpWithStorm = sim2.ExportCheckpoint();

                var activeStormId = battle.Simulation.State.Towers.Single().Id;
                var activeView = battle.GetComponentInChildren<InkStormView>();
                Assert.That(activeView, Is.Not.Null);
                Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));

                var launchedFromMuzzle = false;
                var launchSourceVerifiedImmutable = false;
                var capturedStrikeSlot = -1;
                var capturedStrikeTick = -1L;
                var capturedLaunchSource = Vector3.zero;
                var capturedMuzzleBeforeMove = Vector3.zero;
                var sawShotReaction = false;
                var sawIntrinsicChain = false;
                var deadline = Time.realtimeSinceStartup + 18f;
                while ((!launchedFromMuzzle || !launchSourceVerifiedImmutable || !sawShotReaction || !sawIntrinsicChain) && Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                    if (capturedStrikeSlot >= 0 && !launchSourceVerifiedImmutable)
                    {
                        var tracked = battle.HybridProjectiles.GetView(capturedStrikeSlot);
                        if (tracked.Remaining > 0 && tracked.Event.Tick == capturedStrikeTick)
                        {
                            Assert.That(tracked.Source, Is.EqualTo(capturedLaunchSource), "captured launch source must not drift with subsequent model movement");
                            if (Vector3.Distance(activeView.Muzzle.position, capturedMuzzleBeforeMove) > .0001f)
                                launchSourceVerifiedImmutable = true;
                        }
                        else capturedStrikeSlot = -1;
                    }
                    for (var i = 0; i < HybridProjectilePool.Capacity; i++)
                    {
                        var strike = battle.HybridProjectiles.GetView(i);
                        if (strike.Remaining > 0 && strike.Kind == HybridShotKind.Storm &&
                            strike.Event.AttackerTowerId == activeStormId &&
                            Vector3.Distance(strike.Source, activeView.Muzzle.position) < .35f)
                        {
                            launchedFromMuzzle = true;
                            if (capturedStrikeSlot < 0 && !launchSourceVerifiedImmutable)
                            {
                                capturedStrikeSlot = i;
                                capturedStrikeTick = strike.Event.Tick;
                                capturedLaunchSource = strike.Source;
                                capturedMuzzleBeforeMove = activeView.Muzzle.position;
                            }
                            if (activeView.RecoilRemaining > 0f && activeView.SurgeRemaining > 0f)
                                sawShotReaction = true;
                        }
                    }
                    foreach (var effect in battle.GetComponentsInChildren<ReactionEffectView>())
                    {
                        if (effect.Event.Kind == ReactionKind.Storm &&
                            effect.Event.TriggerKind == ReactionTriggerKind.Intrinsic &&
                            effect.Event.SourceTowerId == activeStormId &&
                            effect.HitCount > 0)
                        {
                            var seenTargets = new HashSet<EnemyId>();
                            var validChain = true;
                            for (var h = 0; h < effect.HitCount; h++)
                            {
                                var hit = effect.GetHit(h);
                                if (hit.TargetEnemyId == effect.Event.PrimaryEnemyId ||
                                    hit.HitIndex != h + 1 ||
                                    hit.AppliedHpLoss <= 0 ||
                                    !seenTargets.Add(hit.TargetEnemyId))
                                    validChain = false;
                            }
                            if (validChain) sawIntrinsicChain = true;
                        }
                    }
                }
                Assert.That(launchedFromMuzzle, Is.True, "STORM hybrid charge must originate from InkStormView.Muzzle with authoritative attribution");
                Assert.That(launchSourceVerifiedImmutable, Is.True, "captured launch source must remain fixed while InkStormView moves on subsequent frames");
                Assert.That(sawShotReaction, Is.True, "STORM tower shot event must trigger InkStormView recoil and crest surge");
                Assert.That(sawIntrinsicChain, Is.True, "STORM shot must still produce Intrinsic Storm chain on distinct secondary targets excluding primary with positive AppliedHpLoss");
                Assert.That(battle.GetComponentsInChildren<AttackBeamView>(), Is.Empty);

                // Trigger active shot response and verify cleanup on terminal Defeat result + ReturnToMenu / NewGame.
                activeView.Recoil();
                Assert.That(activeView.RecoilRemaining, Is.GreaterThan(0f));
                Assert.That(activeView.SurgeRemaining, Is.GreaterThan(0f));
                var terminalSim = scenario.CreateHistoricalAllOpenSimulation();
                prepCpWithStorm.phase = BattlePhase.Defeat;
                prepCpWithStorm.baseHealth = 0;
                terminalSim.RestoreCheckpoint(prepCpWithStorm);
                typeof(BattleSceneController).GetField("_simulation", Flags).SetValue(battle, terminalSim);
                battle.ResetPresentation();
                yield return null;

                // After ResetPresentation on terminal state, no active shot response or lingering projectiles/reactions remain.
                var postResetViews = Object.FindObjectsByType<InkStormView>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                Assert.That(postResetViews.Length, Is.EqualTo(1));
                Assert.That(postResetViews[0].RecoilRemaining, Is.EqualTo(0f));
                Assert.That(postResetViews[0].SurgeRemaining, Is.EqualTo(0f));
                for (var i = 0; i < HybridProjectilePool.Capacity; i++)
                    Assert.That(battle.HybridProjectiles.GetView(i).Remaining, Is.EqualTo(0f));
                Assert.That(battle.GetComponentsInChildren<ReactionEffectView>(), Is.Empty);

                // Even if shot response is active right when ReturnToMenu/NewGame unloads Battle, zero views survive.
                postResetViews[0].Recoil();
                Assert.That(postResetViews[0].RecoilRemaining, Is.GreaterThan(0f));
                battle.ReturnToMenu(); yield return null; yield return null;
                Assert.That(Object.FindObjectsByType<InkStormView>(FindObjectsInactive.Include, FindObjectsSortMode.None), Is.Empty);
                Object.FindFirstObjectByType<MainMenuController>().NewGameButton.onClick.Invoke();
                yield return null; yield return null;
                Assert.That(Object.FindObjectsByType<InkStormView>(FindObjectsInactive.Include, FindObjectsSortMode.None), Is.Empty);
            }
            finally { Time.timeScale = originalSpeed; }
        }

        private bool _intrinsicObserved, _secondaryObserved;
        private void ObserveIntrinsic(BattleSimulation s)
        {
            foreach(var reaction in s.ReactionEvents.Where(r => r.Kind == ReactionKind.Storm && r.TriggerKind == ReactionTriggerKind.Intrinsic))
            {
                var hits = s.DamageEvents.Where(d => ReactionPresentationState.Matches(reaction, d) && d.AppliedHpLoss > 0).ToArray();
                Assert.That(s.AttackEvents.Any(a => a.Tick == reaction.Tick && a.AttackerTowerId == reaction.SourceTowerId && a.TargetEnemyId == reaction.PrimaryEnemyId), Is.True);
                Assert.That(reaction.SourceTowerId, Is.EqualTo(_stormId));
                var direct = s.DamageEvents.Single(d => d.Origin == DamageOrigin.Direct && d.Tick == reaction.Tick && d.SourceTowerId == reaction.SourceTowerId && d.TargetEnemyId == reaction.PrimaryEnemyId);
                Assert.That(direct.SequenceInTick, Is.LessThan(reaction.SequenceInTick));
                Assert.That(hits.All(d => d.TargetEnemyId != reaction.PrimaryEnemyId), Is.True, "Storm never re-hits primary");
                Assert.That(hits.Select(d => d.TargetEnemyId).Distinct().Count(), Is.EqualTo(hits.Length));
                Assert.That(hits.Length, Is.InRange(1,2));
                foreach(var hit in hits)
                {
                    var target=s.State.Enemies.FirstOrDefault(e => e.Id == hit.TargetEnemyId);
                    if(target!=null && s.State.Towers.Count==1) Assert.That(target.Health, Is.EqualTo(hit.HealthAfter), "same-event applied HP readback");
                }
                _intrinsicObserved = true;
                _secondaryObserved |= hits.Any();
                File.WriteAllText(Output + "/intrinsic-positive.json", JsonUtility.ToJson(new IntrinsicReceipt {
                    tick=reaction.Tick, reactionSequence=reaction.SequenceInTick, directSequence=direct.SequenceInTick,
                    tower=reaction.SourceTowerId.Value, primary=reaction.PrimaryEnemyId.Value,
                    attackTarget=s.AttackEvents.Single(a=>a.Tick==reaction.Tick && a.AttackerTowerId==reaction.SourceTowerId && a.TargetEnemyId==reaction.PrimaryEnemyId).TargetEnemyId.Value,
                    hits=hits.Select(d=>new HitReceipt {enemy=d.TargetEnemyId.Value, index=d.HitIndex, loss=d.AppliedHpLoss, after=d.HealthAfter, sequence=d.SequenceInTick}).ToArray()
                }, true));
                _trace.Add("ACTUAL INTRINSIC | " + AbilityBossTrace.Snapshot(s));
            }
        }

        [Serializable] private sealed class IntrinsicReceipt
        {public long tick;public int reactionSequence,directSequence,tower,primary,attackTarget;public HitReceipt[] hits;}
        [Serializable] private sealed class HitReceipt
        {public int enemy,index,loss,after,sequence;}

        private void SaveEarnedCheckpoint(int level)
        {
            Directory.CreateDirectory(Output);
            File.Copy(_store.PrimaryPath, Output + "/natural-L" + level + "-checkpoint.json", true);
            Record("unmodified earned checkpoint " + Output + "/natural-L" + level + "-checkpoint.json");
        }

        private IEnumerator ContinueAndCheck(int level)
        {
            var combat = Battle.Simulation.State.Phase == BattlePhase.Combat;
            var state = combat ? null : AbilityBossTrace.Snapshot(Battle.Simulation);
            var bytes = File.ReadAllBytes(_store.PrimaryPath);
            for (var repeat = 0; repeat < 2; repeat++)
            {
                Battle.ReturnToMenu(); yield return null; yield return null;
                var menu = Object.FindFirstObjectByType<MainMenuController>();
                Assert.That(menu.ContinueButton.interactable, Is.True);
                menu.ContinueButton.onClick.Invoke(); yield return null; yield return null;
                Battle.enabled = false; Label(); CheckLevel(_stormId, level);
                if (!combat) Assert.That(AbilityBossTrace.Snapshot(Battle.Simulation), Is.EqualTo(state));
                Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(bytes));
            }
            Record("repeated Continue L" + level);
        }
        private void CheckLevel(TowerId id, int level)
        {
            var s = Battle.Simulation; var tower = s.State.Towers.Single(t => t.Id == id);
            var root = GameObject.Find("Tower " + id.Value).transform;
            Assert.That(root.position, Is.EqualTo(Battle.GetCellCenter(tower.Coordinate)));
            Assert.That(root.localScale, Is.EqualTo(Vector3.one * s.Grid.Map.CellSize));
            var source = (Transform)typeof(BattleSceneController).GetField("towerPrefab", Flags).GetValue(Battle);
            Assert.That(root.GetComponentsInChildren<Collider>().Length, Is.EqualTo(source.GetComponentsInChildren<Collider>().Length));
            var placement = Object.FindFirstObjectByType<BattlePlacementController>();
            Assert.That(placement.TrySelectCell(tower.Coordinate), Is.True);
            Assert.That(placement.SelectedTowerId, Is.EqualTo(id));
            var range = (LineRenderer)typeof(BattlePlacementController).GetField("rangePreview", Flags).GetValue(placement);
            Assert.That(range.gameObject.activeSelf, Is.True);
            Assert.That(range.GetPosition(0).magnitude, Is.EqualTo(tower.Definition.Range).Within(.0001f));
            placement.CancelSelection();
            var binding = root.GetComponent<FlameModelBinding>();
            Assert.That(binding.Level, Is.EqualTo(level)); Assert.That(tower.Level, Is.EqualTo(level));
            Assert.That(binding.Model.name, Is.EqualTo("STORM L" + level));
            Assert.That(root.Cast<Transform>().Count(t => t.gameObject.activeSelf && t.name.StartsWith("STORM L")), Is.EqualTo(1));
            Assert.That(binding.Model.GetComponentsInChildren<Renderer>().All(r => !r.HasPropertyBlock()), Is.True);
            Assert.That(binding.ShotSource, Is.Not.Null);
            Record("verified ID=" + id.Value + " L" + level);
        }
        private void Record(string message)
        {
            var s = Battle.Simulation;
            _trace.Add($"frame={Time.frameCount}|{message}|wave={s.State.WaveIndex+1}|tick={s.State.Tick}|phase={s.State.Phase}|gold={s.State.Gold}|hp={s.State.BaseHealth}|kills={s.State.Kills}");
        }
        private IEnumerator Shot(string name)
        {
            Call(Battle, "LateUpdate"); yield return null; Record("SHOT " + name);
            if (!Capture) yield break;
#if UNITY_EDITOR
            // Cyan async-shader placeholders не являются visual evidence модели.
            for (var frame = 0; frame < 10; frame++) yield return null;
            var guard = 0;
            while (UnityEditor.ShaderUtil.anythingCompiling && guard++ < 600) yield return null;
            Assert.That(UnityEditor.ShaderUtil.anythingCompiling, Is.False);
#endif
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            Assert.That(image.width, Is.EqualTo(1600)); Assert.That(image.height, Is.EqualTo(900));
            Directory.CreateDirectory(Output); File.WriteAllBytes(Output + "/" + name + ".png", image.EncodeToPNG()); Object.Destroy(image);
        }
        private static void Label()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var go = new GameObject("ART3F evidence label", typeof(RectTransform), typeof(Text)); go.transform.SetParent(canvas.transform, false);
            var text = go.GetComponent<Text>(); text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = 16;
            text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            text.text = "ART3f | natural public commands / test clock | Editor Play Mode | generic beam: final VFX #47";
            var rect = text.rectTransform; rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0); rect.pivot = new Vector2(.5f, 0);
            rect.anchoredPosition = new Vector2(0, 4); rect.sizeDelta = new Vector2(1500, 30);
        }
        private void ConfigureGameView()
        {
#if UNITY_EDITOR
            var assembly = typeof(UnityEditor.Editor).Assembly; var type = assembly.GetType("UnityEditor.GameViewSizes");
            var sizes = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(type).GetProperty("instance").GetValue(null);
            var group = type.GetMethod("GetGroup").Invoke(sizes, new[] { type.GetProperty("currentGroupType").GetValue(sizes) });
            _gameView = UnityEditor.EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
            _gameViewSizeProperty = _gameView.GetType().GetProperty("selectedSizeIndex", Flags | BindingFlags.Public);
            _previousGameViewSize = (int)_gameViewSizeProperty.GetValue(_gameView);
            var count = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
            var selected = -1;
            for (var i = 0; i < count; i++)
            {
                var candidate = group.GetType().GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
                var candidateType = candidate.GetType();
                if ((string)candidateType.GetProperty("baseText").GetValue(candidate) == "ART3f evidence" &&
                    (int)candidateType.GetProperty("width").GetValue(candidate) == 1600 &&
                    (int)candidateType.GetProperty("height").GetValue(candidate) == 900)
                { selected = i; break; }
            }
            if (selected < 0)
            {
                var kind = Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
                var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"), new object[] { kind, 1600, 900, "ART3f evidence" });
                group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
                selected = count;
            }
            _gameViewSizeProperty.SetValue(_gameView, selected);
            ((UnityEditor.EditorWindow)_gameView).Focus();
#endif
        }
        private void RestoreGameView()
        {
#if UNITY_EDITOR
            if (_gameView != null && _previousGameViewSize >= 0)
                _gameViewSizeProperty.SetValue(_gameView, _previousGameViewSize);
            _gameView = null;
            _previousGameViewSize = -1;
#endif
        }

    }
}
