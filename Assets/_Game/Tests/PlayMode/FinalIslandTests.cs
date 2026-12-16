#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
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
        private static string FinalId(int map) => map switch
        {
            10 => "last-seal-v5", 9 => "crimson-gate-v5", _ => MountainTour[map - 1]
        };

        private static string FinalChoice(int map) =>
            map == 8 ? Blessing.Pact : map == 9 ? Blessing.Gift : Blessing.Resolve;

        private static void AssertFinalStart(BattleSimulation sim, int map, bool historical = false)
        {
            Assert.That(sim.Blessings.ContentId, Is.EqualTo(historical ? FinalId(map) : CampaignCatalog.Latest(FinalId(map))));
            Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(sim.State.WaveIndex, Is.Zero);
            Assert.That(sim.State.Towers, Is.Empty);
            Assert.That(sim.ActiveBlessing, Is.Null);
            Assert.That(sim.BlessingState, Is.EqualTo(BlessingPhase.Before));
            if (map < 8) return;
            Assert.That(sim.State.BaseHealth, Is.EqualTo(16));
            Assert.That(sim.State.Gold, Is.EqualTo(map == 10 ? 240 : 205));
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator FinalIslands()
        {
            UiStrings.SetLanguage(UiLanguage.Russian);
            var progress = new CampaignProgressStore(_root);
            Assert.That(progress.TryUnlockObservatory());
            for (int i = 1; i < 10; i++) Assert.That(progress.TryRecordVictory(FinalId(i), 3));
            var output = Environment.GetEnvironmentVariable("VEILWARD_FINAL");
            if (string.IsNullOrEmpty(output)) yield return VisitFinal(null);
            else yield return CampaignMenuTestUi.AtGameViewSizes(aspect => VisitFinal(Path.Combine(output, aspect)));
        }

        private IEnumerator VisitFinal(string directory)
        {
            bool returning = false, sawFirst = false;
            foreach (int map in new[] { 1, 8, 9, 10, 1, 3, 5, 7, 8, 9, 10, 1 })
            {
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return null;
                Object.FindFirstObjectByType<MainMenuController>().ConfigureStore(new WaveCheckpointStore(_root));
                CampaignMenuTestUi.Open();
                Assert.That(CampaignMenuTestUi.View.MissionCount, Is.EqualTo(10));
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
                AssertFinalStart(b.Simulation, map);
                Assert.That(Object.FindObjectsByType<SealHeartView>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
                Assert.That(Object.FindObjectsByType<SpawnPortalView>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
                var skies = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                    .Where(r => r.enabled && r.sharedMaterial && r.sharedMaterial.HasProperty("_BaseMap") && r.sharedMaterial.mainTexture)
                    .Select(r => r.sharedMaterial.mainTexture.name)
                    .Where(n => n is "ArchiveSky" or "CrimsonSky" or "SealSky").ToArray();
                var sky = map switch { 8 => "ArchiveSky", 9 => "CrimsonSky", 10 => "SealSky", _ => null };
                Assert.That(skies, Is.EqualTo(sky == null ? Array.Empty<string>() : new[] { sky }));
                if (returning && (map >= 8 || map == 1)) continue;
                var path = directory == null ? null : Path.Combine(directory, map == 1 && sawFirst ? "return" : map.ToString());
                yield return Snapshot(path, "start");
                if (path != null && (map == 1 || map >= 8)) yield return FinalProfile(b, path, "start");
                if (map == 1 && sawFirst) returning = true;
                if (map == 1) sawFirst = true;
                if (map < 8) continue;
                var cells = OpenCells(b.Simulation);
                Assert.That(cells.Length, Is.EqualTo(map == 8 ? 26 : map == 9 ? 28 : 34));
                if (path != null) RecordMap(path, b, cells);
                yield return FillField(path, b, cells);
                yield return FinalWave(map, path);
                if (path == null) continue;
                yield return FinalApproach(map, path);
                yield return FinalHybrids(map, path, cells);
            }
        }

        private static IEnumerator FinalProfile(BattleSceneController b, string path, string state)
        {
            yield return MountainProfile(b.ActiveEnvironment, path, state);
            var cam = Camera.main;
            var rows = new System.Collections.Generic.List<string> { "renderer,x0,y0,x1,y1" };
            foreach (var r in b.ActiveEnvironment.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || !r.sharedMaterial || r.sharedMaterial.renderQueue <= 2500) continue;
                var bounds = r.localBounds;
                var lo = new Vector2(Screen.width, Screen.height);
                var hi = Vector2.zero;
                for (int i = 0; i < 8; i++)
                {
                    var p = new Vector3((i & 1) == 0 ? bounds.min.x : bounds.max.x,
                        (i & 2) == 0 ? bounds.min.y : bounds.max.y, (i & 4) == 0 ? bounds.min.z : bounds.max.z);
                    Vector2 v = cam.WorldToScreenPoint(r.transform.TransformPoint(p));
                    lo = Vector2.Min(lo, v);
                    hi = Vector2.Max(hi, v);
                }
                lo = Vector2.Max(Vector2.zero, lo);
                hi = Vector2.Min(new Vector2(Screen.width, Screen.height), hi);
                if (hi.x > lo.x && hi.y > lo.y)
                    rows.Add(FormattableString.Invariant($"{r.name},{lo.x:F1},{lo.y:F1},{hi.x:F1},{hi.y:F1}"));
            }
            File.WriteAllLines(Path.Combine(path, state, "bounds.csv"), rows);
        }

        private IEnumerator FinalWave(int map, string path)
        {
            yield return Load(FinalId(map));
            SetPending(Battle.Simulation);
            yield return null;
            yield return null;
            var choice = FinalChoice(map);
            var gold = Battle.Simulation.State.Gold;
            using (var touch = new SyntheticTouchscreen())
            {
                yield return touch.Tap(Battle, Center(Button("Blessing " + choice)), 1);
                Assert.That(Placement.HasSelection, Is.False);
                yield return Snapshot(path, "choice");
                yield return touch.Tap(Battle, Center(Button("Accept Blessing")), 2);
                Assert.That(Placement.HasSelection, Is.False);
            }
            Assert.That(Battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            yield return ThroughMenu(_root);
            var sim = Battle.Simulation;
            Assert.That(sim.ActiveBlessing, Is.EqualTo(choice));
            Assert.That(sim.State.Gold, Is.EqualTo(gold + (map == 9 ? Blessing.Gold : 0)));
            Assert.That(sim.Blessings.ContentId, Is.EqualTo(FinalId(map)));
            if (path == null) yield break;
            var cp = sim.ExportCheckpoint();
            cp.waveIndex = 5;
            cp.gold = 1200;
            for (int speed = 1; speed <= 2; speed++)
            {
                yield return Load(FinalId(map));
                var b = Battle;
                b.Simulation.RestoreCheckpoint(cp);
                b.OpeningFoxBanner.Dismiss();
                var positions = map switch
                {
                    8 => new[] { (-3,-2), (0,0), (4,1), (4,-2) },
                    9 => new[] { (-2,0), (-1,0), (0,0), (1,0), (2,0), (4,0), (4,-2) },
                    _ => new[] { (-2,2), (0,0), (4,2), (4,0) }
                };
                int index = 0;
                foreach (var (x,z) in positions)
                    Assert.That(b.PlaceTower(new TowerDefinitionId(new[] { "flame","tide","gale","stone" }[index++ % 4]),
                        new GridCoordinate(x,z)).Success);
                yield return null;
                if (speed == 1) yield return Snapshot(path, "defense");
                yield return RecordFinalFight(b, path, map, speed);
            }
        }

        private static void CastFinalSeal(BattleSceneController b, PathPosition position)
        {
            var seal = b.GetComponent<AbilityController>();
            Assert.That(seal.BeginPreview());
            Assert.That(seal.SelectTarget(position));
            Assert.That(seal.ConfirmPreview());
            seal.DispatchIntent();
            Assert.That(seal.LastCast?.Succeeded, Is.True);
        }

        private static IEnumerator RecordFinalFight(BattleSceneController b, string path, int map, int speed)
        {
            var frames = Environment.GetEnvironmentVariable("VEILWARD_FINAL_CLIP");
            var previous = Time.timeScale;
            Time.timeScale = 0;
            try
            {
                Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                if (speed == 2) Assert.That(b.TryToggleBattleSpeed());
                b.FreezePresentationClock();
                b.AdvanceFrame(0);
                var sim = b.Simulation;
                bool entered = false, passed = false;
                for (int tick = speed; tick <= 360; tick += speed)
                {
                    b.AdvanceFrame(1f / SimulationTiming.TicksPerSecond);
                    Assert.That(sim.State.Tick, Is.EqualTo(tick));
                    if (speed == 1 && tick == 180)
                    {
                        var pause = b.GetComponent<BattlePauseController>();
                        pause.Pause();
                        b.AdvanceFrame(.1f);
                        Assert.That(sim.State.Tick, Is.EqualTo(tick));
                        yield return Snapshot(path, "pause");
                        Assert.That(pause.Resume());
                        b.AdvanceFrame(0);
                    }
                    if (tick == (map == 9 ? 290 : 210))
                        CastFinalSeal(b, map == 8 ? new PathPosition(-4,1) : new PathPosition(-3,0));
                    if (map == 10 && speed == 1)
                    {
                        var boss = sim.State.Enemies.FirstOrDefault(e => e.Definition.Id.Value == BossHudController.BossId);
                        if (!entered && boss != null) { entered = true; yield return Snapshot(path, "boss"); }
                        if (!passed && boss != null && sim.State.Enemies.Any(e => e.Definition.Id.Value ==
                            BattleScenarioConfig.FlyerId && e.DistanceAlongPath > boss.DistanceAlongPath))
                        {
                            passed = true;
                            yield return Snapshot(path, "overtake");
                        }
                    }
                    if (speed == 1 && !string.IsNullOrEmpty(frames) && Screen.height == 720 && tick >= 123 && tick % 3 == 0)
                        yield return Snapshot(Path.Combine(frames, map.ToString()), $"{(tick - 120) / 3:000}");
                    if (speed == 1 && tick is 16 or 120 or 216 or 296 or 360) yield return Snapshot(path, $"wave{tick}");
                    if (tick == 300) yield return Snapshot(path, speed == 1 ? "wave300" : "fast300");
                    if (speed == 1 && tick == 300) yield return FinalProfile(b, path, "combat");
                }
                if (map == 10 && speed == 1) Assert.That(entered && passed);
            }
            finally { Time.timeScale = previous; }
        }

        private IEnumerator FinalApproach(int map, string path)
        {
            yield return Load(FinalId(map));
            var b = Battle;
            var sim = b.Simulation;
            b.OpeningFoxBanner.Dismiss();
            yield return null;
            var previous = Time.timeScale;
            Time.timeScale = 0;
            try
            {
                Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                b.FreezePresentationClock();
                b.AdvanceFrame(0);
                bool turn = false, finish = false;
                for (int tick = 1; tick <= 1100 && sim.State.Phase == BattlePhase.Combat; tick++)
                {
                    b.AdvanceFrame(1f / SimulationTiming.TicksPerSecond);
                    var first = sim.State.Enemies.OrderByDescending(e => e.DistanceAlongPath).FirstOrDefault();
                    if (first == null) continue;
                    float remaining = sim.Path.TotalLength - first.DistanceAlongPath;
                    if (!turn && first.DistanceAlongPath > (map == 8 ? 9.5f : 3.2f))
                    { turn = true; yield return Snapshot(path, "turn"); }
                    if (!finish && remaining < .55f) { finish = true; yield return Snapshot(path, "finish"); }
                    if (!b.SealHeart.IsLeakPulseActive) continue;
                    yield return Snapshot(path, "leak");
                    break;
                }
                Assert.That(turn && finish && b.SealHeart.LeakPulseCount > 0);
            }
            finally { Time.timeScale = previous; }
        }

        private IEnumerator FinalHybrids(int map, string path, GridCoordinate[] cells)
        {
            yield return Load(FinalId(map));
            var sim = Battle.Simulation;
            var cp = sim.ExportCheckpoint();
            cp.gold = 3000;
            sim.RestoreCheckpoint(cp);
            var end = new GridCoordinate(5, map == 8 ? 0 : map == 9 ? -1 : 1);
            var nearest = cells.OrderBy(c => Math.Abs(c.X-end.X) + Math.Abs(c.Y-end.Y)).ToArray();
            ConvertTower(nearest[0], nearest[4], "flame", "tide", 1);
            ConvertTower(nearest[1], nearest[4], "tide", "gale", 2);
            ConvertTower(nearest[2], nearest[4], "flame", "gale", 2);
            ConvertTower(nearest[3], nearest[4], "flame", "stone", 3);
            foreach (var tower in sim.State.Towers)
                for (int level = 1; level < 3; level++) Assert.That(Battle.UpgradeTower(tower.Id).Success);
            yield return Snapshot(path, "hybrids");
        }
    }
}
#endif
