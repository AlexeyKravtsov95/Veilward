#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Veilward.Application;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;
using Object = UnityEngine.Object;

namespace Veilward.Tests.PlayMode
{
    public sealed partial class HybridPanelTests
    {
        private static readonly string[] MountainTour =
        {
            "eight-wave-ability-boss-v8", "bridge-between-islands-v7", "observatory-v7", "wind-garden-v5",
            "mist-terraces-v5", "moonlit-ruins-v5", "storm-pass-v5", "sunken-archive-v5"
        };

        private static string MountainChoice(int map) =>
            map == 5 ? Blessing.Sight : map == 6 ? Blessing.Gift : Blessing.Seal;

        [UnityTest, Timeout(360000)]
        public IEnumerator MountainIslands()
        {
            UiStrings.SetLanguage(UiLanguage.Russian);
            var progress = new CampaignProgressStore(_root);
            Assert.That(progress.TryUnlockObservatory());
            foreach (var id in MountainTour.Take(7)) Assert.That(progress.TryRecordVictory(id, 3));
            var output = Environment.GetEnvironmentVariable("VEILWARD_MOUNTAINS");
            if (string.IsNullOrEmpty(output)) yield return VisitMountains(null);
            else yield return CampaignMenuTestUi.AtGameViewSizes(aspect => VisitMountains(Path.Combine(output, aspect)));
        }

        // Два отдельных процесса с VEILWARD_MOUNTAIN_COLD=write и read либо один обычный прогон.
        [UnityTest, Timeout(120000)]
        public IEnumerator MountainColdSlots()
        {
            var stage = Environment.GetEnvironmentVariable("VEILWARD_MOUNTAIN_COLD");
            var directory = stage is "write" or "read" ? Path.GetFullPath("TestResults/MAP2/cold") : _root;
            for (int map = 5; map <= 7; map++)
            {
                var id = MountainTour[map - 1];
                var choice = MountainChoice(map);
                var pending = Path.Combine(directory, map + "-pending");
                var accepted = Path.Combine(directory, map + "-accepted");
                if (stage != "read")
                {
                    Assert.That(new TutorialProgressStore(pending).TryWrite(TutorialProgress.Skipped));
                    var original = new WaveCheckpointStore(pending);
                    BattleSessionContext.SetNewGame(original, id);
                    yield return SceneManager.LoadSceneAsync("Battle");
                    yield return null;
                    var b = Battle;
                    b.OpeningFoxBanner.Dismiss();
                    var sim = b.Simulation;
                    // Покупки HYBRID.3 первых трёх волн без подмены старта и выдачи золота.
                    var cells = map switch
                    {
                        5 => new[] { (3,0), (4,0), (4,1), (-2,0), (-4,0) },
                        6 => new[] { (3,-1), (-1,1), (2,0), (2,-1), (4,-1), (0,0) },
                        _ => new[] { (1,0), (-2,0), (-1,0), (1,-1), (2,-1) }
                    };
                    var previous = Time.timeScale;
                    Time.timeScale = 0;
                    try
                    {
                        for (int wave = 0, index = 0; wave < 3; wave++)
                        {
                            while (index < cells.Length)
                            {
                                var (x,z) = cells[index];
                                if (!b.PlaceTower(new TowerDefinitionId(index % 2 == 0 ? "gale" : "stone"),
                                    new GridCoordinate(x,z)).Success) break;
                                index++;
                            }
                            if (wave == 2) Assert.That(index, Is.EqualTo(cells.Length));
                            Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                            b.FreezePresentationClock();
                            b.AdvanceFrame(0);
                            for (int tick = 0; tick < 1400 && sim.State.Phase == BattlePhase.Combat; tick++)
                            {
                                if (sim.WaveElapsedTicks >= 120 && sim.AbilityState.CooldownRemainingTicks == 0 &&
                                    sim.State.Enemies.Count > 0)
                                {
                                    var first = sim.State.Enemies.OrderByDescending(e => e.DistanceAlongPath).First();
                                    var seal = b.GetComponent<AbilityController>();
                                    Assert.That(seal.BeginPreview());
                                    Assert.That(seal.SelectTarget(sim.Path.GetPosition(first.DistanceAlongPath)));
                                    Assert.That(seal.ConfirmPreview());
                                    seal.DispatchIntent();
                                    Assert.That(seal.LastCast?.Succeeded, Is.True);
                                }
                                b.AdvanceFrame(1f / SimulationTiming.TicksPerSecond);
                                if (stage == "write" && wave == 2 && tick == 199)
                                    yield return Snapshot(pending, "regular");
                            }
                            Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
                            if (wave < 2) Assert.That(b.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
                        }
                    }
                    finally { Time.timeScale = previous; }
                    yield return null;
                    Assert.That(sim.BlessingState, Is.EqualTo(BlessingPhase.Pending));
                    Assert.That(new TutorialProgressStore(accepted).TryWrite(TutorialProgress.Skipped));
                    File.Copy(original.PrimaryPath, new WaveCheckpointStore(accepted).PrimaryPath, true);
                    yield return ThroughMenu(accepted);
                    yield return null;
                    Button("Blessing " + choice).onClick.Invoke();
                    Button("Accept Blessing").onClick.Invoke();
                    Assert.That(Battle.Simulation.ActiveBlessing, Is.EqualTo(choice));
                    if (stage == "write") continue;
                }
                yield return ThroughMenu(pending);
                Assert.That(Battle.Simulation.Blessings.ContentId, Is.EqualTo(id));
                Assert.That(Battle.Simulation.BlessingState, Is.EqualTo(BlessingPhase.Pending));
                Assert.That(Battle.Simulation.State.WaveIndex, Is.EqualTo(2));
                int gold = Battle.Simulation.State.Gold;
                yield return ThroughMenu(accepted);
                var restored = Battle.Simulation;
                Assert.That(restored.Blessings.ContentId, Is.EqualTo(id));
                Assert.That(restored.ActiveBlessing, Is.EqualTo(choice));
                Assert.That(restored.State.Gold, Is.EqualTo(gold + (map == 6 ? Blessing.Gold : 0)));
                Assert.That(Battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator MountainVictoryButtonsRestartWithCurrentRules()
        {
            for (int map = 5; map <= 7; map++)
            {
                yield return Load(MountainTour[map - 1]);
                foreach (bool next in new[] { false, true })
                {
                    var b = Battle;
                    var sim = b.Simulation;
                    b.OpeningFoxBanner.Dismiss();
                    SetPending(sim);
                    Assert.That(sim.AcceptBlessing(sim.PendingBlessing, MountainChoice(map)));
                    Assert.That(b.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
                    // Нужна победа в живой сцене с активным бонусом, чтобы проверить сброс после обеих кнопок.
                    var cp = sim.ExportCheckpoint();
                    cp.waveIndex = sim.Waves.Count - 1;
                    var cells = OpenCells(sim);
                    var types = new[] { new TowerDefinitionId("gale"), new TowerDefinitionId("stone") };
                    cp.gold = cells.Select((_, i) => sim.TowerCatalog.Get(types[i % 2]).Levels.Take(2)
                        .Sum(level => level.Price)).Sum();
                    sim.RestoreCheckpoint(cp);
                    for (int i = 0; i < cells.Length; i++)
                    {
                        Assert.That(b.PlaceTower(types[i % 2], cells[i]).Success);
                        Assert.That(b.UpgradeTower(sim.State.Towers.Last().Id).Success);
                    }
                    Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                    for (int t = 0; t < 1400 && sim.State.Phase == BattlePhase.Combat; t++)
                        b.AdvanceFrame(1f / SimulationTiming.TicksPerSecond);
                    Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.Victory), MountainTour[map - 1]);
                    yield return null;
                    var action = Button(next ? "Next Mission Button" : "Retry Battle Button");
                    Assert.That(action.isActiveAndEnabled && action.interactable);
                    action.onClick.Invoke();
                    yield return null;
                    yield return null;
                    var fresh = Battle.Simulation;
                    Assert.That(fresh.Blessings.ContentId, Is.EqualTo(CampaignCatalog.Latest(MountainTour[next ? map : map - 1])));
                    Assert.That(fresh.State.Phase, Is.EqualTo(BattlePhase.Preparation));
                    Assert.That(fresh.State.WaveIndex, Is.Zero);
                    Assert.That(fresh.State.Towers, Is.Empty);
                    Assert.That(fresh.BlessingState, Is.EqualTo(BlessingPhase.Before));
                    Assert.That(fresh.ActiveBlessing, Is.Null);
                }
            }
        }

        private IEnumerator VisitMountains(string directory)
        {
            var returning = false;
            foreach (int map in new[] { 1, 2, 3, 4, 5, 6, 7, 8, 1 })
            {
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return null;
                Object.FindFirstObjectByType<MainMenuController>().ConfigureStore(new WaveCheckpointStore(_root));
                CampaignMenuTestUi.Open();
                var view = CampaignMenuTestUi.View;
                Assert.That(view.MissionCount, Is.EqualTo(10));
                Assert.That(view.Node(map - 1).Button.gameObject.activeInHierarchy);
                if (map == 7) yield return Snapshot(directory, "menu");
                CampaignMenuTestUi.Start(map - 1);
                yield return null;
                yield return null;
                var b = Battle;
                var pause = b.GetComponent<BattlePauseController>();
                pause.OnApplicationFocus(true);
                if (pause.CanResume) pause.Resume();
                b.OpeningFoxBanner.Dismiss();
                yield return null;
                var sim = b.Simulation;
                Assert.That(sim.Blessings.ContentId, Is.EqualTo(CampaignCatalog.Latest(MountainTour[map - 1])));
                Assert.That(sim.ActiveBlessing, Is.Null);
                Assert.That(Object.FindObjectsByType<SealHeartView>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
                Assert.That(Object.FindObjectsByType<SpawnPortalView>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
                var landscapes = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                    .Where(r => r.enabled && r.sharedMaterial && r.sharedMaterial.HasProperty("_BaseMap") && r.sharedMaterial.mainTexture)
                    .Select(r => r.sharedMaterial.mainTexture.name)
                    .Where(n => n is "TerracesSky" or "RuinsSky" or "PassSky").ToArray();
                var sky = map switch { 5 => "TerracesSky", 6 => "RuinsSky", 7 => "PassSky", _ => null };
                Assert.That(landscapes, Is.EqualTo(sky == null ? Array.Empty<string>() : new[] { sky }));
                var path = directory == null ? null : Path.Combine(directory, map == 1 && returning ? "return" : map.ToString());
                yield return Snapshot(path, "start");
                if (path != null && (map == 1 || map >= 5 && map <= 7))
                    yield return MountainProfile(b.ActiveEnvironment, path, "start");
                if (map == 1) returning = true;
                if (map == 2 && path != null) yield return FillField(path, b, OpenCells(sim));
                if (map < 5 || map > 7) continue;
                var cells = OpenCells(sim);
                Assert.That(cells.Length, Is.EqualTo(map == 5 ? 67 : map == 6 ? 58 : 26));
                if (path != null) RecordMap(path, b, cells);
                yield return FillField(path, b, cells);
                yield return MountainWave(map, path);
                if (path == null) continue;
                yield return Approach(map, path);
                yield return MountainHybrids(map, path, cells);
            }
        }

        private static GridCoordinate[] OpenCells(BattleSimulation sim)
        {
            var map = sim.Grid.Map;
            return (from x in Enumerable.Range(map.Origin.X, map.Width)
                    from z in Enumerable.Range(map.Origin.Y, map.Height)
                    let cell = new GridCoordinate(x, z)
                    where sim.Grid.GetState(cell) == GridCellState.Available
                    orderby x*x + z*z
                    select cell).ToArray();
        }

        private IEnumerator MountainWave(int map, string path)
        {
            var id = MountainTour[map - 1];
            yield return Load(id);
            SetPending(Battle.Simulation);
            yield return null;
            yield return null;
            var choice = MountainChoice(map);
            var gold = Battle.Simulation.State.Gold;
            var card = Button("Blessing " + choice);
            using (var touch = new SyntheticTouchscreen())
            {
                yield return touch.Tap(Battle, Center(card), 1);
                Assert.That(Placement.HasSelection, Is.False);
                yield return Snapshot(path, "choice");
                yield return touch.Tap(Battle, Center(Button("Accept Blessing")), 2);
            }
            Assert.That(Battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            yield return ThroughMenu(_root);
            var sim = Battle.Simulation;
            Assert.That(sim.ActiveBlessing, Is.EqualTo(choice));
            Assert.That(sim.State.Gold, Is.EqualTo(gold + (map == 6 ? Blessing.Gold : 0)));
            Assert.That(sim.Blessings.ContentId, Is.EqualTo(id));
            if (path == null) yield break;
            yield return Snapshot(path, "continued");
            var cp = sim.ExportCheckpoint();
            cp.waveIndex = 5;
            cp.gold = map == 7 ? 515 : 500;
            if (map == 6) yield return WardenFall(path, cp);
            for (int speed = 1; speed <= 2; speed++)
            {
                yield return Load(id);
                var b = Battle;
                b.Simulation.RestoreCheckpoint(cp);
                b.OpeningFoxBanner.Dismiss();
                var positions = map switch
                {
                    5 => new[] { (-4,0), (-2,2), (3,0), (4,1) },
                    6 => new[] { (-4,0), (-2,1), (2,-1), (4,0) },
                    _ => new[] { (-2,0), (1,0), (2,-1), (4,-1) }
                };
                int index = 0;
                foreach (var (x,z) in positions)
                    Assert.That(b.PlaceTower(new TowerDefinitionId(new[] { "flame","tide","gale","stone" }[index++]),
                        new GridCoordinate(x,z)).Success);
                if (map == 7)
                {
                    Assert.That(b.UpgradeTower(b.Simulation.State.Towers[1].Id).Success);
                    Assert.That(Placement.TrySelectCell(new GridCoordinate(1,0)));
                    Option(2).onClick.Invoke();
                    Assert.That(Confirm.interactable);
                    Confirm.onClick.Invoke();
                }
                yield return null;
                if (speed == 1) yield return Snapshot(path, "defense");
                yield return RecordMountainFight(b, path, map, speed);
            }
        }

        private IEnumerator WardenFall(string path, BattleCheckpoint cp)
        {
            yield return Load(MountainTour[5]);
            var b = Battle;
            cp.gold = 1200;
            b.Simulation.RestoreCheckpoint(cp);
            cp.gold = 500;
            // Расстановка LongFire из MoonlitRuinsMissionPlayModeTests на актуальных правилах.
            foreach (var (x,z,stone) in new[] { (-5,0,false), (-4,0,false), (-2,0,false), (-2,1,false),
                         (0,1,false), (-1,1,true), (2,-1,true), (0,0,true), (4,0,false), (3,-1,true), (4,2,false) })
                Assert.That(b.PlaceTower(new TowerDefinitionId(stone ? "stone" : "gale"), new GridCoordinate(x,z)).Success);
            yield return null;
            var previous = Time.timeScale;
            Time.timeScale = 0;
            try
            {
                Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                b.FreezePresentationClock();
                b.AdvanceFrame(0);
                var state = b.Simulation.State;
                EnemyState boss = null;
                for (int tick = 1; tick <= 900 && state.Phase == BattlePhase.Combat; tick++)
                {
                    b.AdvanceFrame(1f / SimulationTiming.TicksPerSecond);
                    boss ??= state.Enemies.FirstOrDefault(e => e.Definition.Id.Value == BossHudController.BossId);
                    if (boss == null || boss.IsAlive) continue;
                    Assert.That(state.Phase, Is.EqualTo(BattlePhase.Combat));
                    Assert.That(state.Enemies.Any(e => e.IsAlive && e.Definition.Id.Value == BattleScenarioConfig.FlyerId));
                    yield return Snapshot(path, "warden-fell");
                    yield break;
                }
                Assert.Fail("Страж не погиб в отведённое время");
            }
            finally { Time.timeScale = previous; }
        }

        private static IEnumerator RecordMountainFight(BattleSceneController b, string path, int map, int speed)
        {
            var frames = Environment.GetEnvironmentVariable("VEILWARD_MOUNTAIN_CLIP");
            var previous = Time.timeScale;
            Time.timeScale = 0;
            try
            {
                Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                if (speed == 2) Assert.That(b.TryToggleBattleSpeed());
                b.FreezePresentationClock();
                b.AdvanceFrame(0);
                for (int tick = speed; tick <= 360; tick += speed)
                {
                    b.AdvanceFrame(1f / SimulationTiming.TicksPerSecond);
                    Assert.That(b.Simulation.State.Tick, Is.EqualTo(tick));
                    if (speed == 1 && tick == 180)
                    {
                        var pause = b.GetComponent<BattlePauseController>();
                        pause.Pause();
                        b.AdvanceFrame(.1f);
                        Assert.That(b.Simulation.State.Tick, Is.EqualTo(tick));
                        Assert.That(pause.Resume());
                        b.AdvanceFrame(0);
                    }
                    if (map == 7 && tick == 210)
                    {
                        var seal = b.GetComponent<AbilityController>();
                        Assert.That(seal.BeginPreview());
                        Assert.That(seal.SelectTarget(new PathPosition(-2,1)));
                        Assert.That(seal.ConfirmPreview());
                        seal.DispatchIntent();
                        Assert.That(seal.LastCast?.Succeeded, Is.True);
                    }
                    if (speed == 1 && !string.IsNullOrEmpty(frames) && Screen.height == 720 && tick >= 123 && tick % 3 == 0)
                        yield return Snapshot(Path.Combine(frames, map.ToString()), $"{(tick - 120) / 3:000}");
                    if (tick is 6 or 16 or 30 or 216 or 270 or 360)
                        yield return Snapshot(path, speed == 1 ? $"wave{tick}" : $"fast{tick}");
                    if (speed == 1 && tick == 270) yield return MountainProfile(b.ActiveEnvironment, path, "combat");
                }
            }
            finally { Time.timeScale = previous; }
        }

        private IEnumerator Approach(int map, string path)
        {
            yield return Load(MountainTour[map - 1]);
            var b = Battle;
            var sim = b.Simulation;
            var cp = sim.ExportCheckpoint();
            if (map == 5) cp.waveIndex = 2;
            if (map == 6)
            {
                SetPending(sim);
                Assert.That(sim.AcceptBlessing(sim.PendingBlessing, Blessing.Gift));
                Assert.That(b.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
                cp = sim.ExportCheckpoint();
                cp.waveIndex = 5;
            }
            sim.RestoreCheckpoint(cp);
            b.OpeningFoxBanner.Dismiss();
            yield return null;
            if (map == 5) yield return Snapshot(path, "hint");
            var previous = Time.timeScale;
            Time.timeScale = 0;
            try
            {
                Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                b.FreezePresentationClock();
                b.AdvanceFrame(0);
                bool turn = false, finish = false, overtake = false;
                for (int tick = 1; tick <= 1100 && sim.State.Phase == BattlePhase.Combat; tick++)
                {
                    b.AdvanceFrame(1f / SimulationTiming.TicksPerSecond);
                    if (map == 5 && tick == 105) yield return Snapshot(path, "flight");
                    var first = sim.State.Enemies.OrderByDescending(e => e.DistanceAlongPath).FirstOrDefault();
                    if (first == null) continue;
                    if (map == 6 && !overtake && first.Definition.Id.Value == BattleScenarioConfig.FlyerId)
                    {
                        yield return Snapshot(path, "overtake");
                        overtake = true;
                    }
                    float remaining = sim.Path.TotalLength - first.DistanceAlongPath;
                    if (!turn && remaining < 2.15f) { turn = true; yield return Snapshot(path, "turn"); }
                    if (!finish && remaining < .55f) { finish = true; yield return Snapshot(path, "finish"); }
                    if (!b.SealHeart.IsLeakPulseActive) continue;
                    yield return Snapshot(path, "leak");
                    break;
                }
                Assert.That(turn && finish && b.SealHeart.LeakPulseCount > 0);
                if (map == 6) Assert.That(overtake);
            }
            finally { Time.timeScale = previous; }
        }

        private IEnumerator MountainHybrids(int map, string path, GridCoordinate[] cells)
        {
            yield return Load(MountainTour[map - 1]);
            var sim = Battle.Simulation;
            var cp = sim.ExportCheckpoint();
            cp.gold = 3000;
            sim.RestoreCheckpoint(cp);
            var end = new GridCoordinate(map == 7 ? 5 : 3, map == 5 ? 2 : map == 6 ? 1 : 0);
            var nearest = cells.OrderBy(c => Math.Abs(c.X-end.X) + Math.Abs(c.Y-end.Y)).ToArray();
            ConvertTower(nearest[0], nearest[4], "flame", "tide", 1);
            ConvertTower(nearest[1], nearest[4], "tide", "gale", 2);
            ConvertTower(nearest[2], nearest[4], "flame", "gale", 2);
            ConvertTower(nearest[3], nearest[4], "flame", "stone", 3);
            foreach (var tower in sim.State.Towers)
                for (int level = 1; level < 3; level++) Assert.That(Battle.UpgradeTower(tower.Id).Success);
            yield return Snapshot(path, "hybrids");
        }

        private static IEnumerator MountainProfile(GameObject environment, string path, string state)
        {
            var dir = Path.Combine(path, state);
            Directory.CreateDirectory(dir);
            yield return ProfileIsland(environment, dir);
            var rows = new List<string> { "asset,width,height,format,bytes,mips,android,limit" };
            foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>().OrderBy(AssetDatabase.GetAssetPath))
            {
                var asset = AssetDatabase.GetAssetPath(t);
                if (!asset.StartsWith("Assets/_Game/Art/") || !asset.Contains("/Battlefield/")) continue;
                if (AssetImporter.GetAtPath(asset) is not TextureImporter importer) continue;
                var android = importer.GetPlatformTextureSettings("Android");
                var format = android.overridden ? android.format.ToString() : "default";
                rows.Add($"{asset},{t.width},{t.height},{t.graphicsFormat},{UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t)},{t.mipmapCount},{format},{android.maxTextureSize}");
            }
            File.WriteAllLines(Path.Combine(dir, "battlefield.csv"), rows);
        }
    }
}
#endif

namespace Veilward.Tests.PlayMode
{
    internal static class MountainSurface
    {
        // У земли и скалы общий рисунок. Альфу по UV всего основания проверяет EditMode.
        internal static bool Covers(UnityEngine.MeshCollider surface, float x, float z)
        {
            var point = new UnityEngine.Vector3(x, Veilward.Presentation.BuildCellOverlay.IslandSurfaceY, z);
            var ray = new UnityEngine.Ray(point, UnityEngine.Camera.main.transform.forward);
            return surface.Raycast(ray, out var hit, 30f) && hit.distance > 0;
        }
    }
}
