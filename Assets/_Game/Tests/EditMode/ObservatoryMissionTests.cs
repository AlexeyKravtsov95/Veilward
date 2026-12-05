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
        public void Environment_UsesBridgeFlagstoneAtTheSameScaleAndSharesItsLandmarks()
        {
            var observatory = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Observatory.prefab");
            var bridge = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "BridgeBetweenIslands.prefab");
            var route = observatory.transform.Find("Route");
            var bridgeRoute = bridge.transform.Find("Route");
            Assert.That(route.GetComponent<MeshRenderer>().sharedMaterial,
                Is.SameAs(bridgeRoute.GetComponent<MeshRenderer>().sharedMaterial));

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
