#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Veilward.Domain;
using Veilward.Infrastructure;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Veilward.Presentation
{
    // Временно компилируется только для локального GameView evidence ART.REWORK.1e (#117).
    public sealed class StormArtCapture : MonoBehaviour
    {
        private const int Width = 1600, Height = 900, Fps = 15;
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly WaitForEndOfFrame End = new WaitForEndOfFrame();
        private static readonly MethodInfo ApplyArea = typeof(BattleHudSafeArea).GetMethod("ApplySafeArea", Flags);
        private static readonly List<RaycastResult> Hits = new List<RaycastResult>();
        private int _sideInset, _bottomInset, _frames;
        private int _previousQuality = -1;
        private string _folder, _marker = "start";
        private StreamWriter _receipt;
        private RenderTexture _videoTarget;
        private Process _encoder;
        private byte[] _videoBytes;
        private bool _record, _pending, _videoFailed;

        public static void Begin(string mode)
        {
            var root = new GameObject("ART.REWORK.1e GameView capture");
            DontDestroyOnLoad(root);
            var driver = root.AddComponent<StormArtCapture>();
            driver.StartCoroutine(driver.Run(mode));
        }

        private void ApplyMobileQuality()
        {
            if (_previousQuality < 0) _previousQuality = QualitySettings.GetQualityLevel();
            var mobileIndex = Array.IndexOf(QualitySettings.names, "Mobile");
            if (mobileIndex >= 0 && QualitySettings.GetQualityLevel() != mobileIndex)
                QualitySettings.SetQualityLevel(mobileIndex, true);
        }

        private void RestoreQuality()
        {
            if (_previousQuality >= 0 && QualitySettings.GetQualityLevel() != _previousQuality)
                QualitySettings.SetQualityLevel(_previousQuality, true);
            _previousQuality = -1;
        }

        private IEnumerator Run(string mode)
        {
            ApplyMobileQuality();
            if (mode == "all")
            {
                foreach (var sub in new[] { "earned", "fixture", "video", "profiles" })
                {
                    yield return RunSingle(sub);
                    _sideInset = 0;
                    _bottomInset = 0;
                    _frames = 0;
                }
                File.WriteAllText(Path.GetFullPath("TestResults/ART117/capture/all_complete.txt"), "ok\n");
                RestoreQuality();
                Destroy(gameObject);
                yield break;
            }
            yield return RunSingle(mode);
            RestoreQuality();
            Destroy(gameObject);
        }

        private IEnumerator RunSingle(string mode)
        {
            _folder = Path.GetFullPath(Path.Combine("TestResults/ART117/capture", mode));
            Directory.CreateDirectory(_folder);
            _receipt?.Dispose();
            _receipt = new StreamWriter(Path.Combine(_folder, "events.tsv"), false) { AutoFlush = true };
            ConfigureGameView(Width, Height);
            yield return Hold(.4f);
            Ensure(Screen.width == Width && Screen.height == Height, "baseline dimensions");
            var activeQuality = QualitySettings.names[QualitySettings.GetQualityLevel()];
            var activePipeline = AssetDatabase.GetAssetPath(GraphicsSettings.currentRenderPipeline);
            Write("render-profile", $"quality={activeQuality}; pipeline={activePipeline}");

            var store = new WaveCheckpointStore(Path.Combine(_folder, "sessions", Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(store.RootDirectory);
            MainMenuController.CheckpointStoreFactory = () => store;

            switch (mode)
            {
                case "earned": yield return Earned(); break;
                case "fixture": yield return Fixture(); break;
                case "video": yield return Video(); break;
                case "profiles": yield return Profiles(); break;
                default: throw new ArgumentOutOfRangeException(nameof(mode));
            }

            _receipt.Flush();
            _receipt.Dispose();
            _receipt = null;
            File.WriteAllText(Path.Combine(_folder, "complete.txt"), $"{mode} {_frames}\n");
        }

        private static BattleSceneController Battle => FindFirstObjectByType<BattleSceneController>();
        private static BattlePlacementController Placement => Battle.GetComponent<BattlePlacementController>();
        private static EnemyInspectorController Inspector => Battle.GetComponent<EnemyInspectorController>();
        private static BuildCellOverlay Overlay => FindFirstObjectByType<BuildCellOverlay>(FindObjectsInactive.Include);

        private static void EnsureFocused(bool resumeIfPaused = true)
        {
            var pause = FindFirstObjectByType<BattlePauseController>();
            if (pause == null) return;
            pause.OnApplicationPause(false);
            pause.OnApplicationFocus(true);
            if (resumeIfPaused && pause.IsPaused) pause.Resume();
        }

        private IEnumerator Earned()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return Hold(.3f);
            Click("New Game Button");
            yield return Hold(.45f);
            EnsureFocused();
            // Native GALE start resonance with natural 150 gold (no gold/HP/DTO injection).
            Click("gale");
            Click("Confirm Element Button");
            yield return Hold(.35f);
            Ensure(Battle.Simulation.State.Gold == 150, "earned start gold 150");
            Write("earned-start", "native GALE start resonance, wave 1 prep gold=150");

            // Wave 1: place GALE at (1, 0) per proven earned.commands.json (80g -> 70g).
            Tap(new GridCoordinate(1, 0));
            yield return Hold(.12f);
            Click("Catalog gale");
            yield return Hold(.12f);
            Click("Confirm Button");
            yield return Hold(.15f);

            var origScale = Time.timeScale;
            try
            {
                Time.timeScale = 6f;
                for (var wave = 1; wave <= 3; wave++)
                {
                    if (wave == 2)
                    {
                        Time.timeScale = 1f;
                        yield return Hold(.15f);
                        Tap(new GridCoordinate(-2, 0));
                        yield return Hold(.12f);
                        Click("Catalog gale");
                        yield return Hold(.12f);
                        Click("Confirm Button");
                        yield return Hold(.15f);
                        Time.timeScale = 6f;
                    }
                    var waveStartTick = Battle.Simulation.State.Tick;
                    var castDone = false;
                    Click("Start Wave Button");
                    var deadline = Time.unscaledTimeAsDouble + 45;
                    while (Battle.Simulation.State.Phase == BattlePhase.Combat && Time.unscaledTimeAsDouble < deadline)
                    {
                        if (!castDone && wave == 1 && Battle.Simulation.State.Tick - waveStartTick >= 60)
                        {
                            Battle.Simulation.CastAbility(new CastAbilityCommand(Battle.Simulation.AbilityState.AbilityId,
                                new PathPosition(-3.475f, -2.0f), Battle.Simulation.State.WaveIndex, Battle.Simulation.State.Tick,
                                Battle.Simulation.AbilityState.NextCastSequence));
                            castDone = true;
                        }
                        else if (!castDone && wave == 3 && Battle.Simulation.State.Tick - waveStartTick >= 90)
                        {
                            Battle.Simulation.CastAbility(new CastAbilityCommand(Battle.Simulation.AbilityState.AbilityId,
                                new PathPosition(-3.450f, -2.0f), Battle.Simulation.State.WaveIndex, Battle.Simulation.State.Tick,
                                Battle.Simulation.AbilityState.NextCastSequence));
                            castDone = true;
                        }
                        yield return End;
                    }
                    Ensure(Battle.Simulation.State.Phase == BattlePhase.WaveComplete, $"earned wave {wave} complete");
                    yield return Hold(.15f);
                    if (wave == 3)
                    {
                        Time.timeScale = 1f;
                        yield return Hold(.2f);
                        // Legally unlock TIDE after wave 3 so hybrid STORM (TIDE + GALE) unlocks naturally.
                        Click("tide");
                        yield return Hold(.15f);
                        Click("Confirm Element Button");
                        yield return Hold(.2f);
                        Write("earned-unlock-storm", $"legally unlocked TIDE after wave 3 -> STORM hybrid unlocked, gold={Battle.Simulation.State.Gold}, hp={Battle.Simulation.State.BaseHealth}");
                    }
                    Click("Next Wave Button");
                    yield return Hold(.25f);
                }
            }
            finally { Time.timeScale = origScale; }

            Ensure(Battle.Simulation.State.WaveIndex == 3 && Battle.Simulation.State.Phase == BattlePhase.Preparation, "earned wave 4 prep");
            Ensure(Battle.Simulation.State.Gold >= 110, $"earned storm L1 affordable (gold={Battle.Simulation.State.Gold})");

            // 1. Earned STORM L1 preview + contextual build marks + range.
            var stormCell = new GridCoordinate(1, -1);
            Tap(stormCell);
            yield return Hold(.15f);
            Click("Catalog storm");
            yield return Hold(.25f);
            Ensure(Button("Confirm Button").interactable, "earned storm affordable");
            yield return Still("01-storm-preview", 0);

            // 2. Confirm build earned STORM L1 (110g) and inspect occupied card.
            Click("Confirm Button");
            yield return Hold(.25f);
            Tap(stormCell);
            yield return Hold(.2f);
            Ensure(Placement.SelectedTowerId.HasValue, "earned storm selected");
            yield return Still("02-storm-built-l1", 0);
            Click("Close Tower Button");
            yield return Hold(.15f);

            // 3. Earned Wave 4 combat: STORM direct electric charge + Intrinsic Storm chain on secondary target(s) + Enemy Inspector attribution.
            var stormTowerId = Battle.Simulation.State.Towers.Single(t => t.Coordinate == stormCell).Id;
            Click("Start Wave Button");
            var combatDeadline = Time.unscaledTimeAsDouble + 35;
            var sawShotAndIntrinsic = false;
            while (Time.unscaledTimeAsDouble < combatDeadline && Battle.Simulation.State.Phase == BattlePhase.Combat)
            {
                yield return End;
                var stormEffect = Battle.GetComponentsInChildren<ReactionEffectView>()
                    .FirstOrDefault(e => e.RemainingSeconds > 0 && e.Event.Kind == ReactionKind.Storm &&
                        e.Event.TriggerKind == ReactionTriggerKind.Intrinsic && e.Event.SourceTowerId == stormTowerId && e.HitCount > 0);
                if (stormEffect != null)
                {
                    var aliveEnemy = Battle.Simulation.State.Enemies
                        .Where(e => e.IsAlive && Battle.Presentation.GetMemory(e.Id)?.Storm?.Reaction.TriggerKind == ReactionTriggerKind.Intrinsic)
                        .OrderByDescending(e => e.Health)
                        .FirstOrDefault();
                    if (aliveEnemy != null && Inspector.Select(aliveEnemy.Id))
                    {
                        yield return End;
                        if (Inspector.SelectedEnemyId.HasValue && !string.IsNullOrEmpty(Inspector.Details))
                        {
                            sawShotAndIntrinsic = true;
                            Write("earned-inspector", Inspector.Details.Replace('\n', ' '));
                            SaveStill("03-storm-shot-intrinsic-chain-inspector");
                            Inspector.Close();
                            break;
                        }
                    }
                }
            }
            Ensure(sawShotAndIntrinsic, "earned storm shot + intrinsic chain + inspector captured");

            // Complete waves 4..6 naturally per earned.commands.json, then legally fund STORM L1 -> L2 (165g) in wave 7 prep.
            try
            {
                Time.timeScale = 6f;
                for (var wave = 4; wave <= 6; wave++)
                {
                    var waveStartTick = Battle.Simulation.State.Tick;
                    var castDone = false;
                    if (wave > 4) Click("Start Wave Button");
                    var deadline = Time.unscaledTimeAsDouble + 45;
                    while (Battle.Simulation.State.Phase == BattlePhase.Combat && Time.unscaledTimeAsDouble < deadline)
                    {
                        if (!castDone && wave == 5 && Battle.Simulation.State.Tick - waveStartTick >= 30)
                        {
                            Battle.Simulation.CastAbility(new CastAbilityCommand(Battle.Simulation.AbilityState.AbilityId,
                                new PathPosition(-3.500f, -2.0f), Battle.Simulation.State.WaveIndex, Battle.Simulation.State.Tick,
                                Battle.Simulation.AbilityState.NextCastSequence));
                            castDone = true;
                        }
                        else if (!castDone && wave == 6 && Battle.Simulation.State.Tick - waveStartTick >= 155)
                        {
                            Battle.Simulation.CastAbility(new CastAbilityCommand(Battle.Simulation.AbilityState.AbilityId,
                                new PathPosition(-0.950f, -2.0f), Battle.Simulation.State.WaveIndex, Battle.Simulation.State.Tick,
                                Battle.Simulation.AbilityState.NextCastSequence));
                            castDone = true;
                        }
                        yield return End;
                    }
                    Ensure(Battle.Simulation.State.Phase == BattlePhase.WaveComplete, $"earned wave {wave} complete");
                    yield return Hold(.15f);
                    if (wave == 6)
                    {
                        Time.timeScale = 1f;
                        yield return Hold(.15f);
                        Click("flame");
                        yield return Hold(.12f);
                        Click("Confirm Element Button");
                        yield return Hold(.15f);
                    }
                    Click("Next Wave Button");
                    yield return Hold(.25f);
                }
            }
            finally { Time.timeScale = origScale; }

            Ensure(Battle.Simulation.State.WaveIndex == 6 && Battle.Simulation.State.Phase == BattlePhase.Preparation, "earned wave 7 prep");
            Write("earned-wave7", $"wave7 prep gold={Battle.Simulation.State.Gold}, hp={Battle.Simulation.State.BaseHealth}, kills={Battle.Simulation.State.Kills}");
            var safeTick = Battle.Simulation.State.Tick;
            var safeGold = Battle.Simulation.State.Gold;

            // 4. Pause -> MainMenu -> Continue restores Wave 7 Preparation with earned STORM L1, then legally upgrade to L2 (165g).
            Click("Pause Button");
            yield return Hold(.25f);
            Click("Main Menu Button");
            yield return Hold(.35f);
            Click("Continue Button");
            yield return Hold(.4f);
            EnsureFocused();
            Ensure(Battle.Simulation.State.Phase == BattlePhase.Preparation &&
                Battle.Simulation.State.Tick == safeTick &&
                Battle.Simulation.State.Gold == safeGold, "earned continue restored");

            Tap(stormCell);
            yield return Hold(.18f);
            Ensure(Button("Upgrade Button").interactable, $"earned storm L2 affordable (gold={Battle.Simulation.State.Gold})");
            Click("Upgrade Button");
            yield return Hold(.25f);
            Ensure(Battle.Simulation.State.Towers.Single(t => t.Coordinate == stormCell).Level == 2, "earned storm upgraded to L2");
            yield return Still("04-storm-upgrade-l2", 0);

            // 5. Sell earned STORM L2, then Continue after reload.
            Click("Sell Button");
            yield return Hold(.2f);
            Click("Confirm Sell Button");
            yield return Hold(.25f);
            Click("Pause Button");
            yield return Hold(.2f);
            Click("Main Menu Button");
            yield return Hold(.35f);
            Click("Continue Button");
            yield return Hold(.4f);
            EnsureFocused();
            Ensure(Battle.Simulation.State.Towers.All(t => t.Coordinate != stormCell), "earned sell persisted across continue");
            yield return Still("05-storm-sell-continue", 0);
        }

        private BattleSimulation SetupAllOpenFixture(int gold, int waveIndex = 0)
        {
            EnsureFocused();
            var scenario = (BattleScenarioConfig)typeof(BattleSceneController).GetField("scenario", Flags).GetValue(Battle);
            var simulation = scenario.CreateHistoricalAllOpenSimulation();
            var checkpoint = simulation.ExportCheckpoint();
            checkpoint.gold = gold;
            checkpoint.waveIndex = waveIndex;
            simulation.RestoreCheckpoint(checkpoint);
            typeof(BattleSceneController).GetField("_simulation", Flags).SetValue(Battle, simulation);
            Battle.GetComponent<BattleCheckpointController>().Configure(null, simulation, "eight-wave-v1");
            Battle.ResetPresentation();
            return simulation;
        }

        private IEnumerator Fixture()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return Hold(.4f);
            var sim = SetupAllOpenFixture(30000, 0);
            Write("fixture", "explicit all-open high-gold sandbox on production Battle scene, camera, lighting and UI");

            // Full 6-family showcase: FLAME, TIDE, GALE, STONE, STEAM, STORM at L1, L2, and L3 (18 towers across 3 clean non-overlapping rows).
            string[] families = { "flame", "tide", "gale", "stone", "steam", "storm" };
            var l1Coords = new[] { new GridCoordinate(4, -4), new GridCoordinate(4, -3), new GridCoordinate(4, -2), new GridCoordinate(4, -1), new GridCoordinate(4, 0), new GridCoordinate(4, 1) };
            var l2Coords = new[] { new GridCoordinate(2, -4), new GridCoordinate(2, -3), new GridCoordinate(2, -2), new GridCoordinate(2, -1), new GridCoordinate(2, 0), new GridCoordinate(2, 1) };
            var l3Coords = new[] { new GridCoordinate(-4, 3), new GridCoordinate(-3, 3), new GridCoordinate(-2, 3), new GridCoordinate(-1, 3), new GridCoordinate(0, 3), new GridCoordinate(1, 3) };

            for (var i = 0; i < families.Length; i++)
            {
                Ensure(Battle.PlaceTower(new TowerDefinitionId(families[i]), l1Coords[i]).Success, $"fixture {families[i]} L1");
                Ensure(Battle.PlaceTower(new TowerDefinitionId(families[i]), l2Coords[i]).Success, $"fixture {families[i]} L2");
                Ensure(Battle.PlaceTower(new TowerDefinitionId(families[i]), l3Coords[i]).Success, $"fixture {families[i]} L3");
            }
            foreach (var coord in l2Coords.Concat(l3Coords))
                Ensure(Battle.UpgradeTower(sim.State.Towers.Single(t => t.Coordinate == coord).Id).Success, "fixture L2");
            foreach (var coord in l3Coords)
                Ensure(Battle.UpgradeTower(sim.State.Towers.Single(t => t.Coordinate == coord).Id).Success, "fixture L3");

            var storm1 = l1Coords[5];
            var storm2 = l2Coords[5];
            var storm3 = l3Coords[5];

            yield return Hold(.35f);
            yield return Still("01-all-six-families-l1-l2-l3", 0);

            Tap(storm1); yield return Hold(.2f); yield return Still("02-storm-l1-selected", 0); Click("Close Tower Button"); yield return Hold(.12f);
            Tap(storm2); yield return Hold(.2f); yield return Still("03-storm-l2-selected", 0); Click("Close Tower Button"); yield return Hold(.12f);
            Tap(storm3); yield return Hold(.2f); yield return Still("04-storm-l3-selected", 0); Click("Close Tower Button"); yield return Hold(.12f);

            // Direct STORM shot + actual Storm chain on additional targets + Enemy Inspector attribution in live combat.
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return Hold(.35f);
            var shotSim = SetupAllOpenFixture(20000, 2); // Wave 3 (7 Shades) for reliable multi-hop Storm chain + Inspector
            Ensure(Battle.PlaceTower(new TowerDefinitionId("storm"), new GridCoordinate(-2, -1)).Success, "shot storm L1");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("storm"), new GridCoordinate(1, 0)).Success, "shot storm L2");
            var s2 = shotSim.State.Towers.Single(t => t.Coordinate == new GridCoordinate(1, 0)).Id;
            Ensure(Battle.UpgradeTower(s2).Success, "shot storm L2 up");
            yield return Hold(.2f);
            Click("Start Wave Button");

            var shotDeadline = Time.unscaledTimeAsDouble + 25;
            var gotShot = false;
            while (Time.unscaledTimeAsDouble < shotDeadline && Battle.Simulation.State.Phase == BattlePhase.Combat)
            {
                yield return End;
                var hasStormFlying = Enumerable.Range(0, HybridProjectilePool.Capacity)
                    .Any(i => { var v = Battle.HybridProjectiles.GetView(i); return v.Remaining > 0 && v.Kind == HybridShotKind.Storm; });
                var stormEffect = Battle.GetComponentsInChildren<ReactionEffectView>()
                    .FirstOrDefault(e => e.RemainingSeconds > 0 && e.Event.Kind == ReactionKind.Storm &&
                        e.Event.TriggerKind == ReactionTriggerKind.Intrinsic && e.HitCount > 0);
                if (hasStormFlying && stormEffect != null)
                {
                    var aliveEnemy = Battle.Simulation.State.Enemies.FirstOrDefault(e =>
                        e.IsAlive && Battle.Presentation.GetMemory(e.Id)?.Storm?.Reaction.TriggerKind == ReactionTriggerKind.Intrinsic);
                    if (aliveEnemy != null)
                    {
                        Inspector.Select(aliveEnemy.Id);
                        yield return End;
                        gotShot = true;
                        Write("fixture-inspector", Inspector.Details.Replace('\n', ' '));
                        SaveStill("05-storm-shot-chain-inspector");
                        Inspector.Close();
                        break;
                    }
                }
            }
            Ensure(gotShot, "fixture storm shot + chain + inspector");

            // Dense combat with Shade + Rift Warden (Wave 8) passing behind/in front of STORM L1-L3 + TIDE/GALE/FLAME/STONE with HP + 2 status badges + occlusion.
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return Hold(.4f);
            EnsureFocused();
            var scenario = (BattleScenarioConfig)typeof(BattleSceneController).GetField("scenario", Flags).GetValue(Battle);
            var bossSim = scenario.CreateSimulation();
            var cp = bossSim.ExportCheckpoint();
            cp.gold = 20000;
            cp.waveIndex = 7; // Wave 8: Shade + Rift Warden
            cp.elementProgression.startResonanceId = "gale";
            cp.elementProgression.choicesEarned = 2;
            cp.elementProgression.choicesSpent = 2;
            cp.elementProgression.spentChoices = new[]
            {
                new SpentElementChoiceCheckpoint { choiceId = "after-wave-3", elementId = "tide" },
                new SpentElementChoiceCheckpoint { choiceId = "after-wave-6", elementId = "flame" }
            };
            cp.elementProgression.unlockedElementIds = new[] { "flame", "tide", "gale" };
            cp.elementProgression.pendingChoiceId = "none";
            bossSim.RestoreCheckpoint(cp);
            typeof(BattleSceneController).GetField("_simulation", Flags).SetValue(Battle, bossSim);
            Battle.GetComponent<BattleCheckpointController>().Configure(null, bossSim, scenario.ScenarioContentId);
            Battle.ResetPresentation();
            Write("fixture-dense", "explicit wave-8 dense/boss fixture on production Battle scene");

            Ensure(Battle.PlaceTower(new TowerDefinitionId("storm"), new GridCoordinate(-1, 0)).Success, "dense storm L1");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("storm"), new GridCoordinate(1, 0)).Success, "dense storm L2");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("storm"), new GridCoordinate(1, 1)).Success, "dense storm L3");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("flame"), new GridCoordinate(-1, -1)).Success, "dense flame");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("tide"), new GridCoordinate(2, -1)).Success, "dense tide");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("gale"), new GridCoordinate(-2, -1)).Success, "dense gale");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("steam"), new GridCoordinate(2, 0)).Success, "dense steam");
            Ensure(Battle.UpgradeTower(bossSim.State.Towers.Single(t => t.Coordinate == new GridCoordinate(1, 0)).Id).Success, "dense storm L2 up");
            var s3Id = bossSim.State.Towers.Single(t => t.Coordinate == new GridCoordinate(1, 1)).Id;
            Ensure(Battle.UpgradeTower(s3Id).Success && Battle.UpgradeTower(s3Id).Success, "dense storm L3 up");
            yield return Hold(.25f);
            Click("Start Wave Button");

            var denseDeadline = Time.unscaledTimeAsDouble + 35;
            var gotDense = false;
            var origScale = Time.timeScale;
            try
            {
                Time.timeScale = 2f;
                while (Time.unscaledTimeAsDouble < denseDeadline && Battle.Simulation.State.Phase == BattlePhase.Combat)
                {
                    yield return End;
                    var enemies = Battle.Simulation.State.Enemies;
                    var boss = enemies.FirstOrDefault(e => e.Definition.Id.Value == BossHudController.BossId);
                    var hasTwoBadges = enemies.Any(e => e.Statuses.Count >= 2);
                    if (boss != null && boss.DistanceAlongPath >= 2.2f && hasTwoBadges)
                    {
                        Time.timeScale = 1f;
                        yield return End;
                        gotDense = true;
                        SaveStill("06-dense-combat-occlusion-boss");
                        break;
                    }
                }
            }
            finally { Time.timeScale = origScale; }
            Ensure(gotDense, "dense combat with boss + multi-status captured");
            MeasureStormAllocations();
        }

        private IEnumerator Video()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return Hold(.4f);
            SetupAllOpenFixture(20000, 0);
            Write("video-fixture", "continuous Play Mode recording: idle, Upgrade L1->L2->L3, real combat shot/impact/Storm chain, Pause, Resume");

            var stormCell = new GridCoordinate(-1, 0);
            var flameCell = new GridCoordinate(-1, -1);
            var tideCell = new GridCoordinate(-1, 1);
            var galeCell = new GridCoordinate(1, 0);
            var stoneCell = new GridCoordinate(1, 1);
            var steamCell = new GridCoordinate(2, 0);
            Ensure(Battle.PlaceTower(new TowerDefinitionId("flame"), flameCell).Success, "video flame");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("tide"), tideCell).Success, "video tide");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("gale"), galeCell).Success, "video gale");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("stone"), stoneCell).Success, "video stone");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("steam"), steamCell).Success, "video steam");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("storm"), stormCell).Success, "video storm");
            yield return Hold(.3f);

            StartVideo();
            _marker = "idle-L1";
            yield return Hold(2.0f);

            _marker = "upgrade-L2";
            Tap(stormCell);
            yield return Hold(.35f);
            Click("Upgrade Button");
            yield return Hold(1.4f);

            _marker = "upgrade-L3";
            Click("Upgrade Button");
            yield return Hold(1.4f);
            Click("Close Tower Button");
            yield return Hold(.35f);

            _marker = "combat-shot-chain";
            Click("Start Wave Button");
            yield return Hold(4.0f);

            _marker = "pause";
            Click("Pause Button");
            var pausedTick = Battle.Simulation.State.Tick;
            yield return Hold(1.6f);
            Ensure(Battle.Simulation.State.Tick == pausedTick, "video pause froze tick");

            _marker = "resume";
            EnsureFocused(resumeIfPaused: false);
            Click("Resume Button");
            yield return Hold(2.2f);
            Ensure(Battle.Simulation.State.Tick > pausedTick, "video resume advanced combat");

            yield return StopVideo();
        }

        private IEnumerator Profiles()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return Hold(.4f);
            var sim = SetupAllOpenFixture(20000, 0);
            Write("profiles", "four screen profiles with STORM L1/L2/L3, FLAME, TIDE, GALE, STONE, STEAM and selected footprint");

            var storm1 = new GridCoordinate(2, 1);
            var storm2 = new GridCoordinate(-1, 0);
            var storm3 = new GridCoordinate(-4, 1);
            var flame = new GridCoordinate(2, -3);
            var tide = new GridCoordinate(2, -2);
            var gale = new GridCoordinate(2, -1);
            var stone = new GridCoordinate(2, 0);
            var steam = new GridCoordinate(-1, 1);
            Ensure(Battle.PlaceTower(new TowerDefinitionId("flame"), flame).Success, "profile flame");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("tide"), tide).Success, "profile tide");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("gale"), gale).Success, "profile gale");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("stone"), stone).Success, "profile stone");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("steam"), steam).Success, "profile steam");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("storm"), storm1).Success, "profile storm1");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("storm"), storm2).Success, "profile storm2");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("storm"), storm3).Success, "profile storm3");
            Ensure(Battle.UpgradeTower(sim.State.Towers.Single(t => t.Coordinate == storm2).Id).Success, "profile storm2 L2");
            var id3 = sim.State.Towers.Single(t => t.Coordinate == storm3).Id;
            Ensure(Battle.UpgradeTower(id3).Success && Battle.UpgradeTower(id3).Success, "profile storm3 L3");

            foreach (var (width, height, dpr, side, bottom, label) in new[]
                     {
                         (1600, 900, 1, 0, 0, "baseline-1600x900"),
                         (1136, 640, 2, 0, 0, "narrow-1136x640"),
                         (2556, 1179, 3, 132, 63, "modern-2556x1179"),
                         (2048, 1536, 2, 0, 40, "ipad-2048x1536")
                     })
            {
                ConfigureGameView(width, height);
                _sideInset = side;
                _bottomInset = bottom;
                yield return Hold(.5f);
                Ensure(Screen.width == width && Screen.height == height, label + " dimensions");
                Tap(storm2);
                yield return Hold(.2f);
                yield return Still(label, 0);
                Click("Close Tower Button");
                yield return Hold(.15f);
            }
        }

        private void MeasureStormAllocations()
        {
            var view = FindFirstObjectByType<InkStormView>();
            if (view == null) return;
            view.Advance(0.016f);
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 1000; i++) view.Advance(0.016f);
            var idleAlloc = GC.GetAllocatedBytesForCurrentThread() - before;
            before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 1000; i++)
            {
                view.Aim(view.transform.position + ((i & 1) == 0 ? Vector3.right : Vector3.left));
                view.Recoil();
                view.Advance(0.016f);
            }
            var shotAlloc = GC.GetAllocatedBytesForCurrentThread() - before;
            Write("storm-allocations", $"1000 idle={idleAlloc}; 1000 shot={shotAlloc}");
        }

        private void Tap(GridCoordinate cell)
        {
            var center = Battle.Simulation.Grid.Map.GetCellCenter(cell);
            var screen = (Vector2)Camera.main.WorldToScreenPoint(new Vector3(center.X, 0, center.Y));
            Raycast(screen);
            Ensure(Hits.Count == 0, $"world ray unoccluded at {cell} {screen}");
            Placement.DispatchPointer(screen, 170, TouchPhase.Began);
            Placement.DispatchPointer(screen, 170, TouchPhase.Ended);
            Write("world", $"{cell}\t{screen}\t{Placement.SelectedTowerId}\t{Overlay.AvailableMarkCount}");
        }

        private static void Raycast(Vector2 position)
        {
            Canvas.ForceUpdateCanvases();
            Hits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, Hits);
        }

        private IEnumerator Hold(float seconds)
        {
            var until = Time.unscaledTimeAsDouble + seconds;
            while (Time.unscaledTimeAsDouble < until) yield return End;
        }

        private IEnumerator Still(string name, float hold)
        {
            yield return null;
            yield return Hold(.14f);
            yield return End;
            SaveStill(name);
            yield return Hold(hold);
        }

        private void SaveStill(string name)
        {
            _marker = name;
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(_folder, name + ".png"), image.EncodeToPNG());
            Destroy(image);
            Write("png", $"{name}\t{Screen.width}x{Screen.height}\t{FindFirstObjectByType<BattleHudSafeArea>().AppliedArea}");
        }

        private static Button Button(string name) =>
            FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(button => button.name == name);

        private void Click(string name)
        {
            Canvas.ForceUpdateCanvases();
            var button = Button(name);
            Ensure(button.isActiveAndEnabled && button.interactable, "active button " + name);
            var rect = (RectTransform)button.transform;
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)),
                button = PointerEventData.InputButton.Left
            };
            Hits.Clear();
            EventSystem.current.RaycastAll(pointer, Hits);
            Ensure(Hits.Count > 0 && Hits[0].gameObject == button.gameObject, "raycast " + name);
            pointer.pointerCurrentRaycast = Hits[0];
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            Write("tap", $"{name}\t{pointer.position}");
        }

        private void LateUpdate()
        {
            if (_sideInset == 0 && _bottomInset == 0) return;
            var safe = FindFirstObjectByType<BattleHudSafeArea>();
            if (safe == null) return;
            var size = new Vector2(Screen.width, Screen.height);
            var rectangle = new Rect(_sideInset, _bottomInset, size.x - _sideInset * 2, size.y - _bottomInset);
            ApplyArea.Invoke(safe, new object[] { rectangle, size, 1f });
        }

        private void StartVideo()
        {
            _videoTarget = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32);
            _videoTarget.Create();
            _videoBytes = new byte[Width * Height * 4];
            _encoder = new Process
            {
                StartInfo = new ProcessStartInfo(Environment.GetEnvironmentVariable("VEILWARD_CAPTURE_FFMPEG") ?? "/opt/homebrew/bin/ffmpeg",
                    $"-hide_banner -loglevel error -y -f rawvideo -pix_fmt rgba -video_size {Width}x{Height} -framerate {Fps} -i pipe:0 " +
                    $"-threads 3 -c:v libx264 -preset veryfast -crf 21 -pix_fmt yuv420p -movflags +faststart \"{Path.Combine(_folder, "gameview.mp4")}\"")
                {
                    UseShellExecute = false,
                    RedirectStandardInput = true
                }
            };
            Ensure(_encoder.Start(), "FFmpeg started");
            _record = true;
            StartCoroutine(RecordFrames());
        }

        private IEnumerator RecordFrames()
        {
            var next = Time.unscaledTimeAsDouble;
            while (_record && !_videoFailed)
            {
                yield return End;
                if (!_record) yield break;
                var now = Time.unscaledTimeAsDouble;
                if (_pending || now < next) continue;
                var copies = Math.Min(Fps, (int)((now - next) * Fps) + 1);
                next += copies / (double)Fps;
                ScreenCapture.CaptureScreenshotIntoRenderTexture(_videoTarget);
                _pending = true;
                AsyncGPUReadback.Request(_videoTarget, 0, TextureFormat.RGBA32, request =>
                {
                    _pending = false;
                    if (request.hasError) { _videoFailed = true; return; }
                    request.GetData<byte>().CopyTo(_videoBytes);
                    for (var i = 0; i < copies; i++)
                        _encoder.StandardInput.BaseStream.Write(_videoBytes, 0, _videoBytes.Length);
                });
                for (var i = 0; i < copies; i++) Write("frame", $"{_frames++}\t{_marker}");
            }
        }

        private IEnumerator StopVideo()
        {
            _record = false;
            while (_pending) yield return null;
            _encoder.StandardInput.Close();
            Ensure(_encoder.WaitForExit(8000) && _encoder.ExitCode == 0 && !_videoFailed && _frames > 0, "video encoded");
        }

        private void Write(string kind, string details)
        {
            var battle = Battle;
            var state = battle != null ? battle.Simulation?.State : null;
            _receipt.WriteLine($"{kind}\t{Time.unscaledTimeAsDouble:F4}\t{state?.Phase}\t{state?.Tick}\t" +
                $"{state?.Gold}\t{state?.BaseHealth}\t{state?.Kills}\t{details}");
        }

        private void OnDestroy()
        {
            _record = false;
            _receipt?.Dispose();
            if (_encoder != null)
            {
                if (!_encoder.HasExited) _encoder.StandardInput.Close();
                _encoder.Dispose();
            }
            if (_videoTarget != null)
            {
                _videoTarget.Release();
                Destroy(_videoTarget);
            }
            MainMenuController.CheckpointStoreFactory = null;
            RestoreQuality();
        }

        private static void ConfigureGameView(int width, int height)
        {
            var assembly = typeof(UnityEditor.Editor).Assembly;
            var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
            var sizes = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
            var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { sizesType.GetProperty("currentGroupType").GetValue(sizes) });
            var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"),
                new[] { Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), (object)width, height, $"Storm {width}×{height}" });
            var groupType = group.GetType();
            groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
            var view = EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
            view.GetType().GetProperty("selectedSizeIndex", Flags).SetValue(view, (int)groupType.GetMethod("GetTotalCount").Invoke(group, null) - 1);
            view.Focus();
        }

        private static void Ensure(bool condition, string step)
        {
            if (!condition)
            {
                Directory.CreateDirectory(Path.GetFullPath("TestResults/ART117/capture"));
                File.WriteAllText(Path.GetFullPath("TestResults/ART117/capture/failed.txt"), step + "\n");
                throw new InvalidOperationException("ART.REWORK.1e capture: " + step);
            }
        }
    }
}
#endif
