using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Veilward.Editor;
using Veilward.Presentation;

namespace Veilward.Tests.EditMode
{
    public sealed class EnemyGroundingTests
    {
        [TestCase("EightWaveAbilityBossV3", "Sanctuary")]
        [TestCase("BridgeBetweenIslandsV2", "Bridge")]
        [TestCase("Observatory", "Observatory")]
        [TestCase("WindGarden", "WindGarden")]
        [TestCase("MistTerraces", "MistTerraces")]
        [TestCase("MoonlitRuins", "MoonlitRuins")]
        [TestCase("StormPass", "StormPass")]
        [TestCase("SunkenArchive", "SunkenArchive")]
        [TestCase("CrimsonGate", "CrimsonGate")]
        [TestCase("LastSeal", "LastSeal")]
        public void Ground01_ContinuousFromPortalToHeartOnSavedMesh(string configName, string route)
        {
            var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>($"Assets/_Game/Configs/{configName}.asset");
            var path = config.CreateSessionSimulation(config.NewGameContentId).Path;
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/_Game/Art/Models/Battlefield/{route}Route.asset");
            var vertices = mesh.vertices;
            // Берём центральный ряд готовой кладки по UV, независимо от формулы дуги.
            var axis = mesh.uv.Select((uv, i) => (uv, i)).Where(p => Mathf.Approximately(p.uv.y, .5f))
                .Select(p => vertices[p.i]).ToArray();
            Assert.That(axis.Length, Is.GreaterThan(path.Points.Count));
            const float step = .025f;
            float maxGap = 0, maxStep = 0;
            Vector3 last = default;
            int samples = Mathf.CeilToInt(path.TotalLength / step);
            for (int i = 0; i <= samples; i++)
            {
                var point = path.GetPosition(i * step);
                var projected = EnemyRoad.Project(path, point);
                if (i == 0 || i == samples) Assert.That(projected, Is.EqualTo(point));
                var foot = new Vector3(projected.X, EnemyRoad.SurfaceY, projected.Y);
                if (i > 0) maxStep = Mathf.Max(maxStep, Vector3.Distance(last, foot));
                last = foot;
                float gap = float.PositiveInfinity;
                for (int j = 1; j < axis.Length; j++)
                {
                    var leg = axis[j] - axis[j - 1];
                    var t = Mathf.Clamp01(Vector3.Dot(foot - axis[j - 1], leg) / leg.sqrMagnitude);
                    gap = Mathf.Min(gap, Vector3.Distance(foot, axis[j - 1] + t * leg));
                }
                maxGap = Mathf.Max(maxGap, gap);
            }
            TestContext.WriteLine($"{route} samples={samples + 1} corners={path.Points.Count - 2} gap={maxGap:F6} step={maxStep:F6}");
            // Стрела между дугой и хордой при 16 сегментах четверти окружности меньше 0,001.
            Assert.That(maxGap, Is.LessThan(.001f));
            Assert.That(maxStep, Is.LessThan(step + .00001f));
        }

        [TestCase("Shade")]
        [TestCase("ArmoredShade")]
        [TestCase("Swarm")]
        [TestCase("Warden")]
        public void Ground02_VisibleBaseStaysPutThroughStrideMirrorSpawnHitAndTail(string name)
        {
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(InkBattleArtBuilder.Prefabs + name + ".prefab"));
            var camera = new GameObject("Grounding camera").AddComponent<Camera>();
            try
            {
                camera.transform.rotation = Quaternion.Euler(37, 9, 0);
                root.transform.position = new Vector3(-3, .6f, 1);
                var model = root.GetComponentInChildren<EnemyModelView>();
                var pose = model.Model.Find("Paper pose").GetComponent<SpriteRenderer>();
                var cue = pose.transform.Find("Occlusion").GetComponent<SpriteRenderer>();
                var expected = new Vector3(-3, -.053f, 1);
                var bases = new Dictionary<Sprite, float>();
                void Check()
                {
                    var image = pose.sprite;
                    if (!bases.TryGetValue(image, out var y))
                    {
                        var png = new Texture2D(2, 2);
                        try
                        {
                            Assert.That(png.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(image))), Is.True);
                            var first = System.Array.FindIndex(png.GetPixels32(), pixel => pixel.a > 127);
                            Assert.That(first, Is.GreaterThanOrEqualTo(0));
                            bases[image] = y = image.bounds.min.y + (first / png.width) / image.pixelsPerUnit;
                        }
                        finally { Object.DestroyImmediate(png); }
                    }
                    var foot = pose.transform.TransformPoint(0, y, 0);
                    Assert.That(Vector3.Distance(foot, expected), Is.LessThan(.0001f), image.name);
                    Assert.That(cue.sprite, Is.SameAs(image));
                    Assert.That(cue.localToWorldMatrix, Is.EqualTo(pose.localToWorldMatrix));
                }

                model.Synchronize(Vector3.right, false, camera);
                Check();
                for (int i = 0; i < 32; i++)
                {
                    model.SetPortalEmergence(i / 12f);
                    model.Advance(1f / 30);
                    foreach (var direction in new[] { Vector3.right, Vector3.forward, Vector3.left })
                    {
                        model.Synchronize(direction, true, camera);
                        Assert.That(Mathf.Sign(pose.transform.localScale.x), Is.EqualTo(Mathf.Sign(Vector3.Dot(direction, camera.transform.right))));
                        Check();
                    }
                }
                Assert.That(bases.Count, Is.EqualTo(3));
                model.Hit();
                Check();
                model.BeginTail(true, root.transform);
                Check();
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(camera.gameObject);
            }
        }
    }
}
