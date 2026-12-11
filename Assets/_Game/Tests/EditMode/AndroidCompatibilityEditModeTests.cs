using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Veilward.Presentation;
using Object = UnityEngine.Object;

namespace Veilward.Tests.EditMode
{
    public sealed class AndroidCompatibilityEditModeTests
    {
        private static readonly MethodInfo ApplySafeAreaMethod = typeof(BattleHudSafeArea).GetMethod(
            "ApplySafeArea", BindingFlags.Instance | BindingFlags.NonPublic);

        [Test]
        public void And2_02_BattleHudSafeAreaClampsOutOfBoundsAndIgnoresDegenerateRects()
        {
            var host = new GameObject("SafeAreaTestCanvas", typeof(RectTransform), typeof(BattleHudSafeArea));
            var child = new GameObject("SafeRoot", typeof(RectTransform));
            child.transform.SetParent(host.transform, false);
            try
            {
                var safe = host.GetComponent<BattleHudSafeArea>();
                var childRect = (RectTransform)child.transform;
                var rootsField = typeof(BattleHudSafeArea).GetField("safeRoots", BindingFlags.Instance | BindingFlags.NonPublic);
                rootsField.SetValue(safe, new[] { childRect, null });

                // Out-of-bounds OS insets during rotation transition must clamp cleanly into [0, 1].
                ApplySafeAreaMethod.Invoke(safe, new object[] { new Rect(-24f, -10f, 1648f, 750f), new Vector2(1600f, 720f), 1f });
                Assert.That(childRect.anchorMin, Is.EqualTo(Vector2.zero));
                Assert.That(childRect.anchorMax, Is.EqualTo(Vector2.one));

                // Asymmetric valid cutout + nav insets apply normalized bounds accurately.
                ApplySafeAreaMethod.Invoke(safe, new object[] { new Rect(80f, 48f, 1424f, 672f), new Vector2(1600f, 720f), 1f });
                Assert.That(childRect.anchorMin.x, Is.EqualTo(80f / 1600f).Within(0.0001f));
                Assert.That(childRect.anchorMin.y, Is.EqualTo(48f / 720f).Within(0.0001f));
                Assert.That(childRect.anchorMax.x, Is.EqualTo(1504f / 1600f).Within(0.0001f));
                Assert.That(childRect.anchorMax.y, Is.EqualTo(1f).Within(0.0001f));

                var previousMin = childRect.anchorMin;
                var previousMax = childRect.anchorMax;

                // Inverted / outside-viewport rects must be rejected without corrupting anchors.
                ApplySafeAreaMethod.Invoke(safe, new object[] { new Rect(1700f, 0f, 100f, 720f), new Vector2(1600f, 720f), 1f });
                Assert.That(childRect.anchorMin, Is.EqualTo(previousMin));
                Assert.That(childRect.anchorMax, Is.EqualTo(previousMax));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        // TECNO Spark 40 (LandscapeLeft & LandscapeRight, punch-hole cutout + gesture bar)
        [TestCase(1600, 720, 2.0f, 80, 0, 48, 0)]
        [TestCase(1600, 720, 2.0f, 0, 80, 48, 0)]
        // Pixel 9a (LandscapeLeft & LandscapeRight, punch-hole cutout + gesture bar)
        [TestCase(2424, 1080, 2.625f, 105, 0, 63, 0)]
        [TestCase(2424, 1080, 2.625f, 0, 105, 63, 0)]
        // Narrow 16:9 Android phone with cutout + 3-button nav bar (triggers Placement Panel fit scaling)
        [TestCase(1920, 1080, 3.0f, 84, 144, 0, 0)]
        // Pixel Tablet (16:10 landscape with bottom taskbar + top status bar)
        [TestCase(2560, 1600, 2.0f, 0, 0, 96, 48)]
        public void And2_02_AndroidPhoneAndTabletLandscapeProfilesFitSafeAreaAndMeetTouchFloor(
            int width, int height, float dpr, int left, int right, int bottom, int top)
        {
            var previous = SceneManager.GetActiveScene().path;
            try
            {
                var area = new Rect(left, bottom, width - left - right, height - bottom - top);
                var screen = new Vector2(width, height);

                // 1. MainMenu + Music Modal
                EditorSceneManager.OpenScene("Assets/_Game/Scenes/MainMenu.unity");
                var (menuRoot, menuScale) = SimulateScreen(area, screen);
                var menuLogicalScale = menuScale / dpr;
                VerifyTargets(menuRoot, menuLogicalScale, "Continue Button", "Campaign Button", "Status Text", "Retry Load Button", "Music Button");
                VerifyTargets(menuRoot, menuLogicalScale, "Music Title", "Music Volume Label", "Music Volume Value", "Music Volume Slider", "Music Mute Button", "Music Close Button");
                VerifyTargets(menuRoot, menuLogicalScale, "Campaign Back Button", "Campaign Title", "Map Stars Plate",
                    "Mission Details", "Campaign Illustration Button", "Start Mission Button");

                // 2. Battle HUD, Build Strip, Tower, Inspector, Ability, Modals
                EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
                var (battleRoot, battleScale) = SimulateScreen(area, screen);
                var battleLogicalScale = battleScale / dpr;
                var catalog = Find(battleRoot, "Tower Catalog");
                var template = Find(catalog, "Catalog Button Template");
                var slots = Enumerable.Range(0, 6).Select(index =>
                {
                    var slot = Object.Instantiate(template, catalog);
                    slot.name = $"Android Catalog {index}";
                    return slot.name;
                }).ToArray();

                var placement = Object.FindFirstObjectByType<BattlePlacementController>();
                typeof(BattlePlacementController).GetField("_usesBuildStrip", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(placement, true);
                var drawer = Find(battleRoot, "Placement Panel");
                drawer.anchorMin = drawer.anchorMax = drawer.pivot = new Vector2(.5f, 0);
                drawer.anchoredPosition = new Vector2(0, 8);
                LayoutRebuilder.ForceRebuildLayoutImmediate(battleRoot);
                Canvas.ForceUpdateCanvases();
                placement.UpdateBuildDrawerFit();
                Canvas.ForceUpdateCanvases();

                var safeWidth = ((RectTransform)drawer.parent).rect.width;
                if (safeWidth >= drawer.rect.width + 16f)
                {
                    Assert.That(drawer.localScale, Is.EqualTo(Vector3.one), "Standard/wide profiles keep 1.0 build drawer scale.");
                }
                else
                {
                    Assert.That(drawer.localScale.x, Is.LessThan(1f).And.GreaterThanOrEqualTo(0.75f),
                        "Narrow cutout + 3-button nav profiles scale build drawer inside safe area.");
                }

                var warning = Find(battleRoot, "Save Warning");
                BattlePlayerHud.PositionSaveWarning(warning, belowStrip: false, warnOnLeft: false, modal: false, openingFoxVisible: true);
                VerifyTargets(battleRoot, battleLogicalScale, "Stats Panel", "Phase Plate", "Start Wave Button",
                    "Battle Speed Button", "Pause Button", "Opening Fox Panel", "Save Warning", "Tower Panel");
                BattlePlayerHud.PositionSaveWarning(warning, belowStrip: false, warnOnLeft: false, modal: false, openingFoxVisible: false);
                VerifyTargets(battleRoot, battleLogicalScale, "Stats Panel", "Phase Plate", "Next Wave Button",
                    "Battle Speed Button", "Pause Button", "Boss Panel", "Save Warning");
                var fox = Find(battleRoot, "Opening Fox Panel");
                OpeningFoxBannerController.PositionBanner(fox, onRight: true);
                VerifyTargets(battleRoot, battleLogicalScale, "Boss Panel", "Opening Fox Panel",
                    "Battle Speed Button", "Start Wave Button", "Pause Button");
                VerifyTargets(battleRoot, battleLogicalScale, "Inspect Warden", "Opening Fox Dismiss",
                    "Battle Speed Button", "Start Wave Button", "Pause Button");
                OpeningFoxBannerController.PositionBanner(fox, onRight: false);
                var phases = new[]
                {
                    new[] { "Build Stats", "Confirm Button", "Cancel Button" }.Concat(slots).ToArray(),
                    new[] { "Tower Stats", "Close Tower Button", "Upgrade Button", "Sell Button" },
                    new[] { "Enemy Inspector Details", "Close Inspector Button", "Ability Button" },
                    new[] { "Ability Status", "Confirm Ability Button", "Cancel Ability Button" },
                    new[] { "Sell Confirmation Label", "Confirm Sell Button", "Cancel Sell Button" },
                    new[] { "Choice Title", "Choice Help", "flame", "tide", "gale", "stone", "Choice Menu Button", "Cancel Element Button", "Confirm Element Button" },
                    new[] { "Result Title", "Result Details", "Result Save Status", "Result Menu Button" },
                    new[] { "Paused Label", "Resume Button", "Main Menu Button", "Pause Music Label", "Pause Music Value", "Pause Music Slider", "Pause Mute Button", "Pause Master Slider", "Pause SFX Slider", "Pause Mute All Button", "Pause Save Status", "Reactions Button", "Tutorial Action Button" },
                    new[] { "Reactions Title", "Steam Guide", "Storm Guide", "Reaction Rules", "Close Reactions Button" },
                };
                foreach (var phase in phases) VerifyTargets(battleRoot, battleLogicalScale, phase);
            }
            finally
            {
                if (!string.IsNullOrEmpty(previous))
                    EditorSceneManager.OpenScene(previous);
            }
        }

        private static (RectTransform, float) SimulateScreen(Rect area, Vector2 screen)
        {
            var scaler = Object.FindFirstObjectByType<CanvasScaler>();
            var scale = Mathf.Min(screen.x / scaler.referenceResolution.x, screen.y / scaler.referenceResolution.y);
            var canvas = scaler.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var root = (RectTransform)canvas.transform;
            root.sizeDelta = screen / scale;
            ApplySafeAreaMethod.Invoke(canvas.GetComponent<BattleHudSafeArea>(), new object[] { area, screen, scale });
            return (root, scale);
        }

        private static RectTransform Find(RectTransform root, string name) =>
            root.GetComponentsInChildren<RectTransform>(true).Single(rect => rect.name == name);

        private static void VerifyTargets(RectTransform root, float logicalScale, params string[] names)
        {
            var targets = names.Select(name => Find(root, name)).ToArray();
            foreach (var target in targets)
                for (var current = target; current != root; current = (RectTransform)current.parent)
                    current.gameObject.SetActive(true);

            LayoutRebuilder.ForceRebuildLayoutImmediate(root);
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4];
            var bounds = new Rect[targets.Length];
            for (var i = 0; i < bounds.Length; i++)
            {
                var target = targets[i];
                Assert.That(target.gameObject.activeInHierarchy, Is.True, target.name);
                target.GetWorldCorners(corners);
                var min = (Vector2)root.InverseTransformPoint(corners[0]);
                var max = (Vector2)root.InverseTransformPoint(corners[2]);
                bounds[i] = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                var safe = target;
                while (!safe.name.EndsWith(" Safe Area")) safe = (RectTransform)safe.parent;
                safe.GetWorldCorners(corners);
                var safeMin = (Vector2)root.InverseTransformPoint(corners[0]);
                var safeMax = (Vector2)root.InverseTransformPoint(corners[2]);
                Assert.That(min.x, Is.GreaterThanOrEqualTo(safeMin.x - .1f), target.name);
                Assert.That(min.y, Is.GreaterThanOrEqualTo(safeMin.y - .1f), target.name);
                Assert.That(max.x, Is.LessThanOrEqualTo(safeMax.x + .1f), target.name);
                Assert.That(max.y, Is.LessThanOrEqualTo(safeMax.y + .1f), target.name);
                if (target.TryGetComponent<Button>(out _))
                {
                    Assert.That(bounds[i].width * logicalScale, Is.GreaterThanOrEqualTo(44f), target.name);
                    Assert.That(bounds[i].height * logicalScale, Is.GreaterThanOrEqualTo(44f), target.name);
                }

                for (var j = 0; j < i; j++)
                    Assert.That(bounds[i].Overlaps(bounds[j]), Is.False, $"{target.name} overlaps {targets[j].name}");
            }
        }
    }
}
