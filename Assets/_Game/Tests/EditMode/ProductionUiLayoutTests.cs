using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Sprites;
using Veilward.Presentation;
using Object = UnityEngine.Object;

namespace Veilward.Tests.EditMode
{
    public sealed class ProductionUiLayoutTests
    {
        [TestCase("MainMenu")]
        [TestCase("Battle")]
        public void UiRework101_AllProductionGlyphsHaveDistinctAuthoredSprites(string scene)
        {
            var previous = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            try
            {
                EditorSceneManager.OpenScene("Assets/_Game/Scenes/" + scene + ".unity");
                var glyphs = Object.FindObjectsByType<VeilwardUiGlyph>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                Assert.That(glyphs, Is.Not.Empty);
                foreach (var glyph in glyphs)
                {
                    using var serialized = new SerializedObject(glyph);
                    var artwork = serialized.FindProperty("artwork");
                    Assert.That(artwork, Is.Not.Null, $"{glyph.name} needs an authored sprite mapping.");
                    Assert.That(artwork.arraySize, Is.EqualTo(Enum.GetValues(typeof(VeilwardGlyph)).Length));
                    var sprites = Enumerable.Range(0, artwork.arraySize)
                        .Select(index => artwork.GetArrayElementAtIndex(index).objectReferenceValue as Sprite).ToArray();
                    Assert.That(sprites, Is.All.Not.Null);
                    Assert.That(sprites.Distinct().Count(), Is.EqualTo(sprites.Length));
                    Assert.That(sprites.Select(sprite => sprite.texture).Distinct().Count(), Is.EqualTo(1));
                    Assert.That(glyph.raycastTarget, Is.False);
                    var original = glyph.Glyph;
                    AssertGlyph(glyph, sprites[(int)original]);
                    glyph.Glyph = VeilwardGlyph.Lock;
                    AssertGlyph(glyph, sprites[(int)VeilwardGlyph.Lock]);
                    glyph.Glyph = original;
                    AssertGlyph(glyph, sprites[(int)original]);
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(previous))
                    EditorSceneManager.OpenScene(previous);
            }
        }

        [TestCase("MainMenu", 1136, 640, 2, 0, 0)]
        [TestCase("MainMenu", 2556, 1179, 3, 132, 63)]
        [TestCase("MainMenu", 2048, 1536, 2, 0, 40)]
        [TestCase("Battle", 1136, 640, 2, 0, 0)]
        [TestCase("Battle", 2556, 1179, 3, 132, 63)]
        [TestCase("Battle", 2048, 1536, 2, 0, 40)]
        public void Ui104_SavedControlsMeetTouchFloor(string scene, int width, int height, int dpr, int side, int bottom)
        {
            var previous = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            try
            {
                EditorSceneManager.OpenScene("Assets/_Game/Scenes/" + scene + ".unity");
                var scaler = Object.FindFirstObjectByType<CanvasScaler>();
                var safe = scaler.GetComponent<BattleHudSafeArea>();
                Assert.That(safe, Is.Not.Null);
                Assert.That(scaler.screenMatchMode, Is.EqualTo(CanvasScaler.ScreenMatchMode.Expand));
                var scale = Mathf.Min(width / scaler.referenceResolution.x, height / scaler.referenceResolution.y);
                var area = new Rect(side, bottom, width - 2 * side, height - bottom);
                var buttons = scaler.GetComponentsInChildren<Button>(true);
                Assert.That(buttons.Length, Is.GreaterThanOrEqualTo(scene == "Battle" ? 20 : 3));
                foreach (var button in buttons)
                {
                    var size = ((RectTransform)button.transform).sizeDelta * scale / dpr;
                    Assert.That(size.x, Is.GreaterThanOrEqualTo(44), button.name);
                    Assert.That(size.y, Is.GreaterThanOrEqualTo(44), button.name);
                    Assert.That(button.targetGraphic.raycastTarget, Is.True, button.name);
                    Assert.That(button.transform.GetComponentInParent<Canvas>(), Is.EqualTo(scaler.GetComponent<Canvas>()));
                }
                var apply = typeof(BattleHudSafeArea).GetMethod("ApplySafeArea",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                apply.Invoke(safe, new object[] { area, new Vector2(width, height), scale });
                Assert.That(safe.AppliedArea, Is.EqualTo(area));
                var roots = scaler.GetComponentsInChildren<RectTransform>(true).Where(rect => rect.name.EndsWith(" Safe Area")).ToArray();
                Assert.That(roots.Length, Is.GreaterThan(0));
                foreach (var root in roots)
                {
                    Assert.That(root.anchorMin, Is.EqualTo(new Vector2((float)side / width, (float)bottom / height)));
                    Assert.That(root.anchorMax, Is.EqualTo(new Vector2(1f - (float)side / width, 1f)).Using(Vector2Comparer));
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(previous))
                    EditorSceneManager.OpenScene(previous);
            }
        }

        [TestCase("Stats Panel", false, 48)]
        [TestCase("Boss Panel", false, 54)]
        [TestCase("Ability Button", true, 110)]
        [TestCase("Placement Panel", false, 86)]
        public void UiRework109_ReviewSurfacesKeepCompactBattleFootprint(string name, bool width, int limit)
        {
            var previous = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            try
            {
                EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
                var root = (RectTransform)Object.FindFirstObjectByType<CanvasScaler>().transform;
                var rect = Find(root, name).rect;
                Assert.That(width ? rect.width : rect.height, Is.LessThanOrEqualTo(limit));
            }
            finally
            {
                if (!string.IsNullOrEmpty(previous))
                    EditorSceneManager.OpenScene(previous);
            }
        }

        [TestCase(1600, 900, 2, 0, 0)]
        [TestCase(1136, 640, 2, 0, 0)]
        [TestCase(2556, 1179, 3, 132, 63)]
        [TestCase(2048, 1536, 2, 0, 40)]
        public void UiRework106_ActiveLayoutFitsSafeAreaAndSeparatesTargets(int width, int height, int dpr, int side, int bottom)
        {
            var previous = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            try
            {
                var area = new Rect(side, bottom, width - 2 * side, height - bottom);
                var screen = new Vector2(width, height);
                EditorSceneManager.OpenScene("Assets/_Game/Scenes/MainMenu.unity");
                var (menu, menuScale) = SimulateScreen(area, screen);
                VerifyTargets(menu, menuScale / dpr, "Continue Button", "Campaign Button", "Status Text", "Retry Load Button");
                VerifyTargets(menu, menuScale / dpr, "Campaign Back Button", "Start Mission Button");

                EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
                var (battle, battleScale) = SimulateScreen(area, screen);
                var logicalScale = battleScale / dpr;
                var catalog = Find(battle, "Tower Catalog");
                var template = Find(catalog, "Catalog Button Template");
                var slots = Enumerable.Range(0, 6).Select(index =>
                {
                    var slot = Object.Instantiate(template, catalog);
                    slot.name = $"Test Catalog {index}";
                    return slot.name;
                }).ToArray();

                VerifyTargets(battle, logicalScale, "Stats Panel", "Phase Plate", "Start Wave Button", "Pause Button", "Save Warning");
                VerifyTargets(battle, logicalScale, "Stats Panel", "Phase Plate", "Next Wave Button", "Pause Button", "Boss Panel", "Save Warning");
                var resultTargets = new[] { "Result Title", "Result Details", "Result Save Status", "Result Menu Button", "Retry Battle Button" };
                var phases = new[]
                {
                    new[] { "Build Stats", "Confirm Button", "Cancel Button" }.Concat(slots).ToArray(),
                    new[] { "Tower Stats", "Close Tower Button", "Upgrade Button", "Sell Button" },
                    new[] { "Enemy Inspector Details", "Close Inspector Button", "Ability Button" },
                    new[] { "Ability Status", "Confirm Ability Button", "Cancel Ability Button" },
                    new[] { "Sell Confirmation Label", "Confirm Sell Button", "Cancel Sell Button" },
                    new[] { "Choice Title", "Choice Help", "flame", "tide", "gale", "stone", "Choice Menu Button", "Cancel Element Button", "Confirm Element Button" },
                    resultTargets,
                    new[] { "Paused Label", "Resume Button", "Main Menu Button", "Pause Save Status" },
                };
                foreach (var phase in phases) VerifyTargets(battle, logicalScale, phase);
                battle.GetComponentInParent<BattlePlayerHud>().SetNextMissionVisible(true);
                VerifyTargets(battle, logicalScale, resultTargets.Append("Next Mission Button").ToArray());

                var drawer = Find(battle, "Placement Panel");
                drawer.anchorMin = drawer.anchorMax = drawer.pivot = new Vector2(.5f, 0);
                drawer.anchoredPosition = new Vector2(0, 8);
                VerifyTargets(battle, logicalScale, phases[0].Append("Save Warning").ToArray());

                drawer.anchorMin = drawer.anchorMax = drawer.pivot = new Vector2(.5f, 1);
                drawer.anchoredPosition = new Vector2(0, -78);
                var warning = Find(battle, "Save Warning");
                warning.anchorMin = warning.anchorMax = warning.pivot = Vector2.right;
                warning.anchoredPosition = new Vector2(-10, 8);
                VerifyTargets(battle, logicalScale, phases[0].Concat(new[]
                    { "Stats Panel", "Phase Plate", "Start Wave Button", "Pause Button", "Save Warning" }).ToArray());
                VerifyTargets(battle, logicalScale, "Save Warning Text", "Retry Save Button");
            }
            finally
            {
                if (!string.IsNullOrEmpty(previous))
                    EditorSceneManager.OpenScene(previous);
            }
        }

        [TestCase(1600, 720, 0, 0)]
        [TestCase(1136, 640, 0, 0)]
        [TestCase(2556, 1179, 132, 63)]
        [TestCase(2048, 1536, 0, 40)]
        public void Issue134_MainMenuButtonsShareIconSlotOpticalCenterAndTextArea(
            int width, int height, int side, int bottom)
        {
            var previous = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            Texture2D atlas = null;
            try
            {
                var area = new Rect(side, bottom, width - 2 * side, height - bottom);
                var screen = new Vector2(width, height);
                EditorSceneManager.OpenScene("Assets/_Game/Scenes/MainMenu.unity");
                var (root, scale) = SimulateScreen(area, screen);
                LayoutRebuilder.ForceRebuildLayoutImmediate(root);
                Canvas.ForceUpdateCanvases();

                var continueBtn = Find(root, "Continue Button");
                var newGameBtn = Find(root, "Campaign Button");
                Assert.That(continueBtn.rect.width, Is.EqualTo(newGameBtn.rect.width).Within(0.01f));
                Assert.That(continueBtn.rect.height, Is.EqualTo(newGameBtn.rect.height).Within(0.01f));

                var continueInRoot = BoundsIn(root, continueBtn);
                var newGameInRoot = BoundsIn(root, newGameBtn);
                Assert.That(continueInRoot.center.x, Is.EqualTo(newGameInRoot.center.x).Within(0.05f),
                    "Continue and Campaign buttons must share the same horizontal center.");

                var continueSlot = continueBtn.Find("Icon Slot") as RectTransform;
                var newGameSlot = newGameBtn.Find("Icon Slot") as RectTransform;
                Assert.That(continueSlot, Is.Not.Null, "Continue Button must have a dedicated left Icon Slot.");
                Assert.That(newGameSlot, Is.Not.Null, "Campaign Button must have a dedicated left Icon Slot.");

                var continueSlotBounds = BoundsRelativeToButtonCenter(continueBtn, continueSlot);
                var newGameSlotBounds = BoundsRelativeToButtonCenter(newGameBtn, newGameSlot);
                AssertRectEqual(continueSlotBounds, newGameSlotBounds, 0.05f, "Icon Slot bounds must match.");
                Assert.That(continueSlotBounds.center.y, Is.EqualTo(0f).Within(0.05f),
                    "Icon Slot must be centered on the vertical midline of the button.");

                var continueSymbol = continueSlot.Find("Symbol") as RectTransform;
                var newGameSymbol = newGameSlot.Find("Symbol") as RectTransform;
                Assert.That(continueSymbol, Is.Not.Null, "Continue Icon Slot must contain Symbol.");
                Assert.That(newGameSymbol, Is.Not.Null, "New Game Icon Slot must contain Symbol.");
                Assert.That(continueSymbol.GetComponent<Graphic>().raycastTarget, Is.False);
                Assert.That(newGameSymbol.GetComponent<Graphic>().raycastTarget, Is.False);

                var continueSymbolBounds = BoundsRelativeToButtonCenter(continueBtn, continueSymbol);
                var newGameSymbolBounds = BoundsRelativeToButtonCenter(newGameBtn, newGameSymbol);
                AssertContained(continueSymbolBounds, continueSlotBounds, 0.05f, "Continue Symbol must fit inside Icon Slot.");
                AssertContained(newGameSymbolBounds, newGameSlotBounds, 0.05f, "New Game Symbol must fit inside Icon Slot.");

                // Compute actual opaque ink centers of Flame and Gate from InkUi.png.
                atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                Assert.That(atlas.LoadImage(File.ReadAllBytes("Assets/_Game/Art/UI/InkAndLanterns/InkUi.png")), Is.True);
                var flameGlyph = continueSymbol.GetComponent<VeilwardUiGlyph>();
                Assert.That(flameGlyph, Is.Not.Null);
                using var serializedFlame = new SerializedObject(flameGlyph);
                var flameSprite = serializedFlame.FindProperty("artwork")
                    .GetArrayElementAtIndex((int)flameGlyph.Glyph).objectReferenceValue as Sprite;
                var gateSprite = newGameSymbol.GetComponent<Image>().sprite;
                Assert.That(flameSprite, Is.Not.Null);
                Assert.That(gateSprite, Is.Not.Null);

                var flameOptical = OpticalCenterInButton(continueSymbolBounds, atlas, flameSprite);
                var gateOptical = OpticalCenterInButton(newGameSymbolBounds, atlas, gateSprite);
                Assert.That(flameOptical.x, Is.EqualTo(continueSlotBounds.center.x).Within(0.5f),
                    "Flame icon must be optically centered horizontally in Icon Slot.");
                Assert.That(flameOptical.y, Is.EqualTo(0f).Within(0.5f),
                    "Flame icon must be optically centered vertically on button midline.");
                Assert.That(gateOptical.x, Is.EqualTo(newGameSlotBounds.center.x).Within(0.5f),
                    "Gate icon must be optically centered horizontally in Icon Slot.");
                Assert.That(gateOptical.y, Is.EqualTo(0f).Within(0.5f),
                    "Gate icon must be optically centered vertically on button midline.");
                Assert.That(Mathf.Abs(flameOptical.x - gateOptical.x), Is.LessThanOrEqualTo(0.5f),
                    "Flame and Gate optical X centers must align.");
                Assert.That(Mathf.Abs(flameOptical.y - gateOptical.y), Is.LessThanOrEqualTo(0.5f),
                    "Flame and Gate optical Y centers must align.");

                var continueLabel = continueBtn.Find("Label")?.GetComponent<Text>();
                var newGameLabel = newGameBtn.Find("Label")?.GetComponent<Text>();
                Assert.That(continueLabel, Is.Not.Null);
                Assert.That(newGameLabel, Is.Not.Null);
                Assert.That(continueLabel.raycastTarget, Is.False);
                Assert.That(newGameLabel.raycastTarget, Is.False);
                Assert.That(continueLabel.alignment, Is.EqualTo(TextAnchor.MiddleCenter));
                Assert.That(newGameLabel.alignment, Is.EqualTo(TextAnchor.MiddleCenter));
                Assert.That(continueLabel.fontSize, Is.EqualTo(newGameLabel.fontSize));
                Assert.That(continueLabel.rectTransform.offsetMin,
                    Is.EqualTo(newGameLabel.rectTransform.offsetMin).Using(Vector2Comparer),
                    "Continue and Campaign labels must share identical bottom-left insets.");
                Assert.That(continueLabel.rectTransform.offsetMax,
                    Is.EqualTo(newGameLabel.rectTransform.offsetMax).Using(Vector2Comparer),
                    "Continue and Campaign labels must share identical top-right insets.");

                var continueLabelBounds = BoundsRelativeToButtonCenter(continueBtn, continueLabel.rectTransform);
                var newGameLabelBounds = BoundsRelativeToButtonCenter(newGameBtn, newGameLabel.rectTransform);
                AssertRectEqual(continueLabelBounds, newGameLabelBounds, 0.05f, "Label areas must match.");
                Assert.That(continueLabelBounds.center.x, Is.EqualTo(0f).Within(0.05f),
                    "Label area must be horizontally centered in the button.");
                Assert.That(continueLabelBounds.center.y, Is.EqualTo(0f).Within(0.05f),
                    "Label area must be vertically centered in the button.");
                Assert.That(continueLabelBounds.xMin, Is.GreaterThanOrEqualTo(continueSlotBounds.xMax),
                    "Label area must not overlap Icon Slot.");

                // Verify English and Russian labels fit cleanly on a single line inside the shared text area.
                var pairs = new[]
                {
                    (continueLabel, "Continue"),
                    (newGameLabel, "New Game"),
                    (continueLabel, "Продолжить"),
                    (newGameLabel, "Новая игра"),
                };
                var generator = new TextGenerator();
                foreach (var (label, sample) in pairs)
                {
                    var settings = label.GetGenerationSettings(label.rectTransform.rect.size);
                    settings.scaleFactor = scale;
                    var preferredWidth = generator.GetPreferredWidth(sample, settings) / scale;
                    var preferredHeight = generator.GetPreferredHeight(sample, settings) / scale;
                    Assert.That(preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width - 4f),
                        $"'{sample}' overflows shared label width {label.rectTransform.rect.width:F1} at {width}x{height} (preferred {preferredWidth:F1}).");
                    Assert.That(preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height),
                        $"'{sample}' overflows shared label height {label.rectTransform.rect.height:F1} at {width}x{height}.");
                    Assert.That(generator.Populate(sample, settings), Is.True);
                    Assert.That(generator.lineCount, Is.EqualTo(1), $"'{sample}' must stay on a single line.");
                }
            }
            finally
            {
                if (atlas != null) Object.DestroyImmediate(atlas);
                if (!string.IsNullOrEmpty(previous))
                    EditorSceneManager.OpenScene(previous);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Pr137_CheckpointStripFitsEnglishAndRussianStatusAndRetry(bool showRetry)
        {
            var previous = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            try
            {
                EditorSceneManager.OpenScene("Assets/_Game/Scenes/MainMenu.unity");
                var (root, scale) = SimulateScreen(new Rect(0, 0, 1600, 720), new Vector2(1600, 720));
                var strip = Find(root, "Checkpoint strip");
                var status = Find(root, "Status Text").GetComponent<Text>();
                var retry = Find(root, "Retry Load Button");
                Assert.That(status.transform.parent, Is.EqualTo(strip));
                Assert.That(retry.parent, Is.EqualTo(strip));
                retry.gameObject.SetActive(showRetry);
                LayoutRebuilder.ForceRebuildLayoutImmediate(strip);

                var statusBounds = BoundsIn(strip, status.rectTransform);
                AssertContained(statusBounds, strip.rect, 0.05f, "Status must stay in the strip.");
                Assert.That(statusBounds.center.y, Is.EqualTo(strip.rect.center.y).Within(0.05f));
                if (showRetry)
                {
                    var retryBounds = BoundsIn(strip, retry);
                    AssertContained(retryBounds, strip.rect, 0.05f, "Retry must stay in the strip.");
                    Assert.That(retryBounds.center.y, Is.EqualTo(strip.rect.center.y).Within(0.05f));
                    Assert.That(statusBounds.xMax, Is.LessThan(retryBounds.xMin));
                    Assert.That(statusBounds.xMin - strip.rect.xMin,
                        Is.EqualTo(strip.rect.xMax - retryBounds.xMax).Within(0.05f));
                    AssertTextFits(retry.GetComponentInChildren<Text>(), scale, singleLine: true, "Retry", "Повторить");
                    AssertTextFits(status, scale, singleLine: false,
                        "The save is damaged.", "This save is from an incompatible version.",
                        "The save could not be read. Check storage.",
                        "Сохранение повреждено.", "Сохранение создано в несовместимой версии.",
                        "Не удалось прочитать сохранение. Проверьте хранилище.");
                }
                else
                {
                    Assert.That(statusBounds.center.x, Is.EqualTo(strip.rect.center.x).Within(0.05f));
                    Assert.That(status.alignment, Is.EqualTo(TextAnchor.MiddleCenter));
                    AssertTextFits(status, scale, singleLine: false,
                        "Saved at wave 1.", "Wave 99 is available from a backup.\nEarlier rules: all elements unlocked.",
                        "Сохранено на волне 1.", "Волна 99 доступна из резервной копии.\nПрежние правила: все стихии открыты.");
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(previous))
                    EditorSceneManager.OpenScene(previous);
            }
        }

        private static void AssertTextFits(Text label, float scale, bool singleLine, params string[] samples)
        {
            var rect = label.rectTransform.rect;
            var settings = label.GetGenerationSettings(rect.size);
            settings.scaleFactor = scale;
            var generator = new TextGenerator();
            foreach (var sample in samples)
            {
                var height = generator.GetPreferredHeight(sample, settings) / scale;
                Assert.That(height, Is.LessThanOrEqualTo(rect.height), $"'{sample}' is clipped.");
                Assert.That(generator.Populate(sample, settings), Is.True, sample);
                if (singleLine)
                    Assert.That(generator.lineCount, Is.EqualTo(1), $"'{sample}' must fit on one line.");
            }
        }

        private static Rect BoundsIn(RectTransform root, RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            var min = (Vector2)root.InverseTransformPoint(corners[0]);
            var max = (Vector2)root.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static Rect BoundsRelativeToButtonCenter(RectTransform button, RectTransform child)
        {
            var bounds = BoundsIn(button, child);
            var center = button.rect.center;
            return Rect.MinMaxRect(bounds.xMin - center.x, bounds.yMin - center.y,
                bounds.xMax - center.x, bounds.yMax - center.y);
        }

        private static Vector2 OpticalCenterInButton(Rect symbolBoundsInButton, Texture2D atlas, Sprite sprite)
        {
            var sr = sprite.rect;
            var x0 = Mathf.RoundToInt(sr.x);
            var y0 = Mathf.RoundToInt(sr.y);
            var w = Mathf.RoundToInt(sr.width);
            var h = Mathf.RoundToInt(sr.height);
            var pixels = atlas.GetPixels32();
            var atlasWidth = atlas.width;
            int minX = w, maxX = -1, minY = h, maxY = -1;
            for (var py = 0; py < h; py++)
            {
                var row = (y0 + py) * atlasWidth + x0;
                for (var px = 0; px < w; px++)
                {
                    if (pixels[row + px].a >= 10)
                    {
                        if (px < minX) minX = px;
                        if (px > maxX) maxX = px;
                        if (py < minY) minY = py;
                        if (py > maxY) maxY = py;
                    }
                }
            }

            Assert.That(maxX, Is.GreaterThanOrEqualTo(minX), $"Sprite {sprite.name} has no opaque pixels.");
            var normX = ((minX + maxX) * 0.5f + 0.5f) / w;
            var normY = ((minY + maxY) * 0.5f + 0.5f) / h;
            return new Vector2(
                Mathf.Lerp(symbolBoundsInButton.xMin, symbolBoundsInButton.xMax, normX),
                Mathf.Lerp(symbolBoundsInButton.yMin, symbolBoundsInButton.yMax, normY));
        }

        private static void AssertRectEqual(Rect a, Rect b, float tolerance, string message)
        {
            Assert.That(a.xMin, Is.EqualTo(b.xMin).Within(tolerance), message + " (xMin)");
            Assert.That(a.yMin, Is.EqualTo(b.yMin).Within(tolerance), message + " (yMin)");
            Assert.That(a.xMax, Is.EqualTo(b.xMax).Within(tolerance), message + " (xMax)");
            Assert.That(a.yMax, Is.EqualTo(b.yMax).Within(tolerance), message + " (yMax)");
        }

        private static void AssertContained(Rect inner, Rect outer, float tolerance, string message)
        {
            Assert.That(inner.xMin, Is.GreaterThanOrEqualTo(outer.xMin - tolerance), message + " (xMin)");
            Assert.That(inner.yMin, Is.GreaterThanOrEqualTo(outer.yMin - tolerance), message + " (yMin)");
            Assert.That(inner.xMax, Is.LessThanOrEqualTo(outer.xMax + tolerance), message + " (xMax)");
            Assert.That(inner.yMax, Is.LessThanOrEqualTo(outer.yMax + tolerance), message + " (yMax)");
        }

        private static void AssertGlyph(VeilwardUiGlyph glyph, Sprite sprite)
        {
            Assert.That(glyph.mainTexture, Is.EqualTo(sprite.texture));
            using var mesh = new VertexHelper();
            typeof(VeilwardUiGlyph).GetMethod("OnPopulateMesh", BindingFlags.Instance | BindingFlags.NonPublic,
                    null, new[] { typeof(VertexHelper) }, null)
                .Invoke(glyph, new object[] { mesh });
            var vertex = default(UIVertex);
            mesh.PopulateUIVertex(ref vertex, 0);
            var rectangle = DataUtility.GetOuterUV(sprite);
            Assert.That((Vector2)vertex.uv0, Is.EqualTo(new Vector2(rectangle.x, rectangle.y)).Using(Vector2Comparer));
        }

        private static (RectTransform, float) SimulateScreen(Rect area, Vector2 screen)
        {
            var scaler = Object.FindFirstObjectByType<CanvasScaler>();
            var scale = Mathf.Min(screen.x / scaler.referenceResolution.x, screen.y / scaler.referenceResolution.y);
            var canvas = scaler.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var root = (RectTransform)canvas.transform;
            root.sizeDelta = screen / scale;
            typeof(BattleHudSafeArea).GetMethod("ApplySafeArea", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(canvas.GetComponent<BattleHudSafeArea>(), new object[] { area, screen, scale });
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
                    Assert.That(bounds[i].width * logicalScale, Is.GreaterThanOrEqualTo(44), target.name);
                    Assert.That(bounds[i].height * logicalScale, Is.GreaterThanOrEqualTo(44), target.name);
                }
                for (var j = 0; j < i; j++)
                    Assert.That(bounds[i].Overlaps(bounds[j]), Is.False, $"{target.name} overlaps {targets[j].name}");
            }
        }

        private static readonly System.Collections.Generic.IEqualityComparer<Vector2> Vector2Comparer =
            new UnityEngine.TestTools.Utils.Vector2EqualityComparer(0.0001f);
    }
}
