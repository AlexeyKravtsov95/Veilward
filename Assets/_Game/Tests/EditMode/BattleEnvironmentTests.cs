using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Veilward.Domain;
using Veilward.Presentation;
using Veilward.Tests.Shared;

namespace Veilward.Tests.EditMode
{
    public sealed class BattleEnvironmentTests
    {
        [Serializable] private sealed class CellBaseline
        { public int x = 0, y = 0; public string state = ""; public float[] center = null, screen = null; }
        [Serializable] private sealed class CameraBaseline
        { public float[] position = null, rotation = null; public float orthographicSize = 0, nearClipPlane = 0, farClipPlane = 0, aspect = 0; public bool orthographic = false; }
        [Serializable] private sealed class GeometryBaseline
        { public int Width = 0, Height = 0; public int[] origin = null; public float CellSize = 0, distance = 0; public CellBaseline[] cells = null; public CameraBaseline camera = null; }

        [Test]
        public void Art401_AllProductionCellsAndCameraMatchPreArtBaseline()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var baseline = JsonUtility.FromJson<GeometryBaseline>(File.ReadAllText("Docs/review/ART.4/reports/before-geometry.json"));
            var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>("Assets/_Game/Configs/EightWaveAbilityBossV2.asset");
            var simulation = config.CreateSimulation(); var map = simulation.Grid.Map; var camera = Camera.main;
            Assert.That(map.Width, Is.EqualTo(baseline.Width)); Assert.That(map.Height, Is.EqualTo(baseline.Height));
            Assert.That(map.Origin, Is.EqualTo(new GridCoordinate(baseline.origin[0], baseline.origin[1])));
            Assert.That(map.CellSize, Is.EqualTo(baseline.CellSize));
            Assert.That(simulation.Path.TotalLength, Is.EqualTo(baseline.distance));
            Assert.That(baseline.cells.Length, Is.EqualTo(map.Width * map.Height));
            // Domain-контракт сетки и маршрута неизменен; камера использует утверждённый гибрид Концепта A.
            var framing = camera.GetComponent<BattleCameraFraming>();
            Assert.That(framing, Is.Not.Null);
            camera.aspect = baseline.camera.aspect;
            try
            {
                framing.ApplyForAspect(camera.aspect);
                foreach (var expected in baseline.cells)
                {
                    var cell = new GridCoordinate(expected.x, expected.y); var center = map.GetCellCenter(cell);
                    Assert.That(simulation.Grid.GetState(cell).ToString(), Is.EqualTo(expected.state));
                    Assert.That(new[] { center.X, center.Y }, Is.EqualTo(expected.center));
                    var screen = camera.WorldToViewportPoint(new Vector3(center.X, 0, center.Y));
                    Assert.That(screen.x, Is.InRange(0.05f, 0.95f), cell.ToString());
                    Assert.That(screen.y, Is.InRange(0.05f, 0.95f), cell.ToString());
                    Assert.That(screen.z, Is.GreaterThan(camera.nearClipPlane), cell.ToString());
                }
            }
            finally { camera.ResetAspect(); framing.ApplyForAspect(1600f / 900f); }
            Assert.That(camera.transform.position, Is.EqualTo(Veilward.Editor.BattleEnvironmentBuilder.CameraPosition));
            var expectedRot = Quaternion.LookRotation((Veilward.Editor.BattleEnvironmentBuilder.CameraLookTarget - Veilward.Editor.BattleEnvironmentBuilder.CameraPosition).normalized, Vector3.up);
            Assert.That(Quaternion.Angle(camera.transform.rotation, expectedRot), Is.LessThan(.001));
            Assert.That(camera.orthographic, Is.True);
            Assert.That(camera.orthographicSize, Is.EqualTo(Veilward.Editor.BattleEnvironmentBuilder.CameraBaseOrthoSize));
            Assert.That(camera.nearClipPlane, Is.EqualTo(0.3f));
            Assert.That(camera.farClipPlane, Is.GreaterThanOrEqualTo(60f));
        }

        [TestCase("flame")] [TestCase("gale")]
        public void Art406_ProductionFullEventsAndVictoryMatchPreArtReplay(string start)
        {
            var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>("Assets/_Game/Configs/EightWaveAbilityBossV2.asset");
            var run = new AbilityBossTrace.Run(config.CreateSimulation(), AbilityBossTrace.Load(start)); run.Play();
            var expected = JsonUtility.FromJson<AbilityBossTrace.Report>(File.ReadAllText("Docs/review/ART.4/reports/before-" + start + ".json"));
            var bytes = System.Text.Encoding.UTF8.GetBytes(string.Join("\n", run.trace) + "\n");
            Assert.That(AbilityBossTrace.Hash(bytes), Is.EqualTo(expected.traceSha256), "whole snapshots/Grid/statuses/commands/attack/reaction/damage/ability events");
            Assert.That(run.sim.State.Phase, Is.EqualTo(BattlePhase.Victory));
            Assert.That(run.report.waves.Count, Is.EqualTo(8));
            Assert.That(run.report.bossKills, Is.EqualTo(1));
        }

        [Test]
        public void Art401_ProductionEnvironmentCoversExactMapWithoutCollidersOrGraybox()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var roots = scene.GetRootGameObjects();
            var environment = roots.SingleOrDefault(g => g.name == Veilward.Editor.BattleEnvironmentBuilder.RootName);
            Assert.That(environment, Is.Not.Null, "Production Battle needs the authored environment");
            Assert.That(environment.transform.position, Is.EqualTo(Vector3.zero));
            Assert.That(environment.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(environment.GetComponentsInChildren<Collider>(true), Is.Empty);
            var behaviours = environment.GetComponentsInChildren<MonoBehaviour>(true);
            Assert.That(behaviours.Length, Is.EqualTo(2));
            Assert.That(behaviours.Any(b => b is SealHeartView), Is.True);
            Assert.That(behaviours.Any(b => b is SpawnPortalView), Is.True);
            Assert.That(roots.Any(g => new[] { "Ground", "Build Grid", "Path Geometry" }.Contains(g.name)), Is.False);
            var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>("Assets/_Game/Configs/EightWaveAbilityBossV2.asset");
            Assert.That(environment.GetComponentsInChildren<Transform>(true).Any(t =>
                t.name == "Build Sockets" || t.name.StartsWith("Socket_")), Is.False);
            var overlay = roots.Select(root => root.GetComponent<BuildCellOverlay>()).Single(view => view != null);
            Assert.That(overlay.gameObject.activeSelf, Is.False);
            Assert.That(overlay.GetComponentsInChildren<MeshRenderer>(true).Length, Is.EqualTo(2));
            Assert.That(overlay.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(overlay.GetComponentsInChildren<MeshRenderer>(true).Select(r => r.sharedMaterial).Distinct().Count(),
                Is.EqualTo(1));
            var camera = roots.SelectMany(g => g.GetComponentsInChildren<Camera>()).Single();
            var generated = Veilward.Editor.BattleEnvironmentBuilder.Create(config, camera);
            try
            {
                Assert.That(generated.transform.Find("Build Sockets"), Is.Null);
                Assert.That(generated.GetComponentsInChildren<Renderer>(true).Length,
                    Is.EqualTo(environment.GetComponentsInChildren<Renderer>(true).Length));
            }
            finally { UnityEngine.Object.DestroyImmediate(generated); }
            Assert.That(camera.transform.position, Is.EqualTo(Veilward.Editor.BattleEnvironmentBuilder.CameraPosition));
            Assert.That(camera.orthographicSize, Is.EqualTo(Veilward.Editor.BattleEnvironmentBuilder.CameraBaseOrthoSize));
            Assert.That(Veilward.Editor.BattleAssetValidator.ValidateSavedBattle(), Is.Empty);
        }

        [Test]
        public void Art105_ProductionFoundationsContactIslandAndFitTheProjectedCell()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var battle = UnityEngine.Object.FindFirstObjectByType<BattleSceneController>();
            var settings = new SerializedObject(battle);
            var prefab = (Transform)settings.FindProperty("towerPrefab").objectReferenceValue;
            var config = (BattleScenarioConfig)settings.FindProperty("scenario").objectReferenceValue;
            var simulation = config.CreateSimulation();
            var map = simulation.Grid.Map;
            var anchor = map.GetCellCenter(new GridCoordinate(-4, 0));
            var root = UnityEngine.Object.Instantiate(prefab);
            var camera = Camera.main;
            try
            {
                root.position = new Vector3(anchor.X, BattleSceneController.TowerRootY, anchor.Y);
                var binding = battle.ConfigureTowerVisual(root);
                var tested = 0;
                foreach (var family in simulation.TowerCatalog.Archetypes.Where(f => f.ShowInCatalog))
                for (var index = 0; index < family.Levels.Count; index++)
                {
                    TowerDisplay.ApplyVisual(root, family.Levels[index], index + 1);
                    var model = binding.Model;
                    var floor = BuildCellOverlay.IslandSurfaceY;
                    var vertices = model.GetComponentsInChildren<MeshFilter>()
                        .SelectMany(filter => filter.sharedMesh.vertices.Select(filter.transform.TransformPoint)).ToArray();
                    Assert.That(vertices, Is.Not.Empty, model.name);
                    Assert.That(vertices.Min(p => p.y), Is.EqualTo(floor).Within(.001f), model.name);
                    var support = vertices.Where(p => Mathf.Abs(p.y - floor) < .001f).ToArray();
                    Assert.That(support.Length, Is.GreaterThanOrEqualTo(4), model.name);
                    Assert.That((support.Min(p => p.x) + support.Max(p => p.x)) / 2, Is.EqualTo(anchor.X).Within(.005f), model.name);
                    Assert.That((support.Min(p => p.z) + support.Max(p => p.z)) / 2, Is.EqualTo(anchor.Y).Within(.005f), model.name);
                    Assert.That(support.Max(p => p.x) - support.Min(p => p.x), Is.InRange(.82f, .93f), model.name);
                    Assert.That(support.Max(p => p.z) - support.Min(p => p.z), Is.InRange(.82f, .93f), model.name);
                    foreach (var p in vertices.Where(p => p.y <= floor + .167f))
                    {
                        Assert.That(Mathf.Abs(p.x - anchor.X), Is.LessThan(BuildCellOverlay.FootprintHalfExtent), model.name);
                        Assert.That(Mathf.Abs(p.z - anchor.Y), Is.LessThan(BuildCellOverlay.FootprintHalfExtent), model.name);
                    }
                    foreach (var p in support)
                    {
                        var ray = camera.ViewportPointToRay(camera.WorldToViewportPoint(p));
                        Assert.That(new Plane(Vector3.up, Vector3.up * floor).Raycast(ray, out var distance), Is.True);
                        var projected = ray.GetPoint(distance);
                        Assert.That(map.TryGetCoordinate(new PathPosition(projected.x, projected.z), out var hit), Is.True);
                        Assert.That(hit, Is.EqualTo(new GridCoordinate(-4, 0)), model.name);
                    }
                    Assert.That(binding.ShotSource, Is.Not.Null, model.name);
                    tested++;
                }
                Assert.That(tested, Is.EqualTo(18));
            }
            finally { UnityEngine.Object.DestroyImmediate(root.gameObject); }
        }

        [Test]
        public void Art403_EnvironmentBudgetsSharedMaterialsPeripheralClearanceAndRouteContinuity()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var root = GameObject.Find(Veilward.Editor.BattleEnvironmentBuilder.RootName).transform;
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            Assert.That(renderers.Length, Is.InRange(1, 64));
            var triangles = root.GetComponentsInChildren<MeshFilter>(true).Sum(f => f.sharedMesh.triangles.Length / 3);
            Assert.That(triangles, Is.InRange(1, 5000));
            foreach (var material in renderers.SelectMany(r => r.sharedMaterials).Distinct())
            {
                var matPath = AssetDatabase.GetAssetPath(material);
                Assert.That(
                    matPath.StartsWith("Assets/_Game/Art/Materials/Battlefield/", StringComparison.Ordinal) ||
                    matPath == "Assets/_Game/Art/Materials/InkAndLanterns/Shrine.mat",
                    Is.True, "Unexpected environment material: " + matPath);
            }
            // Сосна, водопады и скалы теперь лежат на рисованном слое позади всего поля.
            // Проверяем каждую вершину декора по глубине и не допускаем новых объектов среди клеток.
            var road = root.Find("Sanctuary Route/Sanctuary Path Surface").GetComponent<Renderer>();
            var forward = Camera.main.transform.forward;
            var scenery = renderers.Where(r => r != road &&
                !r.GetComponentInParent<SpawnPortalView>() && !r.GetComponentInParent<SealHeartView>()).ToArray();
            Assert.That(scenery, Does.Contain(root.Find("Sanctuary Island/Dawn Meadow").GetComponent<Renderer>()));
            foreach (var renderer in scenery)
            {
                var filter = renderer.GetComponent<MeshFilter>();
                Assert.That(filter, Is.Not.Null, renderer.name);
                var depth = filter.sharedMesh.vertices.Select(renderer.transform.TransformPoint)
                    .Min(p => Vector3.Dot(p - Veilward.Editor.BattleEnvironmentBuilder.CameraLookTarget, forward));
                Assert.That(depth, Is.GreaterThan(8f), renderer.name);
            }
            var simulation = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>("Assets/_Game/Configs/EightWaveAbilityBossV2.asset").CreateSimulation();
            var routeMesh = root.Find("Sanctuary Route").GetComponentInChildren<MeshFilter>().sharedMesh;
            var routeVerts = routeMesh.vertices;
            var routeTris = routeMesh.triangles;
            for (var d = 0f; d <= simulation.Path.TotalLength; d += .05f)
            {
                var p = simulation.Path.GetPosition(d);
                var covered = false;
                for (var t = 0; t < routeTris.Length; t += 3)
                {
                    var a = routeVerts[routeTris[t]];
                    var b = routeVerts[routeTris[t + 1]];
                    var c = routeVerts[routeTris[t + 2]];
                    if (PointInTriangleXZ(p.X, p.Y, a, b, c)) { covered = true; break; }
                }
                Assert.That(covered, Is.True, "Route discontinuity at distance " + d);
            }
        }

        private static bool PointInTriangleXZ(float px, float pz, Vector3 a, Vector3 b, Vector3 c)
        {
            float Sign(float x1, float z1, float x2, float z2, float x3, float z3) =>
                (x1 - x3) * (z2 - z3) - (x2 - x3) * (z1 - z3);
            var d1 = Sign(px, pz, a.x, a.z, b.x, b.z);
            var d2 = Sign(px, pz, b.x, b.z, c.x, c.z);
            var d3 = Sign(px, pz, c.x, c.z, a.x, a.z);
            var hasNeg = d1 < -1e-4f || d2 < -1e-4f || d3 < -1e-4f;
            var hasPos = d1 > 1e-4f || d2 > 1e-4f || d3 > 1e-4f;
            return !(hasNeg && hasPos);
        }

        [Test]
        public void Art402_RepeatedKitImportKeepsGuidLocalIdsAndPrefabMaterialReferences()
        {
            var names = Veilward.Editor.BattleEnvironmentBuilder.ModelNames;
            var paths = names.SelectMany(name => new[] {
                Veilward.Editor.BattleEnvironmentBuilder.ModelFolder + name + ".fbx.meta",
                Veilward.Editor.BattleEnvironmentBuilder.PrefabPath(name),
                Veilward.Editor.BattleEnvironmentBuilder.PrefabPath(name) + ".meta" }).ToArray();
            var saved = paths.ToDictionary(path => path, File.ReadAllBytes);
            string[] References() => names.SelectMany(name => AssetDatabase.LoadAllAssetsAtPath(
                Veilward.Editor.BattleEnvironmentBuilder.ModelFolder + name + ".fbx")).Select(asset => {
                    Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long id), Is.True);
                    return asset.name + ":" + guid + ":" + id;
                }).OrderBy(s => s).ToArray();
            var references = References();
            try
            {
                Veilward.Editor.BattleEnvironmentBuilder.Import();
                Veilward.Editor.BattleEnvironmentBuilder.Import();
                CollectionAssert.AreEqual(references, References());
                foreach (var pair in saved) CollectionAssert.AreEqual(pair.Value, File.ReadAllBytes(pair.Key), pair.Key);
                var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
                Assert.That(scene.GetRootGameObjects().Count(g => g.name == Veilward.Editor.BattleEnvironmentBuilder.RootName), Is.EqualTo(1));
                Assert.That(Veilward.Editor.BattleAssetValidator.ValidateSavedBattle(), Is.Empty);
            }
            finally
            {
                foreach (var pair in saved) if (!pair.Value.SequenceEqual(File.ReadAllBytes(pair.Key))) File.WriteAllBytes(pair.Key, pair.Value);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
        }

        [Test]
        public void Art402_ProductionBuilderPreservesUnusedLegacyEnvironmentMaterialBytes()
        {
            var legacy = new[] { "GrayboxGround", "GrayboxPath", "GrayboxSpawn", "GrayboxHeart", "GrayboxCellAvailable", "GrayboxCellBlocked" }
                .Select(name => "Assets/_Game/Art/Materials/" + name + ".mat").ToArray();
            var paths = Directory.GetFiles("Assets/_Game/Art/Materials", "*.mat")
                .Concat(Directory.GetFiles("Assets/_Game/Configs", "*.asset"))
                .Concat(new[] { "Assets/_Game/Scenes/Battle.unity", "Assets/_Game/Scenes/MainMenu.unity",
                    "Assets/_Game/Prefabs/TestTower.prefab", "Assets/_Game/Prefabs/Shade.prefab" }).Distinct();
            var saved = paths.ToDictionary(path => path, File.ReadAllBytes);
            try
            {
                Veilward.Editor.BattleSceneBuilder.Build();
                foreach (var path in legacy) CollectionAssert.AreEqual(saved[path], File.ReadAllBytes(path), "Production must not normalize unused fixture material " + path);
            }
            finally
            {
                foreach (var pair in saved) if (!pair.Value.SequenceEqual(File.ReadAllBytes(pair.Key))) File.WriteAllBytes(pair.Key, pair.Value);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            }
        }

        [TestCase("Environment_SanctuaryIsland", 5000)]
        [TestCase("Environment_SanctuaryPath", 400)]
        [TestCase("Environment_BuildSocket", 400)]
        [TestCase("Environment_SpawnGate", 2000)]
        [TestCase("Environment_SealHeart", 2000)]
        [TestCase("Environment_RimPine", 1000)]
        public void Art403_OriginalImportHasAppliedUnitsNormalsUvAndSharedPalette(string name, int budget)
        {
            var path = "Assets/_Game/Art/Models/ART4/" + name + ".fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.globalScale, Is.EqualTo(1));
            Assert.That(importer.useFileScale && importer.bakeAxisConversion, Is.True);
            Assert.That(importer.isReadable || importer.importAnimation || importer.importLights || importer.importCameras || importer.addCollider, Is.False);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var meshes = model.GetComponentsInChildren<MeshFilter>().Select(f => f.sharedMesh).ToArray();
            Assert.That(meshes, Is.Not.Empty);
            Assert.That(meshes.Sum(m => m.triangles.Length / 3), Is.InRange(1, budget));
            foreach (var mesh in meshes)
            {
                Assert.That(mesh.normals.Length, Is.EqualTo(mesh.vertexCount));
                Assert.That(mesh.normals.All(n => Mathf.Abs(n.magnitude - 1) < .0001f), Is.True);
                Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
                Assert.That(mesh.uv.All(uv => uv.x > 0 && uv.x < 1 && uv.y > 0 && uv.y < 1), Is.True);
                Assert.That(mesh.subMeshCount, Is.InRange(1, 2));
            }
        }
    }
}
