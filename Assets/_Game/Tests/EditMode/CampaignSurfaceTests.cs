using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Veilward.Infrastructure;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Veilward.Domain;
using Veilward.Editor;
using Veilward.Presentation;
using Veilward.Tests.Shared;
using Object = UnityEngine.Object;

namespace Veilward.Tests.EditMode
{
    public sealed partial class HybridBalanceTests
    {
        private static readonly string[] PreviousCampaign =
        {
            "eight-wave-ability-boss-v7", "bridge-between-islands-v6", "observatory-v6", "wind-garden-v4",
            "mist-terraces-v4", "moonlit-ruins-v4", "storm-pass-v4", "sunken-archive-v4", "crimson-gate-v4", "last-seal-v4"
        };

        private static readonly string[] GridCampaign =
        {
            "eight-wave-ability-boss-v8", "bridge-between-islands-v7", "observatory-v7", "wind-garden-v5",
            "mist-terraces-v5", "moonlit-ruins-v5", "storm-pass-v5", "sunken-archive-v5", "crimson-gate-v5", "last-seal-v5"
        };

        [Test]
        public void CampaignGridRoundTrip()
        {
            var oldCounts = new[] { 81, 15, 15, 15, 14, 16, 8, 8, 9, 13 };
            var counts = new[] { 77, 35, 63, 68, 67, 58, 26, 26, 28, 34 };
            for (int i = 0; i < Maps.Length; i++)
            {
                var config = Map(i);
                var current = config.CreateSessionSimulation(GridCampaign[i]);
                var previous = config.CreateSessionSimulation(PreviousCampaign[i]);
                Assert.That(current.Blessings.Options, Is.EqualTo(previous.Blessings.Options));
                Assert.That(current.Blessings.Wave, Is.EqualTo(previous.Blessings.Wave));
                Assert.That(current.Path.Points, Is.EqualTo(previous.Path.Points));
                Assert.That(current.Waves.Count, Is.EqualTo(previous.Waves.Count));
                for (int w = 0; w < current.Waves.Count; w++)
                {
                    var before = previous.Waves[w].Schedule;
                    var after = current.Waves[w].Schedule;
                    Assert.That(after.Count, Is.EqualTo(before.Count));
                    for (int n = 0; n < after.Count; n++)
                    {
                        var a = after[n].Enemy;
                        var b = before[n].Enemy;
                        Assert.That((after[n].RelativeTick, a.Id, a.Speed, a.MaxHealth, a.Armor, a.LeakDamage),
                            Is.EqualTo((before[n].RelativeTick, b.Id, b.Speed, b.MaxHealth, b.Armor, b.LeakDamage)));
                    }
                }
                var oldSites = Ranked(previous).ToArray();
                var sites = Ranked(current).ToArray();
                Assert.That(oldSites.Length, Is.EqualTo(oldCounts[i]));
                Assert.That(sites.Length, Is.EqualTo(counts[i]));
                var removed = oldSites.Except(sites).ToArray();
                var added = sites.Except(oldSites).ToArray();
                var first = added.Length == 0 ? sites : added;
                var adjacent = (from a in first from b in sites
                    where Math.Abs(a.X-b.X) + Math.Abs(a.Y-b.Y) == 1 select (a,b)).First();
                // В том числе реальные места за старыми воротами, которых в новом выпуске уже нет.
                RoundTrip(previous, removed.Length == 0 ? oldSites.Take(1) : removed);
                RoundTrip(current, new[] { adjacent.a, adjacent.b });

                void RoundTrip(BattleSimulation sim, IEnumerable<GridCoordinate> selected)
                {
                    var folder = Path.Combine(Path.GetTempPath(), "grid-" + Guid.NewGuid());
                    try
                    {
                        if (selected.Count() > 2)
                        {
                            var slot = sim.ExportCheckpoint();
                            slot.gold = 7000;
                            sim.RestoreCheckpoint(slot);
                        }
                        foreach (var cell in selected)
                        {
                            var cmd = new PlaceTowerCommand(Type('F'), cell);
                            Assert.That(sim.PlaceTower(cmd).Success, Is.True, $"{Maps[i]} {cell}");
                            int gold = sim.State.Gold;
                            Assert.That(sim.PlaceTower(cmd).Success, Is.False);
                            Assert.That(sim.State.Gold, Is.EqualTo(gold));
                        }
                        var envelope = new WaveCheckpointEnvelope { schemaVersion = 5,
                            scenarioContentId = sim.Blessings.ContentId, state = sim.ExportCheckpoint() };
                        var store = new WaveCheckpointStore(folder);
                        Assert.That(store.TrySave(envelope, sim.TryValidateCheckpoint, out var error, config.CreateSimulationForCheckpoint), Is.True, error);
                        Assert.That(store.TryLoad(config.NewGameContentId, config.CreateSimulationForCheckpoint, out var result), Is.True, result.Error);
                        var restored = config.CreateSimulationForCheckpoint(result.Envelope);
                        restored.RestoreCheckpoint(result.Envelope.state);
                        Assert.That(restored.Blessings.ContentId, Is.EqualTo(sim.Blessings.ContentId));
                        Assert.That(restored.State.Towers.Select(t => t.Coordinate), Is.EqualTo(selected));
                        Assert.That(restored.State.Gold, Is.EqualTo(sim.State.Gold));
                        foreach (var cell in oldSites.Union(sites))
                            Assert.That(restored.Grid.GetState(cell), Is.EqualTo(sim.Grid.GetState(cell)));
                    }
                    finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
                }
            }
        }

        // Те же команды HYBRID.3 и правило ранжирования, с пересчётом покрытия на новой сетке.
        [Test]
        public void CampaignGridRanking()
        {
            using var log = Experiment("grid-ranking");
            for (int i = 0; i < Maps.Length; i++)
            {
                var config = Map(i);
                var current = config.CreateSessionSimulation(config.NewGameContentId);
                var ranked = Ranked(current).ToArray();
                for (int position = 0; position < 4; position++)
                {
                    var cells = ranked.ToList();
                    cells.RemoveAt(position);
                    cells.Insert(0, ranked[position]);
                    foreach (var plan in Training)
                    foreach (var choice in current.Blessings.Options)
                    {
                        var sim = config.CreateSessionSimulation(config.NewGameContentId);
                        RunAt(sim, plan, position, 120, log, cells, choice: choice, spend: true,
                            experiment: $"{i+1},choice");
                    }
                }
            }
        }

        // Средняя вершина каждого поперечного ряда из пяти вершин лежит на оси импортированной дороги.
        private static void VerifyRoad(Transform route, PathDefinition path)
        {
            var mesh = route.GetComponent<MeshFilter>().sharedMesh;
            var vertices = mesh.vertices;
            Assert.That(vertices.Length % 5, Is.Zero);
            var axis = new List<Vector2>();
            for (int j = 2; j < vertices.Length; j += 5)
            {
                var point = route.TransformPoint(vertices[j]);
                axis.Add(new Vector2(point.x, point.z));
            }
            float maximum = 0;
            for (int j = 0; j <= path.TotalLength * 100; j++)
            {
                var p = EnemyRoad.Project(path, path.GetPosition(j / 100f));
                var point = new Vector2(p.X, p.Y);
                float best = float.PositiveInfinity;
                for (int k = 1; k < axis.Count; k++)
                {
                    var relative = point - axis[k-1];
                    var span = axis[k] - axis[k-1];
                    var t = Mathf.Clamp01(Vector2.Dot(relative, span) / span.sqrMagnitude);
                    best = Mathf.Min(best, (relative - t * span).magnitude);
                }
                maximum = Mathf.Max(maximum, best);
            }
            TestContext.WriteLine($"{mesh.name} {maximum:F6}");
            Assert.That(maximum, Is.LessThan(.001f), mesh.name);
        }

        [Test]
        public void CampaignSurface()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var camera = Camera.main;
            var bounds = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/Models/InkFlameFoundation.asset").bounds;
            var rows = new List<string> { "map,x,z,available,support" };
            for (int i = 0; i < Maps.Length; i++)
            {
                var config = Map(i);
                var sim = config.CreateSessionSimulation(config.NewGameContentId);
                var map = sim.Grid.Map;
                var land = new BattleGrid(new GridMapDefinition(map.Width, map.Height, map.Origin, map.CellSize), sim.Path);
                var root = i == 0 ? GameObject.Find(BattleEnvironmentBuilder.RootName).transform :
                    AssetDatabase.LoadAssetAtPath<GameObject>(BattleEnvironmentBuilder.BattlefieldPrefabsFolder +
                        $"P_Environment_{(i == 1 ? "BridgeBetweenIslands" : Maps[i])}.prefab").transform;
                VerifyRoad(root.Find(i == 0 ? "Sanctuary Route/Sanctuary Path Surface" : "Route"), sim.Path);
                foreach (var name in i == 1 ? new[] { "Gate Island", "Heart Island" } :
                    new[] { i switch { 0 => "Sanctuary Island/Dawn Meadow", 2 => "Observatory Island", 3 => "Garden Island", _ => "Plateau" } })
                {
                    var plane = root.Find(name);
                    var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    try
                    {
                        Vector2 Project(Vector3 v) => camera.transform.InverseTransformPoint(v);
                        var alpha = ObservatoryMissionTests.AlphaSampler(plane, texture, Project);
                        var dry = i < 7 ? null : new FinalIslandMask(plane, camera, plane.GetComponent<MeshRenderer>().sharedMaterial.mainTexture.name);
                        for (int z = map.Origin.Y; z < map.Origin.Y + map.Height; z++)
                        for (int x = map.Origin.X; x < map.Origin.X + map.Width; x++)
                        {
                            if (i == 1 && (x < 0) != (name == "Gate Island")) continue;
                            var cell = new GridCoordinate(x, z);
                            if (land.GetState(cell) != GridCellState.Available) continue;
                            bool available = sim.Grid.GetState(cell) == GridCellState.Available;
                            bool supported = true;
                            int steps = available ? Mathf.CeilToInt(Mathf.Max(bounds.size.x, bounds.size.z) * 200f) : 32;
                            for (int u = 0; u <= steps && supported; u++)
                            for (int v = 0; v <= steps && supported; v++)
                            {
                                var point = new Vector3(x + Mathf.Lerp(bounds.min.x, bounds.max.x, (float)u / steps),
                                    BuildCellOverlay.IslandSurfaceY, z + Mathf.Lerp(bounds.min.z, bounds.max.z, (float)v / steps));
                                supported = alpha(Project(point)) >= .95f && (dry == null || dry.Dry(point));
                            }
                            rows.Add($"{i+1},{x},{z},{available},{supported}");
                            if (available) Assert.That(supported, Is.True, $"{Maps[i]} ({x},{z})");
                        }
                    }
                    finally { Object.DestroyImmediate(texture); }
                }
            }
            if (Environment.GetEnvironmentVariable("VEILWARD_SURFACE") is string file) File.WriteAllLines(file, rows);
        }
    }
}
