using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Veilward.Domain;
using Veilward.Editor;
using Veilward.Infrastructure;
using Veilward.Presentation;

namespace Veilward.Tests.EditMode
{
    public sealed class ObservatoryMissionTests
    {
        private const string ConfigPath = "Assets/_Game/Configs/Observatory.asset";
        private const string Prefabs = "Assets/_Game/Prefabs/Battlefield/P_Environment_";

        [Test]
        public void Terrace_CoversTwoPasses_AndPerimeterFiresEarlier()
        {
            var simulation = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(ConfigPath).CreateSimulation();
            var range = simulation.TowerCatalog.Get(new TowerDefinitionId("flame")).Levels[0].Range;
            var outer = new GridCoordinate(-5, -1);
            var terrace = new GridCoordinate(-1, 0);
            Assert.That(simulation.Grid.GetState(outer), Is.EqualTo(GridCellState.Available));
            Assert.That(simulation.Grid.GetState(terrace), Is.EqualTo(GridCellState.Available));

            bool InRange(GridCoordinate cell, float distance)
            {
                var point = simulation.Path.GetPosition(distance);
                return (new Vector2(cell.X, cell.Y) - new Vector2(point.X, point.Y)).sqrMagnitude <= range * range;
            }

            Assert.That(InRange(outer, 0), Is.True);
            Assert.That(InRange(terrace, 0), Is.False);
            Assert.That(InRange(terrace, 5), Is.True, "Southbound pass from the gate");
            Assert.That(InRange(terrace, 10.5f), Is.False, "Gap at the outside bend");
            Assert.That(InRange(terrace, 16), Is.True, "Return pass along the terrace");
        }

        [Test]
        public void Observatory_StarTerraceSitsBelowSelectionAndReplacesOldProps()
        {
            var observatory = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Observatory.prefab");
            var transforms = observatory.GetComponentsInChildren<Transform>(true);
            foreach (var legacy in new[] { "Armillary", "Central Terrace", "Gate Lantern", "Bend Lantern",
                         "Spur Chevron", "Return Chevron", "Heart Chevron" })
                Assert.That(transforms.Any(t => t.name == legacy), Is.False, legacy);
            Assert.That(observatory.GetComponentInChildren<Collider>(true), Is.Null);
            foreach (var (node, texture, size) in new[]
                     {
                         ("Twilight Sky", "ObservatorySky", 1024),
                         ("Observatory Island", "ObservatoryIsland", 2048),
                         ("Star Terrace", "ObservatoryInlay", 1024)
                     })
            {
                var renderer = observatory.transform.Find(node).GetComponent<MeshRenderer>();
                var map = renderer.sharedMaterial.mainTexture;
                Assert.That(map.name, Is.EqualTo(texture));
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(map));
                Assert.That(importer.alphaIsTransparency, Is.EqualTo(node != "Twilight Sky"));
                Assert.That(importer.isReadable, Is.False);
                foreach (var platform in new[] { "iPhone", "Android" })
                {
                    var settings = importer.GetPlatformTextureSettings(platform);
                    Assert.That(settings.overridden, Is.True);
                    Assert.That(settings.format, Is.EqualTo(TextureImporterFormat.ASTC_6x6));
                    Assert.That(settings.maxTextureSize, Is.EqualTo(size));
                }
            }

            var deck = observatory.transform.Find("Star Terrace");
            Assert.That(deck.position.y, Is.InRange(BuildCellOverlay.IslandSurfaceY, BuildCellOverlay.MarkY - .001f));
        }

        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        [TestCase(1, 0)]
        [TestCase(2, -1)]
        public void StarTerrace_OpaqueStoneUnderEntireFoundation(int x, int z)
        {
            var simulation = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(ConfigPath).CreateSimulation();
            var cell = new GridCoordinate(x, z);
            Assert.That(simulation.Grid.GetState(cell), Is.EqualTo(GridCellState.Available));
            var center = simulation.Grid.Map.GetCellCenter(cell);
            var foundation = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/Models/InkFlameFoundation.asset");
            var deck = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Observatory.prefab")
                .transform.Find("Star Terrace");
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                var alphaAt = AlphaSampler(deck, source);
                // Берём весь габарит реальной плиты с запасом на скошенные углы.
                // Обе границы входят в сетку. Шаг не больше 1/200 мировой единицы.
                var bounds = foundation.bounds;
                int steps = Mathf.CeilToInt(Mathf.Max(bounds.size.x, bounds.size.z) * 200f);
                Assert.That(steps, Is.Positive);
                int misses = 0;
                float minAlpha = 1f;
                var first = Vector2.zero;
                for (int row = 0; row <= steps; row++)
                for (int col = 0; col <= steps; col++)
                {
                    var point = new Vector2(center.X + Mathf.Lerp(bounds.min.x, bounds.max.x, (float)col / steps),
                        center.Y + Mathf.Lerp(bounds.min.z, bounds.max.z, (float)row / steps));
                    float alpha = alphaAt(point);
                    minAlpha = Mathf.Min(minAlpha, alpha);
                    if (alpha >= .95f) continue;
                    if (misses++ == 0) first = point;
                }
                TestContext.WriteLine($"({x}, {z}) samples={(steps + 1) * (steps + 1)} minAlpha={minAlpha:F4} misses={misses}");
                Assert.That(misses, Is.Zero, $"Клетка ({x}, {z}), первая точка вне камня {first:F3}");
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void StarTerrace_GoldRimClearsInnerBendByFourthFoundation()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Observatory.prefab").transform;
            var deck = root.Find("Star Terrace");
            var road = root.Find("Route");
            var stone = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var flags = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                var stoneAlpha = AlphaSampler(deck, stone);
                var roadAlpha = AlphaSampler(road, flags);
                // По лучу ортографической камеры от плоскости камня до плоскости дороги.
                var ray = BattleEnvironmentBuilder.CameraLookTarget - BattleEnvironmentBuilder.CameraPosition;
                float roadY = road.TransformPoint(road.GetComponent<MeshFilter>().sharedMesh.bounds.center).y;
                var offset = new Vector2(ray.x, ray.z) * ((roadY - deck.position.y) / ray.y);
                int stones = 0, pavers = 0, overlap = 0;
                for (int row = 0; row <= 260; row++)
                for (int col = 0; col <= 260; col++)
                {
                    var point = new Vector2(2.26f + col * .001f, -1.52f + row * .001f);
                    bool onStone = stoneAlpha(point) >= .5f;
                    bool onRoad = roadAlpha(point + offset) >= .5f;
                    if (onStone) stones++;
                    if (onRoad) pavers++;
                    if (onStone && onRoad) overlap++;
                }
                TestContext.WriteLine($"bend stone={stones} road={pavers} overlap={overlap}");
                Assert.That(stones, Is.Positive);
                Assert.That(pavers, Is.Positive);
                Assert.That(overlap, Is.Zero, "Бордюр закрывает кайму под клеткой (2, -1).");
            }
            finally
            {
                Object.DestroyImmediate(stone);
                Object.DestroyImmediate(flags);
            }
        }

        internal static System.Func<Vector2, float> AlphaSampler(Transform surface, Texture2D source,
            System.Func<Vector3, Vector2> projection = null)
        {
            var material = surface.GetComponent<MeshRenderer>().sharedMaterial;
            var mesh = surface.GetComponent<MeshFilter>().sharedMesh;
            var vertices = mesh.vertices.Select(v => surface.TransformPoint(v)).Select(projection ?? (v => new Vector2(v.x, v.z))).ToArray();
            var triangles = mesh.triangles;
            var scale = material.mainTextureScale;
            var offset = material.mainTextureOffset;
            var opacity = material.color.a;
            var uvs = mesh.uv.Select(uv => Vector2.Scale(uv, scale) + offset).ToArray();
            var png = AssetDatabase.GetAssetPath(material.mainTexture);
            Assert.That(source.LoadImage(System.IO.File.ReadAllBytes(png)), Is.True);
            source.wrapMode = material.mainTexture.wrapMode;
            return AlphaAt;

            // Интерполяция UV на том же треугольнике, который попадает в кадр.
            float AlphaAt(Vector2 p)
            {
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                    var ab = vertices[b] - vertices[a];
                    var ac = vertices[c] - vertices[a];
                    var ap = p - vertices[a];
                    float det = Cross(ab, ac);
                    if (det >= -1e-8f) continue; // Вырожденная грань или обратная сторона в выбранной проекции.
                    float u = Cross(ap, ac) / det;
                    float v = Cross(ab, ap) / det;
                    if (u < -1e-5f || v < -1e-5f || u + v > 1.00001f) continue;
                    var uv = uvs[a] * (1f - u - v) + uvs[b] * u + uvs[c] * v;
                    if (source.wrapMode == TextureWrapMode.Repeat) uv.x = Mathf.Repeat(uv.x, 1f);
                    if (uv.x < 0 || uv.x > 1 || uv.y < 0 || uv.y > 1) return 0f;
                    return source.GetPixelBilinear(uv.x, uv.y).a * opacity;
                }
                return 0f;
            }

            static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        }

        [Test]
        public void MixedWaves_UseFastShadeArmorAndWarden()
        {
            var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(ConfigPath);
            Assert.That(config.ScenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.ObservatoryContentId));
            var simulation = config.CreateSimulation();
            Assert.That(simulation.Waves.Count, Is.EqualTo(6));
            Assert.That(simulation.Waves.Take(3).SelectMany(w => w.Groups).Select(g => g.Enemy.Id.Value),
                Is.All.EqualTo("shade"));
            foreach (var wave in simulation.Waves.Skip(3))
            {
                var shade = wave.Groups.Single(g => g.Enemy.Id.Value == "shade").Enemy;
                var armored = wave.Groups.Single(g => g.Enemy.Id.Value == "armored-shade").Enemy;
                Assert.That(shade.Speed, Is.GreaterThan(armored.Speed));
                Assert.That(armored.Armor, Is.Positive);
            }

            Assert.That(simulation.Waves.Take(5).SelectMany(w => w.Groups).All(g => g.Enemy.Id.Value != "rift-warden"), Is.True);
            Assert.That(simulation.Waves[5].Groups.Single(g => g.Enemy.Id.Value == "rift-warden").Count, Is.EqualTo(1));
        }

        [Test]
        public void SwarmTrial_ChangesOnlyTheShadeGroupInWaveFive()
        {
            var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(ConfigPath);
            var baseline = config.CreateSessionSimulation(WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId);
            var trial = config.CreateSessionSimulation(WaveCheckpointCompatibility.ObservatorySwarmContentId);
            var historical = config.CreateSimulation();
            Assert.That(trial.Path.Points, Is.EqualTo(baseline.Path.Points));
            Assert.That(trial.Waves.Count, Is.EqualTo(baseline.Waves.Count));

            for (var i = 0; i < trial.Waves.Count; i++)
            {
                var oldGroups = baseline.Waves[i].Groups;
                var newGroups = trial.Waves[i].Groups;
                Assert.That(historical.Waves[i].Groups.Select(GroupSignature), Is.EqualTo(oldGroups.Select(GroupSignature)));
                Assert.That(newGroups.Count, Is.EqualTo(oldGroups.Count));
                for (var g = 0; g < oldGroups.Count; g++)
                {
                    if (i == 4 && oldGroups[g].Enemy.Id.Value == "shade") continue;
                    Assert.That(GroupSignature(newGroups[g]), Is.EqualTo(GroupSignature(oldGroups[g])));
                }
            }

            var shade = baseline.Waves[4].Groups.Single(g => g.Enemy.Id.Value == "shade");
            var swarm = trial.Waves[4].Groups.Single(g => g.Enemy.Id.Value == BattleScenarioConfig.SwarmId);
            Assert.That(GroupSignature(swarm), Is.EqualTo(("swarm", 18, 12, 7, 28, 1.82f, 0, 1, 6)));
            Assert.That(swarm.Count * swarm.Enemy.Reward, Is.EqualTo(shade.Count * shade.Enemy.Reward));
            Assert.That(trial.TowerCatalog.Get(new TowerDefinitionId("flame")).Levels[1].Range,
                Is.EqualTo(baseline.TowerCatalog.Get(new TowerDefinitionId("flame")).Levels[1].Range));
        }

        [Test]
        public void CampaignSwarm_MatchesSwarmV2WithoutChangingLegacyRules()
        {
            var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(ConfigPath);
            var currentId = config.PreviousContentId;
            Assert.That(currentId, Is.EqualTo(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId));
            Assert.That(WaveCheckpointCompatibility.IsProductionContent(currentId), Is.True);
            Assert.That(ObservatorySwarmComparison.Parse("original-single").ContentId,
                Is.EqualTo(WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId));
            Assert.That(ObservatorySwarmComparison.Parse("original-area").ContentId,
                Is.EqualTo(WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId));

            var campaign = config.CreateSessionSimulation(currentId);
            var trial = config.CreateSessionSimulation(WaveCheckpointCompatibility.ObservatorySwarmV2ContentId);
            Assert.That(campaign.Waves.Select(w => w.Groups.Select(GroupSignature).ToArray()).ToArray(),
                Is.EqualTo(trial.Waves.Select(w => w.Groups.Select(GroupSignature).ToArray()).ToArray()));
            Assert.That(campaign.Waves[4].Groups.Select(GroupSignature), Has.Some.EqualTo(("swarm", 18, 12, 7, 44, 1.82f, 0, 1, 6)));
            Assert.That(campaign.Waves[4].Groups.Single(g => g.Enemy.Id.Value == "armored-shade").Count, Is.EqualTo(4));
            Assert.That(campaign.Path.Points, Is.EqualTo(trial.Path.Points));
        }

        [Test]
        public void SwarmV2_ChangesOnlySpiritHealthAndKeepsSeparateCheckpoints()
        {
            var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(ConfigPath);
            var v1 = ObservatorySwarmComparison.Parse("swarm-v1-single").CreateCheckpoint(config);
            var v2 = ObservatorySwarmComparison.Parse("swarm-v2-single").CreateCheckpoint(config);
            var before = config.CreateSimulationForCheckpoint(v1);
            var after = config.CreateSimulationForCheckpoint(v2);
            for (var wave = 0; wave < before.Waves.Count; wave++)
            {
                var previous = before.Waves[wave].Groups;
                var current = after.Waves[wave].Groups;
                Assert.That(current.Count, Is.EqualTo(previous.Count));
                for (var group = 0; group < previous.Count; group++)
                {
                    var expected = GroupSignature(previous[group]);
                    var actual = GroupSignature(current[group]);
                    if (expected.Item1 == "swarm")
                    {
                        Assert.That(wave, Is.EqualTo(4));
                        Assert.That(expected.Item5, Is.EqualTo(28));
                        expected.Item5 = 44;
                    }
                    Assert.That(actual, Is.EqualTo(expected));
                }
            }

            var campaign = config.PreviousContentId;
            Assert.That(WaveCheckpointCompatibility.TryNormalize(v1, v2.scenarioContentId, out _, out _), Is.False);
            Assert.That(WaveCheckpointCompatibility.TryNormalize(v2, v1.scenarioContentId, out _, out _), Is.False);
            Assert.That(WaveCheckpointCompatibility.TryNormalize(v2, campaign, out _, out _), Is.False);
            Assert.That(WaveCheckpointCompatibility.IsProductionContent(v2.scenarioContentId), Is.False);
            Assert.That(ObservatorySwarmComparison.Parse("../observatory-swarm-v1"), Is.Null);
        }

        private static (string, int, int, int, int, float, int, int, int) GroupSignature(WaveSpawnGroup group) =>
            (group.Enemy.Id.Value, group.Count, group.FirstSpawnTick, group.SpawnIntervalTicks,
             group.Enemy.MaxHealth, group.Enemy.Speed, group.Enemy.Armor, group.Enemy.LeakDamage, group.Enemy.Reward);

        [Test]
        public void Environment_UsesBridgeFlagstoneAtTheSameScaleAndSharesItsLandmarks()
        {
            var observatory = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Observatory.prefab");
            var bridge = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "BridgeBetweenIslands.prefab");
            var route = observatory.transform.Find("Route");
            var bridgeRoute = bridge.transform.Find("Route");
            var paving = route.GetComponent<MeshRenderer>().sharedMaterial;
            var bridgePaving = bridgeRoute.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.That(paving, Is.Not.SameAs(bridgePaving));
            Assert.That(paving.mainTexture, Is.SameAs(bridgePaving.mainTexture));

            var road = route.GetComponent<MeshFilter>().sharedMesh;
            var bridgeRoad = bridgeRoute.GetComponent<MeshFilter>().sharedMesh;
            float Width(Mesh mesh) => Vector3.Distance(mesh.vertices[0], mesh.vertices[4]);
            float RepeatsPerUnit(Mesh mesh) =>
                (mesh.uv[7].x - mesh.uv[2].x) / Vector3.Distance(mesh.vertices[7], mesh.vertices[2]);
            Assert.That(Width(road), Is.EqualTo(Width(bridgeRoad)).Within(.00001f));
            Assert.That(RepeatsPerUnit(road), Is.EqualTo(RepeatsPerUnit(bridgeRoad)).Within(.00001f));
            Assert.That(route.GetComponent<MeshRenderer>().sharedMaterial.mainTexture, Is.Not.Null);
            foreach (var name in new[] { "Spawn Entrance", "Seal Heart" })
            {
                Assert.That(PrefabUtility.GetCorrespondingObjectFromSource(observatory.transform.Find(name).gameObject),
                    Is.SameAs(PrefabUtility.GetCorrespondingObjectFromSource(bridge.transform.Find(name).gameObject)));
            }

            Assert.That(observatory.GetComponentsInChildren<MeshFilter>(true).All(filter => filter.sharedMesh != null), Is.True);
            Assert.That(observatory.GetComponentsInChildren<Renderer>(true)
                .SelectMany(renderer => renderer.sharedMaterials).All(material => material != null && material.shader != null), Is.True);
        }
    }
}
