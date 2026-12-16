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
        private static readonly string[] DayMissions =
            { "eight-wave-ability-boss-v8", "bridge-between-islands-v7", "observatory-v7", "wind-garden-v5", "mist-terraces-v5" };

        [UnityTest, Timeout(240000)]
        public IEnumerator DayIslands()
        {
            UiStrings.SetLanguage(UiLanguage.Russian);
            var progress = new CampaignProgressStore(_root);
            Assert.That(progress.TryUnlockObservatory());
            foreach (var id in DayMissions.Take(4)) Assert.That(progress.TryRecordVictory(id, 3));
            var output = Environment.GetEnvironmentVariable("VEILWARD_ISLANDS");
            if (string.IsNullOrEmpty(output)) yield return Tour(null);
            else yield return CampaignMenuTestUi.AtGameViewSizes(aspect => Tour(Path.Combine(output, aspect)));
        }

        private IEnumerator Tour(string directory)
        {
            bool returned = false;
            foreach (var map in new[] { 1, 2, 3, 4, 5, 1 })
            {
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return null;
                Object.FindFirstObjectByType<MainMenuController>().ConfigureStore(new WaveCheckpointStore(_root));
                CampaignMenuTestUi.Start(map - 1);
                yield return null;
                yield return null;
                var battle = Battle;
                var pause = battle.GetComponent<BattlePauseController>();
                pause.OnApplicationFocus(true);
                if (pause.CanResume) pause.Resume();
                battle.OpeningFoxBanner.Dismiss();
                yield return null;
                var simulation = battle.Simulation;
                Assert.That(simulation.Blessings.ContentId, Is.EqualTo(CampaignCatalog.Latest(DayMissions[map - 1])));
                Assert.That(battle.ActiveEnvironment.GetComponentsInChildren<SpawnPortalView>().Length, Is.EqualTo(1));
                var daySkies = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                    .Where(r => r.enabled && r.sharedMaterial && r.sharedMaterial.HasProperty("_BaseMap") && r.sharedMaterial.mainTexture)
                    .Select(r => r.sharedMaterial.mainTexture.name).Where(n => n.EndsWith("DaySky")).ToArray();
                var sky = map switch { 1 => "Sanctuary", 2 => "Bridge", 4 => "Garden", _ => null };
                Assert.That(daySkies, Is.EqualTo(sky == null ? Array.Empty<string>() : new[] { sky + "DaySky" }));
                if (map == 1 && returned) yield break;
                if (map == 1) returned = true;
                var path = directory == null ? null : Path.Combine(directory, map.ToString());
                yield return Snapshot(path, "start");
                if (map == 3 || map == 5) continue;
                var grid = simulation.Grid;
                var bounds = grid.Map;
                var cells = (from x in Enumerable.Range(bounds.Origin.X, bounds.Width)
                             from y in Enumerable.Range(bounds.Origin.Y, bounds.Height)
                             let cell = new GridCoordinate(x, y)
                             where grid.GetState(cell) == GridCellState.Available
                             orderby x*x + y*y
                             select cell).ToArray();
                Assert.That(cells.Length, Is.EqualTo(map == 1 ? 77 : map == 2 ? 35 : 68));
                if (path != null) RecordMap(path, battle, cells);
                yield return FillField(path, battle, cells);
                if (path != null)
                {
                    yield return Parade(map, path, cells);
                    yield return LastWave(map, path);
                }
            }
        }

        private static void RecordMap(string path, BattleSceneController b, GridCoordinate[] cells)
        {
            var cam = Camera.main;
            var rows = new List<string> { "kind,x,z,px,py" };
            void Add(string kind, Vector3 v)
            {
                var screen = cam.WorldToScreenPoint(v);
                rows.Add(FormattableString.Invariant($"{kind},{v.x},{v.z},{screen.x:F3},{Screen.height-screen.y:F3}"));
            }
            foreach (var p in b.Simulation.Path.Points) Add("path", new Vector3(p.X, -.053f, p.Y));
            foreach (var cell in cells) Add("cell", new Vector3(cell.X, BuildCellOverlay.MarkY, cell.Y));
            Add("portal", b.SpawnPortal.BillboardTransform.position);
            Add("heart", b.SealHeart.transform.position);
            File.WriteAllLines(Path.Combine(path, "map.csv"), rows);
            var header = $"{b.Simulation.Blessings.ContentId} {Screen.width}x{Screen.height} {cam.transform.position} " +
                         $"{cam.transform.rotation:F6} ortho={cam.orthographicSize} {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName}";
            File.WriteAllLines(Path.Combine(path, "scene.txt"), new[] { header }.Concat(
                Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Select(l =>
                    $"{l.name} {l.type} {l.transform.rotation:F5} {l.color} {l.intensity}")));
        }

        private IEnumerator FillField(string path, BattleSceneController b, GridCoordinate[] cells)
        {
            var sim = b.Simulation;
            var cp = sim.ExportCheckpoint();
            cp.gold = 7000;
            sim.RestoreCheckpoint(cp);
            var input = Placement;
            var camera = Camera.main;
            var rows = new List<string> { "x,z,selectedX,selectedZ,rootX,rootY,rootZ,reselectedId" };
            using var touch = new SyntheticTouchscreen();
            yield return null;
            yield return null;
            int id = 1;
            foreach (var c in cells)
            {
                b.OpeningFoxBanner.Dismiss();
                yield return null;
                var point = camera.WorldToScreenPoint(new Vector3(c.X, BuildCellOverlay.MarkY, c.Y));
                yield return touch.Tap(b, point, id++);
                Assert.That(input.HasSelection, Is.True, $"{c} at {point} {b.ActiveModalOwner} paused={b.IsPaused} can={b.CanAcceptInput(BattleInputOwner.Placement)}");
                var selected = input.SelectedCell;
                Assert.That(selected, Is.EqualTo(c));
                input.SelectTowerType(new TowerDefinitionId("flame"));
                if (id == 2) yield return Snapshot(path, "preview");
                input.ConfirmSelection();
                yield return null;
                yield return null;
                var tower = sim.State.Towers.Single(t => t.Coordinate == c);
                var root = b.transform.Find($"Tower {tower.Id.Value}").position;
                Assert.That(root, Is.EqualTo(new Vector3(c.X, BattleSceneController.TowerRootY, c.Y)));
                yield return touch.Tap(b, point, id++);
                Assert.That(input.SelectedTowerId, Is.EqualTo(tower.Id), $"{c} at {point}");
                if (id == 3) yield return Snapshot(path, "upgrade");
                rows.Add(FormattableString.Invariant($"{c.X},{c.Y},{selected.X},{selected.Y},{root.x},{root.y},{root.z},{tower.Id.Value}"));
                input.CancelSelection();
                yield return null;
            }
            Assert.That(sim.State.Towers.Count, Is.EqualTo(cells.Length));
            if (path != null) File.WriteAllLines(Path.Combine(path, "touch.csv"), rows);
            yield return Snapshot(path, "full");
        }

        private IEnumerator Parade(int map, string path, GridCoordinate[] cells)
        {
            for (int speed = 1; speed <= 2; speed++)
            {
                yield return Load(DayMissions[map - 1]);
                var b = Battle;
                b.OpeningFoxBanner.Dismiss();
                var sim = b.Simulation;
                if (speed == 2)
                {
                    var cp = sim.ExportCheckpoint();
                    cp.gold = 3000;
                    sim.RestoreCheckpoint(cp);
                    ConvertTower(cells[0], cells[4], "flame", "tide", 1);
                    ConvertTower(cells[1], cells[4], "tide", "gale", 2);
                    ConvertTower(cells[2], cells[4], "flame", "gale", 2);
                    ConvertTower(cells[3], cells[4], "flame", "stone", 3);
                    foreach (var tower in sim.State.Towers)
                        for (int level = 1; level < 3; level++) Assert.That(b.UpgradeTower(tower.Id).Success);
                    yield return null;
                    yield return Snapshot(path, "hybrids");
                }
                var scale = Time.timeScale;
                Time.timeScale = 0;
                try
                {
                    Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                    if (speed == 2) Assert.That(b.TryToggleBattleSpeed());
                    b.FreezePresentationClock();
                    b.AdvanceFrame(0);
                    var end = speed == 2 ? 150 : map == 4 ? 570 : map == 2 ? 500 : 466;
                    for (int tick = speed; tick <= end; tick += speed)
                    {
                        b.AdvanceFrame(1f / SimulationTiming.TicksPerSecond);
                        Assert.That(sim.State.Tick, Is.EqualTo(tick));
                        if (speed == 1 && (tick == 6 || tick == 16 || tick == 30 || tick == 170 || tick == 283 ||
                            tick == 370 || tick == 430 || tick == end || tick == end - 32))
                            yield return Snapshot(path, $"t{tick}");
                        if (speed == 1 && tick == 283) yield return ProfileIsland(b.ActiveEnvironment, path);
                        if (speed == 2 && tick == 110) yield return Snapshot(path, "double");
                    }
                }
                finally { Time.timeScale = scale; }
            }
        }

        private IEnumerator LastWave(int map, string path)
        {
            if (map == 1) Assert.That(new TutorialProgressStore(_root).TryWrite(TutorialProgress.InProgress));
            yield return Load(DayMissions[map - 1]);
            var b = Battle;
            var sim = b.Simulation;
            if (map == 1)
            {
                Assert.That(b.OpeningFoxBanner.IsVisible);
                yield return Snapshot(path, "hint");
                Assert.That(Placement.TrySelectCell(Left));
                Placement.SelectTowerType(new TowerDefinitionId("gale"));
                yield return Snapshot(path, "fox");
                Placement.CancelSelection();
                Assert.That(new TutorialProgressStore(_root).TryWrite(TutorialProgress.Skipped));
            }
            SetPending(sim);
            yield return null;
            yield return null;
            var gold = sim.State.Gold;
            Button("Blessing " + Blessing.Gift).onClick.Invoke();
            yield return Snapshot(path, "choice");
            Button("Accept Blessing").onClick.Invoke();
            Assert.That(sim.ActiveBlessing, Is.EqualTo(Blessing.Gift));
            Assert.That(b.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            yield return ThroughMenu(_root);
            b = Battle;
            sim = b.Simulation;
            Assert.That(sim.Blessings.ContentId, Is.EqualTo(DayMissions[map - 1]));
            Assert.That(sim.State.Gold, Is.EqualTo(gold + Blessing.Gold));
            Assert.That(sim.ActiveBlessing, Is.EqualTo(Blessing.Gift));
            yield return Snapshot(path, "continue");

            // Стенд читаемости последней волны. Сравнение экономики идёт отдельно в BlessingAttribution.
            var cp = sim.ExportCheckpoint();
            cp.waveIndex = sim.State.WaveCount - 1;
            cp.gold = 500;
            yield return Combat(map, path, b, cp, 1);
            yield return Load(DayMissions[map - 1]);
            yield return Combat(map, path, Battle, cp, 2);
        }

        private IEnumerator Combat(int map, string path, BattleSceneController b, BattleCheckpoint cp, int speed)
        {
            var sim = b.Simulation;
            sim.RestoreCheckpoint(cp);
            b.OpeningFoxBanner.Dismiss();
            var places = map switch
            {
                1 => new[] { (-2, 0), (1, 0), (2, 1), (-1, 3) },
                2 => new[] { (-2, 1), (2, -1), (4, 1), (5, 3) },
                _ => new[] { (-3, 0), (-1, -2), (2, 0), (4, 1) }
            };
            var types = new[] { "flame", "tide", "gale", "stone" };
            for (var i = 0; i < places.Length; i++)
                Assert.That(b.PlaceTower(new TowerDefinitionId(types[i]), new GridCoordinate(places[i].Item1, places[i].Item2)).Success);
            yield return null;
            var scale = Time.timeScale;
            Time.timeScale = 0;
            try
            {
                Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                if (speed == 2) Assert.That(b.TryToggleBattleSpeed());
                b.FreezePresentationClock();
                b.AdvanceFrame(0);
                var frames = Environment.GetEnvironmentVariable("VEILWARD_ISLAND_CLIP");
                for (int tick = speed; tick <= (map == 2 ? 540 : 360); tick += speed)
                {
                    b.AdvanceFrame(1f / SimulationTiming.TicksPerSecond);
                    Assert.That(sim.State.Tick, Is.EqualTo(tick));
                    if (speed == 1 && !string.IsNullOrEmpty(frames) && Screen.height == 720 &&
                        tick >= 123 && tick <= 360 && tick % 3 == 0)
                        yield return Snapshot(Path.Combine(frames, map.ToString()), $"{(tick - 120) / 3:000}");
                    if (tick == 210 || tick == 270 || tick == 360 || tick == 540)
                    {
                        Assert.That(sim.State.Enemies.Count, Is.Positive);
                        yield return Snapshot(path, speed == 1 ? $"wave{tick}" : $"fast{tick}");
                    }
                    if (speed == 1 && tick == 210)
                    {
                        var pause = b.GetComponent<BattlePauseController>();
                        var phase = b.SpawnPortal.IdleTime;
                        pause.Pause();
                        b.AdvanceFrame(.1f);
                        yield return Snapshot(path, "paused");
                        Assert.That(b.SpawnPortal.IdleTime, Is.EqualTo(phase));
                        Assert.That(pause.Resume());
                        b.AdvanceFrame(0);
                        if (map == 1)
                        {
                            var seal = b.GetComponent<AbilityController>();
                            Assert.That(seal.BeginPreview());
                            Assert.That(seal.SelectTarget(new PathPosition(0, -1)));
                            yield return Snapshot(path, "seal");
                            seal.CancelPreview();
                        }
                    }
                }
            }
            finally { Time.timeScale = scale; }
        }

        private static IEnumerator ProfileIsland(GameObject environment, string path)
        {
            var textures = EditorUtility.CollectDependencies(new Object[] { environment }).OfType<Texture2D>().Distinct().ToArray();
            var renderers = environment.GetComponentsInChildren<Renderer>();
            var materials = renderers.SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().Count();
            var transparent = renderers.Count(r => r.enabled && r.sharedMaterial && r.sharedMaterial.renderQueue > 2500);
            var bytes = textures.Sum(t => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t));
            var rows = new List<string> { "batches,draws,triangles,materials,transparent,textures,bytes,gcBytes" };
            using var gc = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame");
            for (int i = 0; i < 16; i++)
            {
                yield return new WaitForEndOfFrame();
                if (i >= 6) rows.Add($"{UnityStats.batches},{UnityStats.drawCalls},{UnityStats.triangles},{materials},{transparent},{textures.Length},{bytes},{(gc.Valid ? gc.LastValue : -1)}");
            }
            File.WriteAllLines(Path.Combine(path, "render.csv"), rows);
            var loaded = Resources.FindObjectsOfTypeAll<Texture2D>()
                .Where(t => t.name.EndsWith("DaySky") || t.name.EndsWith("DayLand") || t.name == "BridgeSpan")
                .OrderBy(t => t.name)
                .Select(t => $"{t.name},{t.width},{t.height},{t.graphicsFormat},{UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t)}");
            File.WriteAllLines(Path.Combine(path, "loaded.csv"), loaded.Prepend("name,width,height,format,bytes"));
        }

        private static IEnumerator Snapshot(string path, string name)
        {
            if (path == null) yield break;
            yield return null;
            yield return new WaitForEndOfFrame();
            Directory.CreateDirectory(path);
            var screen = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(path, name + ".jpg"), screen.EncodeToJPG(93));
            Object.Destroy(screen);
        }
    }
}
#endif
