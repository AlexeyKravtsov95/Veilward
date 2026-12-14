using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Veilward.Domain;
using Veilward.Editor;
using Veilward.Presentation;
using Object = UnityEngine.Object;

namespace Veilward.Tests.EditMode
{
    public sealed class BattlefieldHybridEditModeTests
    {
        private static readonly MethodInfo ApplySafeAreaMethod = typeof(BattleHudSafeArea).GetMethod(
            "ApplySafeArea", BindingFlags.Instance | BindingFlags.NonPublic);

        [Test]
        public void SanctuaryTemple_FacadeStairsMeetTheRoadAndCrystalSeatsInTheAltar()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var camera = Camera.main;
            var heart = Object.FindFirstObjectByType<SealHeartView>();
            Assert.That(heart.transform.position, Is.EqualTo(new Vector3(5f, 0f, 2f)));

            var facade = heart.transform.Find("Sanctuary Temple").GetComponent<SpriteRenderer>();
            Assert.That(facade.sprite.name, Is.EqualTo("SanctuaryTempleFacade"));
            Assert.That(facade.sharedMaterial.shader.name, Is.EqualTo("Veilward/InkBattleSprite"));
            Assert.That(Quaternion.Angle(facade.transform.rotation, camera.transform.rotation), Is.LessThan(.01f));
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(facade.sprite));
            Assert.That(importer.alphaIsTransparency, Is.True);
            Assert.That(importer.GetPlatformTextureSettings("iPhone").maxTextureSize, Is.EqualTo(1024));
            Assert.That(importer.GetPlatformTextureSettings("iPhone").format, Is.EqualTo(TextureImporterFormat.ASTC_6x6));
            Assert.That(heart.transform.Find("Temple Contact Shadow").GetComponent<SpriteRenderer>().color.a,
                Is.GreaterThan(.3f));
            Assert.That(heart.BillboardTransform.Find("Dais").gameObject.activeSelf, Is.False);

            // Точка на нижней плите рисунка должна попадать в проекцию последнего прямого участка дороги.
            var bounds = facade.sprite.bounds;
            var step = new Vector3(Mathf.Lerp(bounds.min.x, bounds.max.x, .154f),
                Mathf.Lerp(bounds.min.y, bounds.max.y, .155f), 0);
            var stepOnScreen = (Vector2)camera.WorldToViewportPoint(facade.transform.TransformPoint(step));
            var roadStart = (Vector2)camera.WorldToViewportPoint(new Vector3(3.75f, BattleEnvironmentBuilder.RoadSurfaceY, 2f));
            var roadEnd = (Vector2)camera.WorldToViewportPoint(new Vector3(5.05f, BattleEnvironmentBuilder.RoadSurfaceY, 2f));
            var direction = roadEnd - roadStart;
            var normal = new Vector2(-direction.y, direction.x).normalized;
            var roadEdge = (Vector2)camera.WorldToViewportPoint(new Vector3(5.05f, BattleEnvironmentBuilder.RoadSurfaceY, 1.52f));
            Assert.That(Vector2.Dot(stepOnScreen - roadStart, direction) / direction.sqrMagnitude, Is.InRange(0f, 1f));
            Assert.That(Mathf.Abs(Vector2.Dot(stepOnScreen - roadStart, normal)),
                Is.LessThan(Mathf.Abs(Vector2.Dot(roadEdge - roadEnd, normal))));

            var crystal = heart.CrystalTransform.Find("Crystal").GetComponent<SpriteRenderer>();
            var crystalBounds = crystal.sprite.bounds;
            var crystalTip = new Vector3(crystalBounds.center.x,
                Mathf.Lerp(crystalBounds.min.y, crystalBounds.max.y, .03125f), 0);
            var tipOnScreen = camera.WorldToViewportPoint(crystal.transform.TransformPoint(crystalTip));
            var socketOnScreen = camera.WorldToViewportPoint(facade.transform.position);
            Assert.That(tipOnScreen.x, Is.EqualTo(socketOnScreen.x).Within(.002f));
            Assert.That(tipOnScreen.y - socketOnScreen.y, Is.InRange(-.01f, .005f));
            Assert.That(heart.transform.Find("Bridge Altar"), Is.Null);
        }

        [Test]
        public void BridgeHeartAltar_StepsMeetTheRoadCrystalSeatsInSocketAndOtherMissionsStayIsolated()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var camera = Camera.main;

            // 1. Базовый префаб Сердца и Обсерватория остаются без алтаря Моста.
            var baseHeart = AssetDatabase.LoadAssetAtPath<GameObject>(BattleEnvironmentBuilder.SealHeartPrefabPath);
            Assert.That(baseHeart.transform.Find("Bridge Altar"), Is.Null);
            Assert.That(baseHeart.transform.Find("Sanctuary Stairs").gameObject.activeSelf, Is.True);
            Assert.That(baseHeart.GetComponent<SealHeartView>().BillboardTransform.Find("Dais").gameObject.activeSelf, Is.True);

            var observatory = AssetDatabase.LoadAssetAtPath<GameObject>(
                BattleEnvironmentBuilder.BattlefieldPrefabsFolder + "P_Environment_Observatory.prefab");
            var obsHeart = observatory.GetComponentInChildren<SealHeartView>(true);
            Assert.That(obsHeart.transform.Find("Bridge Altar"), Is.Null);
            Assert.That(obsHeart.transform.Find("Sanctuary Temple"), Is.Null);
            Assert.That(obsHeart.transform.Find("Observatory Armillary").gameObject.activeSelf, Is.True);

            // 2. Префаб Моста использует собственный низкий каменный алтарь с корректным импортом, тенью и стыком.
            var bridgePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                BattleEnvironmentBuilder.BattlefieldPrefabsFolder + "P_Environment_BridgeBetweenIslands.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(bridgePrefab);
            try
            {
                var heart = instance.GetComponentInChildren<SealHeartView>(true);
                Assert.That(heart.transform.position, Is.EqualTo(new Vector3(5f, 0f, 2f)));
                Assert.That(heart.transform.Find("Sanctuary Temple"), Is.Null);
                Assert.That(heart.transform.Find("Sanctuary Stairs").gameObject.activeSelf, Is.False);
                Assert.That(heart.BillboardTransform.Find("Dais").gameObject.activeSelf, Is.False);

                var altar = heart.transform.Find("Bridge Altar").GetComponent<SpriteRenderer>();
                Assert.That(altar.sprite.name, Is.EqualTo("BridgeHeartAltar"));
                Assert.That(altar.sharedMaterial.shader.name, Is.EqualTo("Veilward/InkBattleSprite"));
                Assert.That(altar.sharedMaterial.GetFloat("_DepthWrite"), Is.EqualTo(0f));
                Assert.That(altar.sharedMaterial.GetFloat("_StencilWriteMask"), Is.EqualTo(0f));
                Assert.That(Quaternion.Angle(altar.transform.rotation, camera.transform.rotation), Is.LessThan(.01f));

                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(altar.sprite));
                Assert.That(importer.alphaIsTransparency, Is.True);
                Assert.That(importer.mipMapsPreserveCoverage, Is.True);
                foreach (var platform in new[] { "iPhone", "Android" })
                {
                    var mobile = importer.GetPlatformTextureSettings(platform);
                    Assert.That(mobile.overridden, Is.True, platform);
                    Assert.That(mobile.maxTextureSize, Is.EqualTo(1024), platform);
                    Assert.That(mobile.format, Is.EqualTo(TextureImporterFormat.ASTC_6x6), platform);
                }

                var shadow = heart.transform.Find("Bridge Contact Shadow").GetComponent<SpriteRenderer>();
                Assert.That(shadow.color.a, Is.GreaterThan(.3f));
                Assert.That(shadow.sortingOrder, Is.LessThan(altar.sortingOrder));

                // Нижняя ступень рисунка должна попадать в проекцию последнего прямого участка дороги (3,2) -> (5,2).
                var bounds = altar.sprite.bounds;
                var step = new Vector3(Mathf.Lerp(bounds.min.x, bounds.max.x, .117f),
                    Mathf.Lerp(bounds.min.y, bounds.max.y, .351f), 0f);
                var stepOnScreen = (Vector2)camera.WorldToViewportPoint(altar.transform.TransformPoint(step));
                var roadStart = (Vector2)camera.WorldToViewportPoint(new Vector3(3.25f, BattleEnvironmentBuilder.RoadSurfaceY, 2f));
                var roadEnd = (Vector2)camera.WorldToViewportPoint(new Vector3(5.00f, BattleEnvironmentBuilder.RoadSurfaceY, 2f));
                var direction = roadEnd - roadStart;
                var normal = new Vector2(-direction.y, direction.x).normalized;
                var roadEdge = (Vector2)camera.WorldToViewportPoint(new Vector3(5.00f, BattleEnvironmentBuilder.RoadSurfaceY, 1.52f));
                Assert.That(Vector2.Dot(stepOnScreen - roadStart, direction) / direction.sqrMagnitude, Is.InRange(0f, 1f));
                Assert.That(Mathf.Abs(Vector2.Dot(stepOnScreen - roadStart, normal)),
                    Is.LessThan(Mathf.Abs(Vector2.Dot(roadEdge - roadEnd, normal))));

                // Нижняя вершина кристалла сидит в центре каменного гнезда алтаря.
                var crystal = heart.CrystalTransform.Find("Crystal").GetComponent<SpriteRenderer>();
                var crystalBounds = crystal.sprite.bounds;
                var crystalTip = new Vector3(crystalBounds.center.x,
                    Mathf.Lerp(crystalBounds.min.y, crystalBounds.max.y, .03125f), 0f);
                var tipOnScreen = camera.WorldToViewportPoint(crystal.transform.TransformPoint(crystalTip));
                var socketOnScreen = camera.WorldToViewportPoint(altar.transform.position);
                Assert.That(tipOnScreen.x, Is.EqualTo(socketOnScreen.x).Within(.003f));
                Assert.That(tipOnScreen.y - socketOnScreen.y, Is.InRange(-.015f, .012f));
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [TestCase(1600, 720, 0, 0, 0, 0)]
        [TestCase(1600, 900, 0, 0, 0, 0)]
        [TestCase(1136, 640, 0, 0, 0, 0)]
        [TestCase(2560, 1600, 0, 0, 0, 0)]
        [TestCase(2048, 1536, 0, 0, 0, 0)]
        [TestCase(1600, 720, 80, 0, 48, 0)]
        [TestCase(1600, 720, 0, 80, 48, 0)]
        [TestCase(1600, 900, 70, 120, 0, 0)]
        [TestCase(2560, 1600, 0, 0, 96, 48)]
        [TestCase(2048, 1536, 0, 0, 40, 0)]
        public void BridgeHeartAltar_StartWaveToSilhouetteGap_AtLeast15PxAcrossAllProfilesAndSafeAreas(
            int width, int height, int left, int right, int bottom, int top)
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var camera = Camera.main;
            var framing = camera.GetComponent<BattleCameraFraming>();
            var bridgePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                BattleEnvironmentBuilder.BattlefieldPrefabsFolder + "P_Environment_BridgeBetweenIslands.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(bridgePrefab);
            var aspect = width / (float)height;
            var prevAspect = camera.aspect;
            var prevOrtho = camera.orthographicSize;
            try
            {
                var heart = instance.GetComponentInChildren<SealHeartView>(true);
                camera.aspect = aspect;
                framing.ApplyForAspect(aspect);
                heart.Face(camera);
                heart.ResetVisuals();
                heart.Advance(SealHeartView.IdleCycleSeconds * 0.25f);

                var scale = Mathf.Min(width / 740f, height / 400f);
                var swBottomTopDownPx = top + (8f + 60f) * scale;

                float MinTopDownY(SpriteRenderer[] renderers)
                {
                    var minY = float.PositiveInfinity;
                    foreach (var sr in renderers)
                    {
                        var b = sr.sprite.bounds;
                        foreach (var c in new[]
                                 {
                                     new Vector3(b.min.x, b.min.y, 0f), new Vector3(b.min.x, b.max.y, 0f),
                                     new Vector3(b.max.x, b.min.y, 0f), new Vector3(b.max.x, b.max.y, 0f)
                                 })
                        {
                            var vp = camera.WorldToViewportPoint(sr.transform.TransformPoint(c));
                            var py = (1f - vp.y) * height;
                            if (py < minY) minY = py;
                        }
                    }
                    return minY;
                }

                var idleSprites = heart.GetComponentsInChildren<SpriteRenderer>(true)
                    .Where(sr => sr.enabled && sr.gameObject.activeInHierarchy &&
                                 sr.name != "Idle Glow" && sr.name != "Bridge Contact Shadow")
                    .ToArray();
                var idleGap = MinTopDownY(idleSprites) - swBottomTopDownPx;
                Assert.That(idleGap, Is.GreaterThanOrEqualTo(15f),
                    $"Bridge Altar idle gap too small on {width}x{height} ({left}/{right}/{bottom}/{top}): {idleGap:F1}px");

                var minLeakY = float.PositiveInfinity;
                for (var k = 0; k < 6; k++)
                {
                    heart.ResetVisuals();
                    heart.TriggerLeakPulse();
                    heart.Advance(0.03f + k * 0.05f);
                    var leakSprites = heart.GetComponentsInChildren<SpriteRenderer>(true)
                        .Where(sr => sr.enabled && sr.gameObject.activeInHierarchy &&
                                     sr.name != "Idle Glow" && sr.name != "Bridge Contact Shadow")
                        .ToArray();
                    minLeakY = Mathf.Min(minLeakY, MinTopDownY(leakSprites));
                }
                var leakGap = minLeakY - swBottomTopDownPx;
                Assert.That(leakGap, Is.GreaterThanOrEqualTo(15f),
                    $"Bridge Altar leak gap too small on {width}x{height} ({left}/{right}/{bottom}/{top}): {leakGap:F1}px");
            }
            finally
            {
                camera.aspect = prevAspect;
                camera.ResetAspect();
                camera.orthographicSize = prevOrtho;
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void ObservatoryRift_CoversBothPostsAndSillAndKeepsLightningLocal()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                BattleEnvironmentBuilder.BattlefieldPrefabsFolder + "P_Environment_Observatory.prefab");
            var frame = prefab.GetComponentInChildren<SpawnPortalView>().BillboardTransform;
            var veil = frame.Find("Portal Veil").GetComponent<SpriteRenderer>();
            var material = veil.sharedMaterial;
            Assert.That(material.shader.name, Is.EqualTo("Veilward/ObservatoryRift"));
            Assert.That(ShaderUtil.ShaderHasError(material.shader), Is.False);
            Assert.That(material.HasProperty("_RiftFlow"), Is.True);
            Assert.That(prefab.GetComponentsInChildren<SpriteRenderer>(true).Count(r => r.sharedMaterial == material),
                Is.EqualTo(1));
            var sharedGate = AssetDatabase.LoadAssetAtPath<GameObject>(BattleEnvironmentBuilder.SpawnGatePrefabPath);
            var sharedVeil = sharedGate.GetComponent<SpawnPortalView>().BillboardTransform.Find("Portal Veil");
            Assert.That(sharedVeil.GetComponent<SpriteRenderer>().sharedMaterial.shader.name,
                Is.EqualTo("Veilward/InkBattleSprite"));

            // Проверяем альфу исходника по внутреннему контуру проёма в осях Billboard.
            // Прозрачные поля входят в bounds и сами по себе не гарантируют стык.
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                var png = AssetDatabase.GetAssetPath(veil.sprite);
                Assert.That(source.LoadImage(System.IO.File.ReadAllBytes(png)), Is.True);
                var bounds = veil.sprite.bounds;
                for (int i = 0; i <= 40; i++)
                {
                    float t = i / 40f;
                    CheckCoverage(Mathf.Lerp(-.155f, .103f, t), Mathf.Lerp(.122f, -.18f, t));
                    CheckCoverage(-.155f, Mathf.Lerp(.122f, 1.07f, t));
                    CheckCoverage(.103f, Mathf.Lerp(-.18f, .88f, t));
                }

                void CheckCoverage(float x, float y)
                {
                    var local = veil.transform.InverseTransformPoint(frame.TransformPoint(new Vector3(x, y, 0f)));
                    float u = (local.x - bounds.min.x) / bounds.size.x;
                    float v = (local.y - bounds.min.y) / bounds.size.y;
                    Assert.That(source.GetPixelBilinear(u, v).a, Is.GreaterThan(.8f), $"Зазор завесы у ({x}, {y})");
                }
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void ObservatoryHeartArmillary_StepsMeetBothCurbsCrystalSeatsInDoorwayAndOtherMissionsStayIsolated()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var camera = Camera.main;

            // 1. Базовый префаб Сердца, Святилище, Мост и Сад ветров остаются без армиллярного Сердца Обсерватории.
            var baseHeart = AssetDatabase.LoadAssetAtPath<GameObject>(BattleEnvironmentBuilder.SealHeartPrefabPath);
            Assert.That(baseHeart.transform.Find("Observatory Armillary"), Is.Null);
            Assert.That(baseHeart.transform.Find("Observatory Armillary Front"), Is.Null);
            Assert.That(baseHeart.transform.Find("Sanctuary Stairs").gameObject.activeSelf, Is.True);
            Assert.That(baseHeart.GetComponent<SealHeartView>().BillboardTransform.Find("Dais").gameObject.activeSelf, Is.True);

            var sanctuaryHeart = Object.FindFirstObjectByType<SealHeartView>();
            Assert.That(sanctuaryHeart.transform.Find("Observatory Armillary"), Is.Null);
            Assert.That(sanctuaryHeart.transform.Find("Sanctuary Temple").gameObject.activeSelf, Is.True);

            var bridge = AssetDatabase.LoadAssetAtPath<GameObject>(
                BattleEnvironmentBuilder.BattlefieldPrefabsFolder + "P_Environment_BridgeBetweenIslands.prefab");
            var bridgeHeart = bridge.GetComponentInChildren<SealHeartView>(true);
            Assert.That(bridgeHeart.transform.Find("Observatory Armillary"), Is.Null);
            Assert.That(bridgeHeart.transform.Find("Bridge Altar").gameObject.activeSelf, Is.True);

            var windGarden = AssetDatabase.LoadAssetAtPath<GameObject>(
                BattleEnvironmentBuilder.BattlefieldPrefabsFolder + "P_Environment_WindGarden.prefab");
            var windHeart = windGarden.GetComponentInChildren<SealHeartView>(true);
            Assert.That(windHeart.transform.Find("Observatory Armillary"), Is.Null);
            Assert.That(windHeart.transform.Find("Bridge Altar"), Is.Null);
            Assert.That(windHeart.transform.Find("Sanctuary Temple"), Is.Null);
            Assert.That(windHeart.transform.Find("Wind Garden Mill").gameObject.activeSelf, Is.True);

            // 2. Локальные слои тории и ротонды должны пережить импорт вместе с живыми компонентами.
            var obsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                BattleEnvironmentBuilder.BattlefieldPrefabsFolder + "P_Environment_Observatory.prefab");
            foreach (var child in obsPrefab.GetComponentsInChildren<Transform>(true))
                Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject),
                    Is.Zero, child.name);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(obsPrefab);
            try
            {
                var heart = instance.GetComponentInChildren<SealHeartView>(true);
                Assert.That(heart.transform.position, Is.EqualTo(new Vector3(5f, 0f, 3f)));
                Assert.That(heart.transform.Find("Sanctuary Temple"), Is.Null);
                Assert.That(heart.transform.Find("Bridge Altar"), Is.Null);
                Assert.That(heart.transform.Find("Sanctuary Stairs").gameObject.activeSelf, Is.False);
                Assert.That(heart.BillboardTransform.Find("Dais").gameObject.activeSelf, Is.False);

                var back = heart.transform.Find("Observatory Armillary").GetComponent<SpriteRenderer>();
                Assert.That(back.sprite.name, Is.EqualTo("ObservatoryRotunda"));
                Assert.That(back.transform.lossyScale.x, Is.EqualTo(back.transform.lossyScale.y).Within(.0001f),
                    "Растяжение фасада по горизонтали сплющивает сферу на крыше.");
                Assert.That(back.sprite.bounds.size.y * back.transform.lossyScale.y, Is.GreaterThanOrEqualTo(2f));
                Assert.That(heart.transform.Find("Observatory Armillary Crown"), Is.Null);
                Assert.That(heart.transform.Find("Observatory Armillary Front"), Is.Null);
                Assert.That(back.sharedMaterial.shader.name, Is.EqualTo("Veilward/InkBattleSprite"));
                Assert.That(back.sharedMaterial.GetFloat("_DepthWrite"), Is.Zero);
                Assert.That(back.sharedMaterial.GetFloat("_StencilWriteMask"), Is.Zero);
                Assert.That(Quaternion.Angle(back.transform.rotation, camera.transform.rotation), Is.LessThan(.01f));
                var gate = instance.GetComponentInChildren<SpawnPortalView>();
                Assert.That(gate.transform.position, Is.EqualTo(new Vector3(-6f, 0f, -2f)));
                var rear = gate.BillboardTransform.Find("Torii Back").GetComponent<SpriteRenderer>();
                var veil = gate.BillboardTransform.Find("Portal Veil").GetComponent<SpriteRenderer>();
                var front = gate.BillboardTransform.Find("Torii Front").GetComponent<SpriteRenderer>();
                Assert.That(rear.sprite.name, Is.EqualTo("ObservatoryToriiBack"));
                Assert.That(veil.sprite.name, Is.EqualTo("ObservatoryVeil"));
                Assert.That(front.sprite.name, Is.EqualTo("ObservatoryToriiFront"));
                var depthLayer = gate.BillboardTransform.Find("Rift Depth").GetComponent<SpriteRenderer>();
                var spark = gate.BillboardTransform.Find("Rift Spark").GetComponent<SpriteRenderer>();
                var flare = gate.BillboardTransform.Find("Portal Flare");
                Assert.That(depthLayer.sprite, Is.SameAs(veil.sprite));
                Assert.That(depthLayer.transform.localScale, Is.EqualTo(veil.transform.localScale));
                Assert.That(depthLayer.color.a, Is.EqualTo(1f));
                Assert.That(front.transform.localPosition.z, Is.LessThan(flare.localPosition.z));
                Assert.That(flare.localPosition.z, Is.LessThan(rear.transform.localPosition.z));
                Assert.That(rear.transform.localPosition.z, Is.LessThan(spark.transform.localPosition.z));
                Assert.That(spark.transform.localPosition.z, Is.LessThan(veil.transform.localPosition.z));
                Assert.That(veil.transform.localPosition.z, Is.LessThan(depthLayer.transform.localPosition.z));
                Assert.That(rear.sharedMaterial.GetFloat("_DepthWrite"), Is.EqualTo(1f));
                Assert.That(front.sharedMaterial.GetFloat("_DepthWrite"), Is.EqualTo(1f));
                foreach (var layer in new[] { back, rear, veil, front })
                {
                    var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(layer.sprite));
                    Assert.That(importer.alphaIsTransparency && importer.mipmapEnabled, Is.True, layer.name);
                    Assert.That(importer.mipMapsPreserveCoverage, Is.EqualTo(layer == rear || layer == front));
                    foreach (var platform in new[] { "iPhone", "Android" })
                    {
                        var mobile = importer.GetPlatformTextureSettings(platform);
                        Assert.That(mobile.overridden, Is.True, $"{layer.name}/{platform}");
                        Assert.That(mobile.maxTextureSize, Is.EqualTo(layer == back ? 1024 : 512));
                        Assert.That(mobile.format, Is.EqualTo(TextureImporterFormat.ASTC_6x6));
                    }
                }

                var shadow = heart.transform.Find("Observatory Contact Shadow").GetComponent<SpriteRenderer>();
                Assert.That(shadow.color.a, Is.GreaterThan(.3f));
                Assert.That(shadow.sortingOrder, Is.LessThan(back.sortingOrder));
                var glow = heart.transform.Find("Observatory Core Glow").GetComponent<SpriteRenderer>();
                Assert.That(glow.color.g, Is.GreaterThan(.8f));
                Assert.That(glow.color.b, Is.GreaterThan(.8f));
                float Depth(Transform layer) => camera.WorldToScreenPoint(layer.position).z;
                Assert.That(Depth(heart.CrystalTransform), Is.LessThan(Depth(glow.transform)));
                Assert.That(Depth(glow.transform), Is.LessThan(Depth(back.transform)));

                // Опорные точки рисунка в UV. Сравнение в плоскости камеры не зависит от разрешения Game View.
                Vector2 Project(Vector3 p) => camera.transform.InverseTransformPoint(p);
                Vector2 OnFacade(float u, float v)
                {
                    var bounds = back.sprite.bounds;
                    return Project(back.transform.TransformPoint(new Vector3(
                        Mathf.Lerp(bounds.min.x, bounds.max.x, u), Mathf.Lerp(bounds.min.y, bounds.max.y, v), 0f)));
                }
                var crystal = Project(heart.CrystalTransform.position);
                Assert.That(Vector2.Distance(crystal, OnFacade(.376f, .364f)), Is.LessThan(.055f));
                var direction = (Project(Vector3.right) - Project(Vector3.zero)).normalized;
                foreach (var (rail, z) in new[] { (OnFacade(.03f, .526f), 3.48f), (OnFacade(.03f, .244f), 2.52f) })
                {
                    var edge = Project(new Vector3(5f, BattleEnvironmentBuilder.RoadSurfaceY, z));
                    Assert.That(Vector2.Dot(edge - rail, direction), Is.InRange(.12f, .95f));
                    Assert.That(Mathf.Abs(Vector2.Dot(edge - rail, Vector2.Perpendicular(direction))), Is.LessThan(.065f));
                }
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [TestCase(1600, 720, 0, 0, 0, 0)]
        [TestCase(1600, 900, 0, 0, 0, 0)]
        [TestCase(1136, 640, 0, 0, 0, 0)]
        [TestCase(2560, 1600, 0, 0, 0, 0)]
        [TestCase(2048, 1536, 0, 0, 0, 0)]
        [TestCase(1600, 720, 80, 0, 48, 0)]
        [TestCase(1600, 720, 0, 80, 48, 0)]
        [TestCase(1600, 900, 70, 120, 0, 0)]
        [TestCase(2560, 1600, 0, 0, 96, 48)]
        [TestCase(2048, 1536, 0, 0, 40, 0)]
        public void ObservatoryHeartArmillary_StartWaveToSilhouetteGap_AtLeast15PxAcrossAllProfilesAndSafeAreas(
            int width, int height, int left, int right, int bottom, int top)
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var camera = Camera.main;
            var framing = camera.GetComponent<BattleCameraFraming>();
            var obsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                BattleEnvironmentBuilder.BattlefieldPrefabsFolder + "P_Environment_Observatory.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(obsPrefab);
            var aspect = width / (float)height;
            var prevAspect = camera.aspect;
            var prevOrtho = camera.orthographicSize;
            try
            {
                var heart = instance.GetComponentInChildren<SealHeartView>(true);
                camera.aspect = aspect;
                framing.ApplyForAspect(aspect);
                heart.Face(camera);
                heart.ResetVisuals();
                heart.Advance(SealHeartView.IdleCycleSeconds * 0.25f);

                var scale = Mathf.Min(width / 740f, height / 400f);
                var swBottomTopDownPx = top + (8f + 60f) * scale;

                float MinTopDownY(SpriteRenderer[] renderers)
                {
                    var minY = float.PositiveInfinity;
                    foreach (var sr in renderers)
                    {
                        var b = sr.sprite.bounds;
                        foreach (var c in new[]
                                 {
                                     new Vector3(b.min.x, b.min.y, 0f), new Vector3(b.min.x, b.max.y, 0f),
                                     new Vector3(b.max.x, b.min.y, 0f), new Vector3(b.max.x, b.max.y, 0f)
                                 })
                        {
                            var vp = camera.WorldToViewportPoint(sr.transform.TransformPoint(c));
                            var py = (1f - vp.y) * height;
                            if (py < minY) minY = py;
                        }
                    }
                    return minY;
                }

                var idleSprites = heart.GetComponentsInChildren<SpriteRenderer>(true)
                    .Where(sr => sr.enabled && sr.gameObject.activeInHierarchy &&
                                 sr.name != "Idle Glow" && sr.name != "Observatory Contact Shadow")
                    .ToArray();
                var idleGap = MinTopDownY(idleSprites) - swBottomTopDownPx;
                Assert.That(idleGap, Is.GreaterThanOrEqualTo(15f),
                    $"Observatory Armillary idle gap too small on {width}x{height} ({left}/{right}/{bottom}/{top}): {idleGap:F1}px");

                var minLeakY = float.PositiveInfinity;
                for (var k = 0; k < 6; k++)
                {
                    heart.ResetVisuals();
                    heart.TriggerLeakPulse();
                    heart.Advance(0.03f + k * 0.05f);
                    var leakSprites = heart.GetComponentsInChildren<SpriteRenderer>(true)
                        .Where(sr => sr.enabled && sr.gameObject.activeInHierarchy &&
                                     sr.name != "Idle Glow" && sr.name != "Observatory Contact Shadow")
                        .ToArray();
                    minLeakY = Mathf.Min(minLeakY, MinTopDownY(leakSprites));
                }
                var leakGap = minLeakY - swBottomTopDownPx;
                Assert.That(leakGap, Is.GreaterThanOrEqualTo(15f),
                    $"Observatory Armillary leak gap too small on {width}x{height} ({left}/{right}/{bottom}/{top}): {leakGap:F1}px");
            }
            finally
            {
                camera.aspect = prevAspect;
                camera.ResetAspect();
                camera.orthographicSize = prevOrtho;
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void WindGardenHeartMill_RightStepsMeetTheRoadCrystalSeatsInArchwayAndOtherMissionsStayIsolated()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var camera = Camera.main;

            // 1. Базовый префаб Сердца, Святилище, Мост, Обсерватория и Туманные террасы остаются без мельницы Сада ветров.
            var baseHeart = AssetDatabase.LoadAssetAtPath<GameObject>(BattleEnvironmentBuilder.SealHeartPrefabPath);
            Assert.That(baseHeart.transform.Find("Wind Garden Mill"), Is.Null);
            Assert.That(baseHeart.transform.Find("Wind Garden Mill Crown"), Is.Null);
            Assert.That(baseHeart.transform.Find("Sanctuary Stairs").gameObject.activeSelf, Is.True);
            Assert.That(baseHeart.GetComponent<SealHeartView>().BillboardTransform.Find("Dais").gameObject.activeSelf, Is.True);

            var sanctuaryHeart = Object.FindFirstObjectByType<SealHeartView>();
            Assert.That(sanctuaryHeart.transform.Find("Wind Garden Mill"), Is.Null);
            Assert.That(sanctuaryHeart.transform.Find("Sanctuary Temple").gameObject.activeSelf, Is.True);

            var bridge = AssetDatabase.LoadAssetAtPath<GameObject>(
                BattleEnvironmentBuilder.BattlefieldPrefabsFolder + "P_Environment_BridgeBetweenIslands.prefab");
            var bridgeHeart = bridge.GetComponentInChildren<SealHeartView>(true);
            Assert.That(bridgeHeart.transform.Find("Wind Garden Mill"), Is.Null);
            Assert.That(bridgeHeart.transform.Find("Bridge Altar").gameObject.activeSelf, Is.True);

            var observatory = AssetDatabase.LoadAssetAtPath<GameObject>(
                BattleEnvironmentBuilder.BattlefieldPrefabsFolder + "P_Environment_Observatory.prefab");
            var obsHeart = observatory.GetComponentInChildren<SealHeartView>(true);
            Assert.That(obsHeart.transform.Find("Wind Garden Mill"), Is.Null);
            Assert.That(obsHeart.transform.Find("Observatory Armillary").gameObject.activeSelf, Is.True);

            var mistTerraces = AssetDatabase.LoadAssetAtPath<GameObject>(
                BattleEnvironmentBuilder.BattlefieldPrefabsFolder + "P_Environment_MistTerraces.prefab");
            var mistHeart = mistTerraces.GetComponentInChildren<SealHeartView>(true);
            Assert.That(mistHeart.transform.Find("Wind Garden Mill"), Is.Null);
            Assert.That(mistHeart.transform.Find("Observatory Armillary"), Is.Null);
            Assert.That(mistHeart.transform.Find("Bridge Altar"), Is.Null);
            Assert.That(mistHeart.transform.Find("Sanctuary Temple"), Is.Null);
            Assert.That(mistHeart.transform.Find("Sanctuary Stairs").gameObject.activeSelf, Is.True);

            // 2. Префаб «Сада ветров» использует двухслойную компактную мельницу с правыми ступенями,
            //    открытым каменным проёмом, корректным импортом, контактной тенью и порядком глубины.
            var windPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                BattleEnvironmentBuilder.BattlefieldPrefabsFolder + "P_Environment_WindGarden.prefab");
            foreach (var child in windPrefab.GetComponentsInChildren<Transform>(true))
                Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject),
                    Is.Zero, child.name);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(windPrefab);
            try
            {
                var heart = instance.GetComponentInChildren<SealHeartView>(true);
                Assert.That(heart.transform.position, Is.EqualTo(new Vector3(1f, 0f, 2f)));
                Assert.That(heart.transform.Find("Sanctuary Temple"), Is.Null);
                Assert.That(heart.transform.Find("Bridge Altar"), Is.Null);
                Assert.That(heart.transform.Find("Observatory Armillary"), Is.Null);
                Assert.That(heart.transform.Find("Sanctuary Stairs").gameObject.activeSelf, Is.False);
                Assert.That(heart.BillboardTransform.Find("Dais").gameObject.activeSelf, Is.False);

                var back = heart.transform.Find("Wind Garden Mill").GetComponent<SpriteRenderer>();
                var crown = heart.transform.Find("Wind Garden Mill Crown").GetComponent<SpriteRenderer>();
                Assert.That(back.sprite.name, Is.EqualTo("WindGardenHeartMill"));
                Assert.That(crown.sprite.name, Is.EqualTo("WindGardenHeartMillCrown"));
                Assert.That(crown.transform.localScale, Is.EqualTo(back.transform.localScale));
                foreach (var layer in new[] { back, crown })
                {
                    Assert.That(layer.sharedMaterial.shader.name, Is.EqualTo("Veilward/InkBattleSprite"));
                    Assert.That(layer.sharedMaterial.GetFloat("_DepthWrite"), Is.EqualTo(layer == crown ? 1f : 0f), layer.name);
                    Assert.That(layer.sharedMaterial.GetFloat("_StencilWriteMask"), Is.EqualTo(0f), layer.name);
                    Assert.That(Quaternion.Angle(layer.transform.rotation, camera.transform.rotation), Is.LessThan(.01f));

                    var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(layer.sprite));
                    Assert.That(importer.alphaIsTransparency, Is.True, layer.name);
                    Assert.That(importer.mipMapsPreserveCoverage, Is.True, layer.name);
                    foreach (var platform in new[] { "iPhone", "Android" })
                    {
                        var mobile = importer.GetPlatformTextureSettings(platform);
                        Assert.That(mobile.overridden, Is.True, $"{layer.name}/{platform}");
                        Assert.That(mobile.maxTextureSize, Is.EqualTo(1024), $"{layer.name}/{platform}");
                        Assert.That(mobile.format, Is.EqualTo(TextureImporterFormat.ASTC_6x6), $"{layer.name}/{platform}");
                    }
                }

                var shadow = heart.transform.Find("Wind Garden Contact Shadow").GetComponent<SpriteRenderer>();
                Assert.That(shadow.color.a, Is.GreaterThan(.3f));
                Assert.That(shadow.sortingOrder, Is.LessThan(back.sortingOrder));

                // Проверяем истинный порядок глубины вдоль оси камеры: кристалл < бирюзовая подложка < базовый слой < верхний венец.
                var coreGlow = heart.transform.Find("Wind Garden Core Glow").GetComponent<SpriteRenderer>();
                Assert.That(coreGlow.color.g, Is.GreaterThan(.8f));
                Assert.That(coreGlow.color.b, Is.GreaterThan(.8f));
                var camFwd = camera.transform.forward;
                var camPos = camera.transform.position;
                var crystalDepth = Vector3.Dot(heart.CrystalTransform.position - camPos, camFwd);
                var coreGlowDepth = Vector3.Dot(coreGlow.transform.position - camPos, camFwd);
                var backDepth = Vector3.Dot(back.transform.position - camPos, camFwd);
                var crownDepth = Vector3.Dot(crown.transform.position - camPos, camFwd);
                var thresholdShadeDepth = Vector3.Dot(new Vector3(1.68f, BattleEnvironmentBuilder.RoadSurfaceY, 2f) - camPos, camFwd);
                Assert.That(crystalDepth, Is.LessThan(coreGlowDepth), "Crystal must sit closer to camera than turquoise core glow.");
                Assert.That(coreGlowDepth, Is.LessThan(backDepth), "Turquoise core glow must sit in front of windmill base.");
                Assert.That(backDepth, Is.LessThan(crownDepth), "Base RGBA sprite must cover Crown cut line cleanly while Crown rejects sky mist.");
                Assert.That(thresholdShadeDepth, Is.LessThan(crownDepth), "Crown depth write must sit behind approaching Shades on the threshold.");

                // Порог и обе кромки (северный и южный бордюры) арки должны точно стыковаться с последним участком дороги (2.6,2) -> (1,2).
                var bounds = back.sprite.bounds;
                Vector2 SpriteUvToViewport(float u, float v)
                {
                    var local = new Vector3(Mathf.Lerp(bounds.min.x, bounds.max.x, u),
                        Mathf.Lerp(bounds.min.y, bounds.max.y, v), 0f);
                    return camera.WorldToViewportPoint(back.transform.TransformPoint(local));
                }

                var thresholdCenterOnScreen = SpriteUvToViewport(.7470f, .1714f);
                var northCurbSpriteOnScreen = SpriteUvToViewport(.7252f, .2913f);
                var southCurbSpriteOnScreen = SpriteUvToViewport(.7688f, .0516f);
                var roadStart = (Vector2)camera.WorldToViewportPoint(new Vector3(2.60f, BattleEnvironmentBuilder.RoadSurfaceY, 2f));
                var roadEnd = (Vector2)camera.WorldToViewportPoint(new Vector3(1.00f, BattleEnvironmentBuilder.RoadSurfaceY, 2f));
                var roadNorthCurb = (Vector2)camera.WorldToViewportPoint(new Vector3(1.80f, BattleEnvironmentBuilder.RoadSurfaceY, 2.48f));
                var roadSouthCurb = (Vector2)camera.WorldToViewportPoint(new Vector3(1.80f, BattleEnvironmentBuilder.RoadSurfaceY, 1.52f));
                var direction = roadEnd - roadStart;
                var normal = new Vector2(-direction.y, direction.x).normalized;
                var halfRoadScreen = Mathf.Abs(Vector2.Dot(roadSouthCurb - roadEnd, normal));
                Assert.That(Vector2.Dot(thresholdCenterOnScreen - roadStart, direction) / direction.sqrMagnitude, Is.InRange(0f, 1f));
                Assert.That(Mathf.Abs(Vector2.Dot(thresholdCenterOnScreen - roadStart, normal)), Is.LessThan(halfRoadScreen * .25f));
                Assert.That(Vector2.Distance(northCurbSpriteOnScreen, roadNorthCurb), Is.LessThan(.004f),
                    "North curb of archway threshold must align flush with the incoming road's north curb.");
                Assert.That(Vector2.Distance(southCurbSpriteOnScreen, roadSouthCurb), Is.LessThan(.004f),
                    "South curb of archway threshold must align flush with the incoming road's south curb.");

                // Живой кристалл выровнен по вертикальной оси гнезда и читается в глубине раскрытого каменного проёма.
                var crystal = heart.CrystalTransform.Find("Crystal").GetComponent<SpriteRenderer>();
                var crystalCenterOnScreen = camera.WorldToViewportPoint(crystal.transform.position);
                var socketOnScreen = camera.WorldToViewportPoint(back.transform.position);
                var archInnerSoffitOnScreen = SpriteUvToViewport(.4596f, .3504f);
                Assert.That(crystalCenterOnScreen.x, Is.EqualTo(socketOnScreen.x).Within(.003f));
                Assert.That(crystalCenterOnScreen.y, Is.GreaterThan(socketOnScreen.y));
                Assert.That(crystalCenterOnScreen.y, Is.LessThan(archInnerSoffitOnScreen.y));
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [TestCase(1600, 720, 0, 0, 0, 0)]
        [TestCase(1600, 900, 0, 0, 0, 0)]
        [TestCase(1136, 640, 0, 0, 0, 0)]
        [TestCase(2560, 1600, 0, 0, 0, 0)]
        [TestCase(2048, 1536, 0, 0, 0, 0)]
        [TestCase(1600, 720, 80, 0, 48, 0)]
        [TestCase(1600, 720, 0, 80, 48, 0)]
        [TestCase(1600, 900, 70, 120, 0, 0)]
        [TestCase(2560, 1600, 0, 0, 96, 48)]
        [TestCase(2048, 1536, 0, 0, 40, 0)]
        public void WindGardenHeartMill_StartWaveToSilhouetteGap_AtLeast15PxAcrossAllProfilesAndSafeAreas(
            int width, int height, int left, int right, int bottom, int top)
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var camera = Camera.main;
            var framing = camera.GetComponent<BattleCameraFraming>();
            var windPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                BattleEnvironmentBuilder.BattlefieldPrefabsFolder + "P_Environment_WindGarden.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(windPrefab);
            var aspect = width / (float)height;
            var prevAspect = camera.aspect;
            var prevOrtho = camera.orthographicSize;
            try
            {
                var heart = instance.GetComponentInChildren<SealHeartView>(true);
                camera.aspect = aspect;
                framing.ApplyForAspect(aspect);
                heart.Face(camera);
                heart.ResetVisuals();
                heart.Advance(SealHeartView.IdleCycleSeconds * 0.25f);

                var scale = Mathf.Min(width / 740f, height / 400f);
                var swBottomTopDownPx = top + (8f + 60f) * scale;

                float MinTopDownY(SpriteRenderer[] renderers)
                {
                    var minY = float.PositiveInfinity;
                    foreach (var sr in renderers)
                    {
                        var b = sr.sprite.bounds;
                        foreach (var c in new[]
                                 {
                                     new Vector3(b.min.x, b.min.y, 0f), new Vector3(b.min.x, b.max.y, 0f),
                                     new Vector3(b.max.x, b.min.y, 0f), new Vector3(b.max.x, b.max.y, 0f)
                                 })
                        {
                            var vp = camera.WorldToViewportPoint(sr.transform.TransformPoint(c));
                            var py = (1f - vp.y) * height;
                            if (py < minY) minY = py;
                        }
                    }
                    return minY;
                }

                var idleSprites = heart.GetComponentsInChildren<SpriteRenderer>(true)
                    .Where(sr => sr.enabled && sr.gameObject.activeInHierarchy &&
                                 sr.name != "Idle Glow" && sr.name != "Wind Garden Contact Shadow")
                    .ToArray();
                var idleGap = MinTopDownY(idleSprites) - swBottomTopDownPx;
                Assert.That(idleGap, Is.GreaterThanOrEqualTo(15f),
                    $"Wind Garden Mill idle gap too small on {width}x{height} ({left}/{right}/{bottom}/{top}): {idleGap:F1}px");

                var minLeakY = float.PositiveInfinity;
                for (var k = 0; k < 6; k++)
                {
                    heart.ResetVisuals();
                    heart.TriggerLeakPulse();
                    heart.Advance(0.03f + k * 0.05f);
                    var leakSprites = heart.GetComponentsInChildren<SpriteRenderer>(true)
                        .Where(sr => sr.enabled && sr.gameObject.activeInHierarchy &&
                                     sr.name != "Idle Glow" && sr.name != "Wind Garden Contact Shadow")
                        .ToArray();
                    minLeakY = Mathf.Min(minLeakY, MinTopDownY(leakSprites));
                }
                var leakGap = minLeakY - swBottomTopDownPx;
                Assert.That(leakGap, Is.GreaterThanOrEqualTo(15f),
                    $"Wind Garden Mill leak gap too small on {width}x{height} ({left}/{right}/{bottom}/{top}): {leakGap:F1}px");
            }
            finally
            {
                camera.aspect = prevAspect;
                camera.ResetAspect();
                camera.orthographicSize = prevOrtho;
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void BridgeArt_SeparateBanksAndTimberUnderContinuousFlagstones()
        {
            var bridge = AssetDatabase.LoadAssetAtPath<GameObject>(
                BattleEnvironmentBuilder.BattlefieldPrefabsFolder + "P_Environment_BridgeBetweenIslands.prefab");
            Assert.That(bridge, Is.Not.Null);
            foreach (var child in bridge.GetComponentsInChildren<Transform>(true))
                Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject),
                    Is.Zero, child.name);
            foreach (var filter in bridge.GetComponentsInChildren<MeshFilter>(true))
                Assert.That(filter.sharedMesh, Is.Not.Null, filter.name);
            foreach (var renderer in bridge.GetComponentsInChildren<Renderer>(true))
                Assert.That(renderer.sharedMaterial, Is.Not.Null, renderer.name);

            var grassPath = BattleEnvironmentBuilder.BattlefieldTexturesFolder + "BridgeDayLand.png";
            foreach (var (island, offset) in new[] { ("Gate Island", 0f), ("Heart Island", .5f) })
            {
                var bank = bridge.transform.Find(island).GetComponent<MeshRenderer>().sharedMaterial;
                Assert.That(AssetDatabase.GetAssetPath(bank.GetTexture("_BaseMap")), Is.EqualTo(grassPath));
                Assert.That(bank.GetTextureScale("_BaseMap"), Is.EqualTo(new Vector2(.5f, 1)));
                Assert.That(bank.GetTextureOffset("_BaseMap"), Is.EqualTo(new Vector2(offset, 0)));
            }
            var span = bridge.transform.Find("Bridge").GetComponent<Renderer>();
            Assert.That(span.sharedMaterial.mainTexture.name, Is.EqualTo("BridgeSpan"));
            Assert.That(span.sharedMaterial.renderQueue, Is.InRange(2951, 2969));
            Assert.That(bridge.GetComponentsInChildren<MeshFilter>().Count(m => m.sharedMesh.name.EndsWith("Route")), Is.EqualTo(1));
            var importer = (TextureImporter)AssetImporter.GetAtPath(grassPath);
            Assert.That(importer.mipmapEnabled, Is.True);
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Trilinear));

            var road = bridge.transform.Find("Route");
            var materialPath = AssetDatabase.GetAssetPath(road.GetComponent<MeshRenderer>().sharedMaterial);
            Assert.That(materialPath, Is.EqualTo(BattleEnvironmentBuilder.BattlefieldMaterialsFolder + "MAT_Battle_RoadFlagstone.mat"));
            var sanctuary = AssetDatabase.LoadAssetAtPath<Mesh>(
                BattleEnvironmentBuilder.BattlefieldModelsFolder + "SanctuaryRoute.asset");
            var bridgeRoad = road.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(RepeatsPerUnit(bridgeRoad), Is.EqualTo(RepeatsPerUnit(sanctuary)).Within(.0001f));

            // Первая пара центральных вершин в двух соседних рядах поперечного профиля.
            static float RepeatsPerUnit(Mesh mesh) =>
                (mesh.uv[7].x - mesh.uv[2].x) / Vector3.Distance(mesh.vertices[7], mesh.vertices[2]);
        }

        [Test]
        public void IslandCliff_MeetsPlateauAtMatchedTextureEdge()
        {
            var top = AssetDatabase.LoadAssetAtPath<Mesh>(
                BattleEnvironmentBuilder.BattlefieldModelsFolder + "SanctuaryIslandTop.asset");
            var cliff = AssetDatabase.LoadAssetAtPath<Mesh>(
                BattleEnvironmentBuilder.BattlefieldModelsFolder + "SanctuaryIslandCliff.asset");
            var topRim = top.vertices.Skip(1).ToArray();
            Assert.That(cliff.vertices.Take(topRim.Length + 1), Is.EqualTo(topRim.Append(topRim[0])));
            Assert.That(cliff.uv.Take(topRim.Length + 1).Select(uv => uv.y), Is.All.EqualTo(1f));
            Assert.That(top.uv.All(uv => uv.x > 0f && uv.x < 1f && uv.y > 0f && uv.y < 1f), Is.True);
        }

        [TestCase(1600, 720, 5.45f)]
        [TestCase(1600, 900, 5.45f)]
        [TestCase(1136, 640, 5.45f)]
        [TestCase(2560, 1600, 5.6203125f)]
        [TestCase(2048, 1536, 6.744375f)]
        public void Ar2b01_CameraFraming_ComputesAdaptiveOrthoSizeAcrossFiveProfiles(int w, int h, float expectedOrtho)
        {
            var actual = BattleCameraFraming.ComputeOrthoSize(w / (float)h, 5.45f, 1.65f);
            Assert.That(actual, Is.EqualTo(expectedOrtho).Within(0.001f));
        }

        [Test]
        public void Ar2b01_CameraFraming_HandlesInvalidAspectsSafely()
        {
            Assert.That(BattleCameraFraming.ComputeOrthoSize(0f, 5.45f, 1.65f), Is.EqualTo(5.45f));
            Assert.That(BattleCameraFraming.ComputeOrthoSize(-1f, 5.45f, 1.65f), Is.EqualTo(5.45f));
            Assert.That(BattleCameraFraming.ComputeOrthoSize(float.NaN, 5.45f, 1.65f), Is.EqualTo(5.45f));
            Assert.That(BattleCameraFraming.ComputeOrthoSize(float.PositiveInfinity, 5.45f, 1.65f), Is.EqualTo(5.45f));
        }

        // Пять стандартных профилей из аудита PR #130 + 4 реальных safe-area сценария (включая планшет с верхней системной полосой 48 px)
        [TestCase(1600, 720, 0, 0, 0, 0)]
        [TestCase(1600, 900, 0, 0, 0, 0)]
        [TestCase(1136, 640, 0, 0, 0, 0)]
        [TestCase(2560, 1600, 0, 0, 0, 0)]
        [TestCase(2048, 1536, 0, 0, 0, 0)]
        [TestCase(1600, 720, 80, 0, 48, 0)]
        [TestCase(1600, 720, 0, 80, 48, 0)]
        [TestCase(1600, 900, 70, 120, 0, 0)]
        [TestCase(2560, 1600, 0, 0, 96, 48)]
        [TestCase(2048, 1536, 0, 0, 40, 0)]
        public void Ar2b02_StartWaveToHeartSilhouetteGap_AtLeast15PxAcrossAllProfilesAndSafeAreas(
            int width, int height, int left, int right, int bottom, int top)
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var camera = Camera.main;
            var framing = camera.GetComponent<BattleCameraFraming>();
            var heart = Object.FindFirstObjectByType<SealHeartView>();
            Assert.That(framing, Is.Not.Null);
            Assert.That(heart, Is.Not.Null);

            var aspect = width / (float)height;
            var prevAspect = camera.aspect;
            var prevOrtho = camera.orthographicSize;
            try
            {
                camera.aspect = aspect;
                framing.ApplyForAspect(aspect);
                heart.Face(camera);
                // Проверяем в пике idle-дыхания кристалла (t = 0.25 * IdleCycleSeconds, где sin = +1).
                heart.ResetVisuals();
                heart.Advance(SealHeartView.IdleCycleSeconds * 0.25f);

                var scale = Mathf.Min(width / 740f, height / 400f);
                // Точная геометрия кнопки Start Wave в Battle.unity (TopRight -78,-8, 137x60 внутри safe area)
                var swLeftPx = (width - right) - (78f + 137f) * scale;
                var swRightPx = (width - right) - 78f * scale;
                var swBottomTopDownPx = top + (8f + 60f) * scale;

                // Проекция активных слоёв Сердца Печати без фонового мягкого свечения
                var visibleSprites = heart.BillboardTransform.GetComponentsInChildren<SpriteRenderer>(true)
                    .Where(sr => sr.enabled && sr.gameObject.activeInHierarchy && sr.name != "Idle Glow")
                    .ToArray();
                Assert.That(visibleSprites, Is.Not.Empty);

                var minTopDownY = float.PositiveInfinity;
                var minX = float.PositiveInfinity;
                var maxX = float.NegativeInfinity;
                foreach (var sr in visibleSprites)
                {
                    var localBounds = sr.sprite.bounds;
                    var corners = new[]
                    {
                        new Vector3(localBounds.min.x, localBounds.min.y, 0f),
                        new Vector3(localBounds.min.x, localBounds.max.y, 0f),
                        new Vector3(localBounds.max.x, localBounds.min.y, 0f),
                        new Vector3(localBounds.max.x, localBounds.max.y, 0f),
                    };
                    foreach (var c in corners)
                    {
                        var world = sr.transform.TransformPoint(c);
                        var vp = camera.WorldToViewportPoint(world);
                        var px = vp.x * width;
                        var pyTopDown = (1f - vp.y) * height;
                        if (pyTopDown < minTopDownY) minTopDownY = pyTopDown;
                        if (px < minX) minX = px;
                        if (px > maxX) maxX = px;
                    }
                }

                var verticalGapPx = minTopDownY - swBottomTopDownPx;
                Assert.That(verticalGapPx, Is.GreaterThanOrEqualTo(15f),
                    $"StartWave->Heart idle vertical gap too small on {width}x{height} (insets {left}/{right}/{bottom}/{top}): " +
                    $"heartTop={minTopDownY:F1}px swBot={swBottomTopDownPx:F1}px gap={verticalGapPx:F1}px heartX=[{minX:F0},{maxX:F0}] swX=[{swLeftPx:F0},{swRightPx:F0}]");

                // Также проверяем зазор в активной фазе импульса прорыва (leak pulse).
                var minLeakTopDownY = float.PositiveInfinity;
                for (var k = 0; k < 6; k++)
                {
                    heart.ResetVisuals();
                    heart.TriggerLeakPulse();
                    heart.Advance(0.03f + k * 0.05f);
                    var leakSprites = heart.BillboardTransform.GetComponentsInChildren<SpriteRenderer>(true)
                        .Where(sr => sr.enabled && sr.gameObject.activeInHierarchy && sr.name != "Idle Glow")
                        .ToArray();
                    foreach (var sr in leakSprites)
                    {
                        var b = sr.sprite.bounds;
                        var corners = new[]
                        {
                            new Vector3(b.min.x, b.min.y, 0f), new Vector3(b.min.x, b.max.y, 0f),
                            new Vector3(b.max.x, b.min.y, 0f), new Vector3(b.max.x, b.max.y, 0f),
                        };
                        foreach (var c in corners)
                        {
                            var vp = camera.WorldToViewportPoint(sr.transform.TransformPoint(c));
                            var pyTopDown = (1f - vp.y) * height;
                            if (pyTopDown < minLeakTopDownY) minLeakTopDownY = pyTopDown;
                        }
                    }
                }
                var leakGapPx = minLeakTopDownY - swBottomTopDownPx;
                Assert.That(leakGapPx, Is.GreaterThanOrEqualTo(15f),
                    $"StartWave->Heart leak vertical gap too small on {width}x{height} (insets {left}/{right}/{bottom}/{top}): " +
                    $"leakTop={minLeakTopDownY:F1}px swBot={swBottomTopDownPx:F1}px gap={leakGapPx:F1}px");
            }
            finally
            {
                camera.aspect = prevAspect;
                camera.ResetAspect();
                camera.orthographicSize = prevOrtho;
                heart.ResetVisuals();
            }
        }

        [Test]
        public void Ar2b02_HeartCompactFootprint_KeepsPreTerminalRoadAndFourNeighborCellsOpen()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var heart = Object.FindFirstObjectByType<SealHeartView>();
            Assert.That(heart, Is.Not.Null);
            Assert.That(heart.transform.position, Is.EqualTo(new Vector3(5f, 0f, 2f)));

            var dais = heart.GetComponentsInChildren<SpriteRenderer>(true).Single(sr => sr.name == "Dais");
            var daisWidth = dais.sprite.bounds.size.x * Mathf.Abs(dais.transform.lossyScale.x);
            Assert.That(daisWidth, Is.LessThanOrEqualTo(1.35f), "Heart dais footprint must stay <= 1.35u.");

            var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>("Assets/_Game/Configs/EightWaveAbilityBossV2.asset");
            var sim = config.CreateSimulation();
            Assert.That(sim.Grid.GetState(new GridCoordinate(4, 2)), Is.EqualTo(GridCellState.Blocked));
            Assert.That(sim.Grid.GetState(new GridCoordinate(5, 2)), Is.EqualTo(GridCellState.Blocked));
            foreach (var neighbor in new[]
            {
                new GridCoordinate(4, 3), new GridCoordinate(5, 3),
                new GridCoordinate(4, 1), new GridCoordinate(5, 1)
            })
            {
                Assert.That(sim.Grid.GetState(neighbor), Is.EqualTo(GridCellState.Available), neighbor.ToString());
            }
        }

        [Test]
        public void Ar2b05_CalmBackdropHasThreeUnlitPlanesBehindIslandWithoutShadows()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var env = GameObject.Find(BattleEnvironmentBuilder.RootName);
            var backdrop = env.transform.Find("Sanctuary Backdrop");
            Assert.That(backdrop, Is.Not.Null);
            var planes = backdrop.GetComponentsInChildren<MeshRenderer>(true);
            Assert.That(planes.Length, Is.EqualTo(3));

            var camera = Camera.main;
            var camForward = camera.transform.forward;
            var islandBounds = env.transform.Find("Sanctuary Island").GetComponentsInChildren<Renderer>()
                .Select(r => r.bounds).ToArray();
            var maxIslandDepth = islandBounds.Max(b => Vector3.Dot(b.center - camera.transform.position, camForward) + b.extents.magnitude);

            foreach (var plane in planes)
            {
                Assert.That(plane.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
                Assert.That(plane.receiveShadows, Is.False);
                Assert.That(plane.sharedMaterial.shader.name, Is.EqualTo("Universal Render Pipeline/Unlit"));
                var depth = Vector3.Dot(plane.transform.position - camera.transform.position, camForward);
                Assert.That(depth, Is.GreaterThan(maxIslandDepth + 10f), plane.name + " must sit cleanly behind the island.");
            }
        }

        [Test]
        public void Ar2b04_SealHeartView_IdleLeakPulseFreezeAndResetContract()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var heart = Object.FindFirstObjectByType<SealHeartView>();
            Assert.That(heart, Is.Not.Null);
            try
            {
                heart.ResetVisuals();
                Assert.That(heart.IsLeakPulseActive, Is.False);
                Assert.That(heart.LeakPulseCount, Is.Zero);
                var damagedCrystal = heart.GetComponentsInChildren<SpriteRenderer>(true).Single(s => s.name == "Crystal Damaged");
                var shock = heart.GetComponentsInChildren<SpriteRenderer>(true).Single(s => s.name == "Shock Ring");
                var wisps = heart.GetComponentsInChildren<SpriteRenderer>(true).Single(s => s.name == "Void Wisps");
                Assert.That(damagedCrystal.enabled, Is.False);
                Assert.That(shock.enabled, Is.False);
                Assert.That(wisps.enabled, Is.False);

                var initialCrystalY = heart.CrystalTransform.localPosition.y;
                heart.Advance(SealHeartView.IdleCycleSeconds * 0.25f);
                Assert.That(heart.CrystalTransform.localPosition.y, Is.GreaterThan(initialCrystalY + 0.02f));
                Assert.That(heart.IsLeakPulseActive, Is.False);

                heart.TriggerLeakPulse();
                Assert.That(heart.IsLeakPulseActive, Is.True);
                Assert.That(heart.LeakPulseCount, Is.EqualTo(1));
                Assert.That(heart.LeakPulseRemaining, Is.EqualTo(SealHeartView.LeakPulseDuration).Within(0.001f));
                Assert.That(damagedCrystal.enabled, Is.True);
                Assert.That(shock.enabled, Is.True);
                Assert.That(wisps.enabled, Is.True);

                // Нулевой delta (пауза) не продвигает состояние.
                var frozenIdle = heart.IdleTime;
                var frozenLeak = heart.LeakPulseRemaining;
                heart.Advance(0f);
                Assert.That(heart.IdleTime, Is.EqualTo(frozenIdle));
                Assert.That(heart.LeakPulseRemaining, Is.EqualTo(frozenLeak));

                // После полного окна импульса эффекты чисто гаснут.
                heart.Advance(SealHeartView.LeakPulseDuration + 0.05f);
                Assert.That(heart.IsLeakPulseActive, Is.False);
                Assert.That(damagedCrystal.enabled, Is.False);
                Assert.That(shock.enabled, Is.False);
                Assert.That(wisps.enabled, Is.False);

                // ResetVisuals (Continue / New Game) мгновенно обрывает активный импульс.
                heart.TriggerLeakPulse();
                Assert.That(heart.IsLeakPulseActive, Is.True);
                heart.ResetVisuals();
                Assert.That(heart.IsLeakPulseActive, Is.False);
                Assert.That(heart.LeakPulseCount, Is.Zero);
                Assert.That(damagedCrystal.enabled, Is.False);
            }
            finally
            {
                heart.ResetVisuals();
            }
        }

        [Test]
        public void Ar2b07_SpawnToriiAndPortal_AlignedOnRoadAxisWithDepthOccludingNearPillarAndContract()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var camera = Camera.main;
            var portal = Object.FindFirstObjectByType<SpawnPortalView>();
            Assert.That(portal, Is.Not.Null, "Battle.unity must contain SpawnPortalView on Spawn Gate.");
            Assert.That(portal.transform.position, Is.EqualTo(new Vector3(-5f, 0f, -2f)));

            var threshold = portal.transform.Find("Spawn Threshold");
            Assert.That(threshold, Is.Not.Null, "Spawn Gate must have common stone Spawn Threshold.");

            var renderers = portal.GetComponentsInChildren<SpriteRenderer>(true);
            var back = renderers.Single(r => r.name == "Torii Back");
            var veil = renderers.Single(r => r.name == "Portal Veil");
            var flare = renderers.Single(r => r.name == "Portal Flare");
            var silhouette = renderers.Single(r => r.name == "Portal Silhouette");
            var front = renderers.Single(r => r.name == "Torii Front");

            portal.Face(camera);
            var camPos = camera.transform.position;
            var camFwd = camera.transform.forward;
            float Depth(Vector3 worldPos) => Vector3.Dot(worldPos - camPos, camFwd);

            var enemySpawnDepth = Depth(new Vector3(-5f, 0.6f, -2f));
            var backDepth = Depth(back.transform.position);
            var veilDepth = Depth(veil.transform.position);
            var flareDepth = Depth(flare.transform.position);
            var silDepth = Depth(silhouette.transform.position);
            var frontDepth = Depth(front.transform.position);

            Assert.That(backDepth, Is.GreaterThan(enemySpawnDepth), "Torii Back must sit behind emerging enemy center.");
            Assert.That(backDepth, Is.GreaterThan(veilDepth), "Torii Back must sit behind Portal Veil.");
            Assert.That(veilDepth, Is.GreaterThan(flareDepth), "Portal Veil must sit behind Portal Flare.");
            Assert.That(flareDepth, Is.GreaterThan(silDepth), "Portal Flare must sit behind Portal Silhouette.");
            Assert.That(silDepth, Is.GreaterThan(frontDepth), "Portal Silhouette must sit behind Torii Front.");
            Assert.That(frontDepth, Is.LessThan(enemySpawnDepth - 0.25f), "Torii Front must sit strictly in front of emerging Shade to occlude it.");
            Assert.That(front.sharedMaterial.renderQueue, Is.LessThanOrEqualTo(2500), "Torii Front must write depth (AlphaTest/Opaque).");
            Assert.That(front.sharedMaterial.GetFloat("_StencilWriteMask"), Is.EqualTo(0f), "Torii Front must not trigger enemy stencil ghosting.");

            var veilScale = veil.transform.localScale;
            var flareScale = flare.transform.localScale;
            var properties = new MaterialPropertyBlock();
            var flowId = Shader.PropertyToID("_RiftFlow");
            Vector4 ReadFlow()
            {
                veil.GetPropertyBlock(properties);
                return properties.GetVector(flowId);
            }

            try
            {
                portal.ResetVisuals();
                Assert.That(portal.IsWaveActive, Is.False);
                Assert.That(portal.IsSurgeActive, Is.False);
                Assert.That(portal.SpawnPulseCount, Is.Zero);
                Assert.That(veil.enabled, Is.True);
                Assert.That(silhouette.enabled, Is.False);
                Assert.That(veil.sharedMaterial.HasProperty(flowId), Is.True);
                var idleFlow = ReadFlow();
                Assert.That(idleFlow.x, Is.Zero);
                Assert.That(idleFlow.y, Is.GreaterThan(0f), "Mist must flow before the first wave.");

                portal.Advance(SpawnPortalView.IdleCycleSeconds * 0.25f);
                Assert.That(ReadFlow().x, Is.EqualTo(0.25f).Within(0.001f));
                portal.Advance(SpawnPortalView.IdleCycleSeconds * 0.875f);
                Assert.That(ReadFlow().x, Is.EqualTo(0.125f).Within(0.001f));

                portal.TriggerWaveActivation();
                Assert.That(portal.IsWaveActive, Is.True);
                Assert.That(portal.WaveActivationRemaining, Is.EqualTo(SpawnPortalView.WaveActivationDuration).Within(0.001f));
                portal.Advance(0.12f);
                Assert.That(silhouette.enabled, Is.True);

                portal.TriggerEnemySpawn(false);
                Assert.That(portal.SpawnPulseCount, Is.EqualTo(1));
                Assert.That(portal.EnemySurgeRemaining, Is.EqualTo(SpawnPortalView.EnemySurgeDuration).Within(0.001f));

                var frozenIdle = portal.IdleTime;
                var frozenAct = portal.WaveActivationRemaining;
                var frozenSurge = portal.EnemySurgeRemaining;
                var frozenFlow = ReadFlow();
                Assert.That(frozenFlow.y, Is.GreaterThan(idleFlow.y), "The pulse must brighten the moving wisps.");
                Assert.That(veil.transform.localScale, Is.EqualTo(veilScale), "Flow must stay within the doorway mask.");
                Assert.That(flare.transform.localScale, Is.EqualTo(flareScale), "The pulse must stay within the doorway mask.");
                portal.Advance(0f);
                Assert.That(portal.IdleTime, Is.EqualTo(frozenIdle));
                Assert.That(portal.WaveActivationRemaining, Is.EqualTo(frozenAct));
                Assert.That(portal.EnemySurgeRemaining, Is.EqualTo(frozenSurge));
                Assert.That(ReadFlow(), Is.EqualTo(frozenFlow));

                portal.Advance(2.0f);
                Assert.That(portal.IsSurgeActive, Is.False);
                Assert.That(silhouette.enabled, Is.False);

                portal.ResetVisuals();
                Assert.That(portal.IsWaveActive, Is.False);
                Assert.That(portal.SpawnPulseCount, Is.Zero);
                Assert.That(ReadFlow(), Is.EqualTo(idleFlow));
            }
            finally
            {
                portal.ResetVisuals();
            }
        }

        [TestCase("MistTerraces", "TerracesPavilion", 1)]
        [TestCase("MoonlitRuins", "RuinsApse", 1)]
        [TestCase("StormPass", "PassBastion", -1)]
        [TestCase("SunkenArchive", "ArchiveKeeper", -1)]
        [TestCase("CrimsonGate", "CrimsonBastion", -1)]
        [TestCase("LastSeal", "SealAltar", -1)]
        public void MountainFinish_UsesSingleSocketAndFacesLastSegment(string map, string art, int side)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                BattleEnvironmentBuilder.BattlefieldPrefabsFolder + $"P_Environment_{map}.prefab");
            var view = prefab.GetComponentInChildren<SealHeartView>();
            Assert.That(view.BillboardTransform.Find("Dais").gameObject.activeSelf, Is.False);
            Assert.That(view.transform.Find("Sanctuary Stairs").localPosition.x * side, Is.Positive);
            var building = view.transform.Find(art).GetComponent<SpriteRenderer>();
            Assert.That(building.sprite.name, Is.EqualTo(art));
            var floor = building.sharedMaterial;
            var road = prefab.transform.Find("Route").GetComponent<MeshRenderer>().sharedMaterial;
            Assert.That(floor.renderQueue, Is.GreaterThan(road.renderQueue).And.LessThan(3000));
            Assert.That(floor.GetFloat("_DepthWrite"), Is.Zero);
            Assert.That(floor.GetFloat("_StencilWriteMask"), Is.Zero);
            Assert.That(view.CrystalTransform.localPosition.x,
                Is.EqualTo(view.BillboardTransform.InverseTransformPoint(building.transform.position).x).Within(.0001f));
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(building.sprite));
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite));
            Assert.That(importer.isReadable, Is.False);
            Assert.That(importer.mipmapEnabled && importer.alphaIsTransparency, Is.True);
            foreach (var platform in new[] { "iPhone", "Android" })
            {
                var policy = importer.GetPlatformTextureSettings(platform);
                Assert.That(policy.overridden, Is.True);
                Assert.That(policy.maxTextureSize, Is.EqualTo(512));
                Assert.That(policy.format, Is.EqualTo(TextureImporterFormat.ASTC_6x6));
            }
        }

        [TestCase("SanctuaryDaySky", 1024, false)]
        [TestCase("SanctuaryDayLand", 2048, true)]
        [TestCase("BridgeDaySky", 1024, false)]
        [TestCase("BridgeDayLand", 2048, true)]
        [TestCase("BridgeSpan", 1024, true)]
        [TestCase("GardenDaySky", 1024, false)]
        [TestCase("GardenDayLand", 2048, true)]
        [TestCase("TerracesSky", 1024, false)]
        [TestCase("TerracesLand", 1024, true)]
        [TestCase("RuinsSky", 1024, false)]
        [TestCase("RuinsLand", 1024, true)]
        [TestCase("PassSky", 1024, false)]
        [TestCase("PassLand", 1024, true)]
        [TestCase("ArchiveSky", 1024, false)]
        [TestCase("ArchiveLand", 1024, true)]
        [TestCase("CrimsonSky", 1024, false)]
        [TestCase("CrimsonLand", 1024, true)]
        [TestCase("SealSky", 1024, false)]
        [TestCase("SealLand", 1024, true)]
        public void DayIsland_MobileTextureBudget(string name, int size, bool alpha)
        {
            var path = BattleEnvironmentBuilder.BattlefieldTexturesFolder + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Default));
            Assert.That(importer.maxTextureSize, Is.EqualTo(size));
            Assert.That(importer.isReadable, Is.False);
            Assert.That(importer.sRGBTexture && importer.mipmapEnabled, Is.True);
            Assert.That(importer.alphaIsTransparency, Is.EqualTo(alpha));
            Assert.That(importer.npotScale, Is.EqualTo(TextureImporterNPOTScale.None));
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Trilinear));
            Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
            foreach (var platform in new[] { "iPhone", "Android" })
            {
                var settings = importer.GetPlatformTextureSettings(platform);
                Assert.That(settings.overridden, Is.True);
                Assert.That(settings.maxTextureSize, Is.EqualTo(size));
                Assert.That(settings.format, Is.EqualTo(TextureImporterFormat.ASTC_6x6));
            }
        }

        [TestCase("EightWaveAbilityBossV3", "Sanctuary", "Sanctuary Island/Dawn Meadow", 81)]
        [TestCase("BridgeBetweenIslandsV2", "Bridge", "Gate Island", 6)]
        [TestCase("BridgeBetweenIslandsV2", "Bridge", "Heart Island", 9)]
        [TestCase("WindGarden", "Garden", "Garden Island", 15)]
        [TestCase("MistTerraces", "Terraces", "Plateau", 14)]
        [TestCase("MoonlitRuins", "Ruins", "Plateau", 16)]
        [TestCase("StormPass", "Pass", "Plateau", 8)]
        [TestCase("SunkenArchive", "Archive", "Plateau", 8)]
        [TestCase("CrimsonGate", "Crimson", "Plateau", 9)]
        [TestCase("LastSeal", "Seal", "Plateau", 13)]
        public void DayIsland_CoversWholeFootprintInCameraProjection(string config, string art, string plane, int count)
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var root = art == "Sanctuary" ? GameObject.Find(BattleEnvironmentBuilder.RootName).transform :
                AssetDatabase.LoadAssetAtPath<GameObject>(BattleEnvironmentBuilder.BattlefieldPrefabsFolder +
                    $"P_Environment_{(art == "Bridge" ? "BridgeBetweenIslands" : config)}.prefab").transform;
            var grid = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>($"Assets/_Game/Configs/{config}.asset")
                .CreateSimulation().Grid;
            var camera = Camera.main.transform;
            Vector2 Project(Vector3 p) => camera.InverseTransformPoint(p);
            var bounds = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/Models/InkFlameFoundation.asset").bounds;
            var surface = root.Find(plane);
            Assert.That(surface, Is.Not.Null);
            var renderer = surface.GetComponent<MeshRenderer>();
            bool mountain = plane == "Plateau";
            Assert.That(renderer.sharedMaterial.mainTexture.name, Is.EqualTo(art + (mountain ? "Land" : "DayLand")));
            Assert.That(renderer.sharedMaterial.renderQueue, Is.LessThan(2970));
            if (art == "Sanctuary")
            {
                var backdrop = root.Find("Sanctuary Backdrop");
                var clouds = backdrop.Find("Backdrop Clouds Mid").GetComponent<Renderer>().sharedMaterial;
                var mist = backdrop.Find("Backdrop Mist Near").GetComponent<Renderer>().sharedMaterial;
                Assert.That(clouds.renderQueue, Is.LessThan(mist.renderQueue));
                Assert.That(mist.renderQueue, Is.LessThan(renderer.sharedMaterial.renderQueue));
            }
            Assert.That(root.GetComponentsInChildren<Collider>(), Is.Empty);
            Assert.That(Vector3.Dot(surface.position - BattleEnvironmentBuilder.CameraLookTarget, camera.forward),
                Is.GreaterThan(8f));
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                var alpha = ObservatoryMissionTests.AlphaSampler(surface, source, Project);
                Veilward.Tests.Shared.FinalIslandMask mask = null;
                if (art is "Archive" or "Crimson" or "Seal")
                {
                    mask = new Veilward.Tests.Shared.FinalIslandMask(surface, Camera.main, art + "Land");
                    using var sha = System.Security.Cryptography.SHA256.Create();
                    var bytes = System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(renderer.sharedMaterial.mainTexture));
                    Assert.That(BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant(),
                        Is.EqualTo(mask.Sha256), "При замене рисунка заново сверить маску сухой опоры");
                    var quad = surface.GetComponent<MeshFilter>().sharedMesh;
                    var vertices = quad.vertices;
                    var uv = quad.uv;
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        Assert.That(uv[i], Is.EqualTo((Vector2)vertices[i] + Vector2.one * .5f));
                        Assert.That(vertices[i].z, Is.Zero);
                    }
                }
                if (mountain)
                {
                    Assert.That(root.GetComponentsInChildren<SealHeartView>().Length, Is.EqualTo(1));
                    Assert.That(root.GetComponentsInChildren<SpawnPortalView>().Length, Is.EqualTo(1));
                    Assert.That(root.Find("Sanctuary Backdrop/Backdrop Sky").GetComponent<MeshRenderer>().sharedMaterial.mainTexture.name,
                        Is.EqualTo(art + "Sky"));
                    var road = root.Find("Route");
                    var strip = road.GetComponent<MeshFilter>().sharedMesh.vertices.Select(road.TransformPoint).ToArray();
                    foreach (var vertex in strip)
                        Assert.That(alpha(Project(vertex)), Is.GreaterThanOrEqualTo(.95f), vertex.ToString());
                    if (mask != null)
                    {
                        // Пять вершин поперёк CreateFlagstoneStrip. Проверить и длинные пролёты между сечениями.
                        const int columns = 5;
                        Assert.That(strip.Length % columns, Is.Zero);
                        Assert.That(strip.Length, Is.GreaterThan(columns));
                        float minRoad = 1;
                        for (int i = columns; i < strip.Length; i++)
                        {
                            var a = strip[i - columns];
                            var b = strip[i];
                            int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a,b) * 200));
                            for (int j = 0; j <= n; j++)
                            {
                                var point = Vector3.Lerp(a, b, (float)j / n);
                                if (!mask.Dry(point)) Assert.Fail($"{art} road {i % columns} at {point}");
                                minRoad = Mathf.Min(minRoad, alpha(Project(point)));
                            }
                        }
                        TestContext.WriteLine($"{art} road minAlpha={minRoad:F4}");
                        Assert.That(minRoad, Is.AtLeast(.95f));
                    }
                }
                int tested = 0;
                int steps = Mathf.CeilToInt(Mathf.Max(bounds.size.x, bounds.size.z) * 200);
                var map = grid.Map;
                for (int x = map.Origin.X; x < map.Origin.X + map.Width; x++)
                for (int z = map.Origin.Y; z < map.Origin.Y + map.Height; z++)
                {
                    var cell = new GridCoordinate(x, z);
                    if (grid.GetState(cell) != GridCellState.Available) continue;
                    if (art == "Bridge" && (x < 0) != (plane == "Gate Island")) continue;
                    float minimum = 1;
                    for (int j = 0; j <= steps; j++)
                    for (int i = 0; i <= steps; i++)
                    {
                        var world = new Vector3(x + Mathf.Lerp(bounds.min.x, bounds.max.x, (float)i / steps),
                            BuildCellOverlay.IslandSurfaceY, z + Mathf.Lerp(bounds.min.z, bounds.max.z, (float)j / steps));
                        if (mask != null && !mask.Dry(world)) Assert.Fail($"{art} {cell} at {world}");
                        minimum = Mathf.Min(minimum, alpha(Project(world)));
                    }
                    TestContext.WriteLine($"{art} {cell} samples={(steps + 1) * (steps + 1)} minAlpha={minimum:F4}");
                    Assert.That(minimum, Is.AtLeast(.95f), $"{art} {cell}");
                    tested++;
                }
                Assert.That(tested, Is.EqualTo(count));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [TestCase(1600, 720)]
        [TestCase(1600, 900)]
        [TestCase(1600, 1000)]
        public void Ar2b08_BothFallsAndLowerCliffStayInFrontOfMist(int width, int height)
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var camera = Camera.main;
            var framing = camera.GetComponent<BattleCameraFraming>();
            var env = GameObject.Find(BattleEnvironmentBuilder.RootName).transform;
            var cliff = env.Find("Sanctuary Island/Dawn Meadow");
            var mist = env.Find("Sanctuary Backdrop/Backdrop Mist Near");
            var previous = camera.orthographicSize;
            try
            {
                camera.aspect = width / (float)height;
                framing.ApplyForAspect(camera.aspect);
                foreach (var vertex in cliff.GetComponent<MeshFilter>().sharedMesh.vertices)
                {
                    var point = camera.WorldToViewportPoint(cliff.TransformPoint(vertex));
                    Assert.That(point.y * height, Is.GreaterThanOrEqualTo(4f));
                    Assert.That(point.z, Is.LessThan(camera.WorldToViewportPoint(mist.position).z));
                }
                Assert.That(mist.GetComponent<Renderer>().sharedMaterial.renderQueue,
                    Is.LessThan(cliff.GetComponent<Renderer>().sharedMaterial.renderQueue));
            }
            finally
            {
                camera.ResetAspect();
                camera.orthographicSize = previous;
            }
        }

        [Test]
        public void Ar2b10_RoadStartsDirectlyInPortalThresholdWithCleanWestTurfAndCellMinus6Minus2Available()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var env = GameObject.Find(BattleEnvironmentBuilder.RootName);
            var route = env.transform.Find("Sanctuary Route");
            Assert.That(route.Find("Western Bridge Causeway"), Is.Null, "External western bridge causeway must be removed.");

            var roadSurface = route.Find("Sanctuary Path Surface");
            Assert.That(roadSurface, Is.Not.Null, "Main staggered stone masonry road surface must exist.");
            var roadVerts = roadSurface.GetComponent<MeshFilter>().sharedMesh.vertices;
            var minRoadX = roadVerts.Min(v => roadSurface.TransformPoint(v).x);
            Assert.That(minRoadX, Is.GreaterThanOrEqualTo(-5.12f), "Road masonry must start cleanly inside the Torii threshold without extending behind the gate.");
            Assert.That(minRoadX, Is.LessThanOrEqualTo(-4.95f), "Road masonry must reach all the way into the Torii threshold at (-5,-2).");

            var garden = env.transform.Find("Sanctuary Island");
            Assert.That(garden.Find("Bridge Abutment West"), Is.Null, "Broken bridge abutment must be removed.");
            Assert.That(garden.Find("Bridge Ruins Far"), Is.Null, "Broken bridge ruins must be removed.");

            var portal = Object.FindFirstObjectByType<SpawnPortalView>();
            Assert.That(portal, Is.Not.Null);
            Assert.That(portal.transform.position, Is.EqualTo(new Vector3(-5f, 0f, -2f)));

            var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>("Assets/_Game/Configs/EightWaveAbilityBossV2.asset");
            var sim = config.CreateSimulation();
            Assert.That(sim.Grid.GetState(new GridCoordinate(-6, -2)), Is.EqualTo(GridCellState.Available), "Cell (-6,-2) west of Torii must stay buildable.");
            Assert.That(sim.Path.GetPosition(0f), Is.EqualTo(new PathPosition(-5f, -2f)));
        }
    }
}
