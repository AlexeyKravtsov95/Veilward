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

                // Проекция видимых активных спрайтов Сердца Печати (Dais, Crystal, Rune Ring; без фонового мягкого свечения)
                var visibleSprites = heart.GetComponentsInChildren<SpriteRenderer>(true)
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
                    var leakSprites = heart.GetComponentsInChildren<SpriteRenderer>(true)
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
    }
}
