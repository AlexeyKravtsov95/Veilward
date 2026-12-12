using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Veilward.Domain;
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
            var simulation = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(ConfigPath).CreateSimulation();
            foreach (var cell in new[] { new GridCoordinate(-1, 0), new GridCoordinate(0, -1),
                         new GridCoordinate(1, 0), new GridCoordinate(2, -1) })
            {
                Assert.That(simulation.Grid.GetState(cell), Is.EqualTo(GridCellState.Available));
                var local = deck.InverseTransformPoint(new Vector3(cell.X, deck.position.y, cell.Y));
                Assert.That(Mathf.Abs(local.z), Is.LessThan(.0001f));
                Assert.That(Mathf.Abs(local.x), Is.LessThan(.5f), cell.ToString());
                Assert.That(Mathf.Abs(local.y), Is.LessThan(.375f), cell.ToString());
            }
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
            var currentId = config.NewGameContentId;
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

            var campaign = config.NewGameContentId;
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
