using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Veilward.Domain;
using Veilward.Editor;
using Veilward.Presentation;

namespace Veilward.Tests.EditMode
{
    public sealed class InkBattleArtTests
    {
        [Test]
        public void Ar0a01_SavedBattleReferencesThreeDifferentLayeredFlamePrefabs()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var refs = new SerializedObject(battle).FindProperty("inkFlameLevels");
            Assert.That(refs.arraySize, Is.EqualTo(3));
            for (var i = 0; i < refs.arraySize; i++)
            {
                var view = (InkFlameView)refs.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.That(AssetDatabase.GetAssetPath(view), Is.EqualTo(InkBattleArtBuilder.Prefabs + $"Flame{i + 1}.prefab"));
                var layers = view.GetComponentsInChildren<SpriteRenderer>();
                Assert.That(layers.Length, Is.EqualTo(2));
                Assert.That(layers.Select(layer => layer.sprite.name),
                    Is.EquivalentTo(new[] { $"Flame{i + 1}Shrine", $"Flame{i + 1}Fox" }));
                Assert.That(layers.Select(layer => layer.sharedMaterial).Distinct().Count(), Is.EqualTo(1));
                Assert.That(layers[0].sharedMaterial.GetFloat("_DepthWrite"), Is.EqualTo(1f));
                Assert.That(layers[0].sharedMaterial.GetFloat("_StencilWriteMask"), Is.EqualTo(64f));
                Assert.That(view.Muzzle.parent, Is.SameAs(layers.Single(layer => layer.name == "Fox").transform.parent));
                Assert.That(view.Muzzle.position.magnitude, Is.LessThan(2f));
            }
        }

        [TestCase("Wildfire")]
        [TestCase("Magma")]
        public void ExpandedInkLayersAndAnchors(string family)
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var binding = new SerializedObject(Object.FindFirstObjectByType<BattleSceneController>());
            var stages = binding.FindProperty("ink" + family + "Levels");
            Assert.That(stages.arraySize, Is.EqualTo(3));
            for (int i = 0; i < 3; i++)
            {
                var stage = (InkHybridView)stages.GetArrayElementAtIndex(i).objectReferenceValue;
                string prefix = family + (i + 1);
                Assert.That(AssetDatabase.GetAssetPath(stage), Is.EqualTo(InkBattleArtBuilder.Prefabs + prefix + ".prefab"));
                var layers = stage.GetComponentsInChildren<SpriteRenderer>();
                Assert.That(layers.Select(l => l.sprite.name), Is.EquivalentTo(new[] { prefix + "Base", prefix + "Spirit" }));
                Assert.That(layers.Select(l => l.sharedMaterial).Distinct().Count(), Is.EqualTo(1));
                Assert.That(stage.Muzzle.parent, Is.SameAs(layers.Single(l => l.name == "Spirit").transform.parent));
                Assert.That(stage.Muzzle.position.magnitude, Is.LessThan(2f));
            }
        }

        [TestCase("Shade")]
        [TestCase("ArmoredShade")]
        [TestCase("Swarm")]
        [TestCase("Flyer")]
        [TestCase("Warden")]
        public void Ar0a01_SpiritsShareDepthContractAndHaveThreeRegisteredStrideDrawings(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(InkBattleArtBuilder.Prefabs + name + ".prefab");
            var isWarden = name == "Warden";
            Assert.That(prefab.GetComponents<EnemyStatusView>().Length, Is.EqualTo(isWarden ? 0 : 1));
            Assert.That(prefab.GetComponent<EnemyHealthBarView>(), Is.Not.Null);
            var legacy = AssetDatabase.LoadAssetAtPath<GameObject>(isWarden
                ? EnemyModelBuilder.BossPath : EnemyModelBuilder.ShadePath);
            Assert.That(prefab.GetComponentsInChildren<Collider>().Length,
                Is.EqualTo(legacy.GetComponentsInChildren<Collider>().Length));
            Assert.That(prefab.GetComponent<Renderer>().enabled, Is.False);

            var ink = prefab.GetComponentInChildren<InkEnemyView>();
            Assert.That(prefab.GetComponentInChildren<EnemyModelView>().Model, Is.SameAs(ink.transform));
            var layers = ink.GetComponentsInChildren<SpriteRenderer>();
            Assert.That(layers.Length, Is.EqualTo(2));
            Assert.That(layers[0].sprite, Is.SameAs(layers[1].sprite));
            Assert.That(layers[0].sharedMaterial.GetFloat("_DepthWrite"), Is.Zero);
            Assert.That(layers[1].sharedMaterial.GetFloat("_DepthTest"), Is.EqualTo((float)CompareFunction.Greater));
            Assert.That(layers[1].sharedMaterial.GetFloat("_StencilCompare"), Is.EqualTo((float)CompareFunction.Equal));

            var sprites = Enumerable.Range(0, 3)
                .Select(i => AssetDatabase.LoadAssetAtPath<Sprite>(InkBattleArtBuilder.Sprites + $"{name}Stride{i}.png")).ToArray();
            Assert.That(sprites.All(sprite => sprite != null), Is.True);
            Assert.That(layers[0].sprite, Is.SameAs(sprites[0]));
            Assert.That(sprites.Select(sprite => sprite.rect.size).Distinct().Count(), Is.EqualTo(1));
            Assert.That(sprites.Select(sprite => sprite.pivot).Distinct().Count(), Is.EqualTo(1));
        }

        [TestCase("Shade", 3.5f, 1.19f)]
        [TestCase("ArmoredShade", 1.95f, 1.24f)]
        [TestCase("Flyer", 4.5f, .78f)]
        [TestCase("Swarm", 4.15f, .63f)]
        [TestCase("Warden", 1.7f, 1.83f)]
        public void Procession_PosesKeepTheRegisteredCanvasAndReuseBothPasses(string family, float rate, float height)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(InkBattleArtBuilder.Prefabs + family + ".prefab");
            var root = Object.Instantiate(prefab);
            try
            {
                var ink = root.GetComponentInChildren<InkEnemyView>();
                var passes = ink.GetComponentsInChildren<SpriteRenderer>();
                var materials = passes.Select(r => r.sharedMaterial).ToArray();
                var artwork = new System.Collections.Generic.HashSet<string>();
                foreach (var phase in new[] { 0, 1, 2, 3 })
                {
                    ink.Sample((phase + .5f) / (4 * rate), true, 0, -1, false);
                    var sprite = ink.Body.sprite;
                    var index = new[] { 0, 1, 0, 2 }[phase];
                    Assert.That(sprite.name, Is.EqualTo(family + "Stride" + index));
                    Assert.That(passes[1].sprite, Is.SameAs(sprite));
                    Assert.That(ink.transform.localScale.y * sprite.bounds.size.y, Is.EqualTo(height).Within(.0001f));
                    if (phase == 2) continue;
                    var png = new Texture2D(2, 2);
                    try
                    {
                        png.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite)));
                        var pixels = png.GetPixels32();
                        artwork.Add(Hash128.Compute(png.GetRawTextureData()).ToString());
                        for (var x = 0; x < png.width; x++)
                            if (pixels[x].a != 0 || pixels[pixels.Length - x - 1].a != 0) Assert.Fail(sprite.name);
                        for (var y = 0; y < png.height; y++)
                            if (pixels[y * png.width].a != 0 || pixels[(y + 1) * png.width - 1].a != 0) Assert.Fail(sprite.name);
                        if (family == "Flyer")
                        {
                            Assert.That(png.GetPixel(96, 96).a, Is.GreaterThan(.9f));
                            Assert.That(png.GetPixel(161, new[] { 112, 156, 62 }[index]).a, Is.GreaterThan(.5f));
                        }
                    }
                    finally { Object.DestroyImmediate(png); }
                }
                Assert.That(artwork.Count, Is.EqualTo(3));
                for (int i = 0; i < 32; i++) ink.Sample(i / 30f, true, 0, -1, false);
                var start = System.GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 1000; i++) ink.Sample(i / 30f, true, 0, -1, false);
                var bytes = System.GC.GetAllocatedBytesForCurrentThread() - start;
                TestContext.WriteLine($"{family} 1000 samples: {bytes} B");
                Assert.That(bytes, Is.Zero);
                var after = ink.GetComponentsInChildren<SpriteRenderer>();
                CollectionAssert.AreEqual(passes, after);
                CollectionAssert.AreEqual(materials, after.Select(r => r.sharedMaterial));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Ar0a01_ImportRetainsAlphaPivotAndMobileSettings()
        {
            var paths = AssetDatabase.FindAssets("t:Sprite", new[] { InkBattleArtBuilder.Sprites.TrimEnd('/') })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.That(paths.Length, Is.EqualTo(78));
            foreach (var path in paths)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                var name = System.IO.Path.GetFileNameWithoutExtension(path);
                var expectedPivotX = name.EndsWith("Fox", System.StringComparison.Ordinal) ? .68f : .5f;
                var expectedPivotY = name.StartsWith("Tide", System.StringComparison.Ordinal) && name.EndsWith("Bell", System.StringComparison.Ordinal) ? .90f
                    : name.StartsWith("Tide", System.StringComparison.Ordinal) && name.EndsWith("Spirit", System.StringComparison.Ordinal) ? .05f
                    : name.StartsWith("Gale", System.StringComparison.Ordinal) && name.EndsWith("Talisman", System.StringComparison.Ordinal) ? .50f
                    : name.StartsWith("Gale", System.StringComparison.Ordinal) && name.EndsWith("Spirit", System.StringComparison.Ordinal) ? .05f
                    : name.StartsWith("Stone", System.StringComparison.Ordinal) && name.EndsWith("Seal", System.StringComparison.Ordinal) ? .50f
                    : name.StartsWith("Stone", System.StringComparison.Ordinal) && name.EndsWith("Spirit", System.StringComparison.Ordinal) ? .05f
                    : name.StartsWith("Steam", System.StringComparison.Ordinal) && name.EndsWith("Plume", System.StringComparison.Ordinal) ? .08f
                    : name.StartsWith("Steam", System.StringComparison.Ordinal) && name.EndsWith("Spirit", System.StringComparison.Ordinal) ? .05f
                    : name.StartsWith("Storm", System.StringComparison.Ordinal) && name.EndsWith("Crest", System.StringComparison.Ordinal) ? .50f
                    : name.StartsWith("Storm", System.StringComparison.Ordinal) && name.EndsWith("Carp", System.StringComparison.Ordinal) ? .14f
                    : .03f;
                Assert.That(importer.DoesSourceTextureHaveAlpha(), Is.True, path);
                Assert.That(importer.alphaIsTransparency, Is.True, path);
                Assert.That(importer.isReadable, Is.False, path);
                Assert.That(sprite.texture.mipmapCount, Is.GreaterThan(1), path);
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Trilinear), path);
                Assert.That(importer.mipMapsPreserveCoverage,
                    Is.EqualTo(name.StartsWith("Flame", System.StringComparison.Ordinal) ||
                        name.StartsWith("Tide", System.StringComparison.Ordinal) ||
                        name.StartsWith("Gale", System.StringComparison.Ordinal) ||
                        name.StartsWith("Stone", System.StringComparison.Ordinal) ||
                        name.StartsWith("Steam", System.StringComparison.Ordinal) ||
                        name.StartsWith("Storm", System.StringComparison.Ordinal) ||
                        name.StartsWith("Wildfire", System.StringComparison.Ordinal) ||
                        name.StartsWith("Magma", System.StringComparison.Ordinal)), path);
                Assert.That(sprite.pivot.x / sprite.rect.width, Is.EqualTo(expectedPivotX).Within(.002f), path);
                Assert.That(sprite.pivot.y / sprite.rect.height, Is.EqualTo(expectedPivotY).Within(.002f), path);
                Assert.That(sprite.rect.size.x, Is.LessThanOrEqualTo(512f), path);
                Assert.That(sprite.rect.size.y, Is.LessThanOrEqualTo(512f), path);
                Assert.That(importer.GetPlatformTextureSettings("iPhone").format, Is.EqualTo(TextureImporterFormat.ASTC_6x6), path);
            }
        }

        [Test]
        public void Ar1a01_SavedBattleReferencesThreeDifferentLayeredTidePrefabs()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var flameRefs = new SerializedObject(battle).FindProperty("inkFlameLevels");
            var tideRefs = new SerializedObject(battle).FindProperty("inkTideLevels");
            Assert.That(tideRefs.arraySize, Is.EqualTo(3));

            var sharedFoundation = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/Models/InkFlameFoundation.asset");
            var sharedStone = AssetDatabase.LoadAssetAtPath<Material>(InkBattleArtBuilder.FoundationMaterialPath);
            var flameMaterial = ((InkFlameView)flameRefs.GetArrayElementAtIndex(0).objectReferenceValue)
                .GetComponentInChildren<SpriteRenderer>().sharedMaterial;

            var distinctShrines = new System.Collections.Generic.HashSet<Sprite>();
            var distinctBells = new System.Collections.Generic.HashSet<Sprite>();
            var distinctSpirits = new System.Collections.Generic.HashSet<Sprite>();

            for (var i = 0; i < tideRefs.arraySize; i++)
            {
                var view = (InkTideView)tideRefs.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.That(view, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(view), Is.EqualTo(InkBattleArtBuilder.Prefabs + $"Tide{i + 1}.prefab"));

                var foundationFilter = view.GetComponentInChildren<MeshFilter>();
                var foundationRenderer = view.GetComponentInChildren<MeshRenderer>();
                Assert.That(foundationFilter.sharedMesh, Is.SameAs(sharedFoundation));
                Assert.That(foundationRenderer.sharedMaterial, Is.SameAs(sharedStone));

                var layers = view.GetComponentsInChildren<SpriteRenderer>();
                Assert.That(layers.Length, Is.EqualTo(3));
                Assert.That(layers.Select(layer => layer.sprite.name),
                    Is.EquivalentTo(new[] { $"Tide{i + 1}Shrine", $"Tide{i + 1}Bell", $"Tide{i + 1}Spirit" }));
                Assert.That(layers.Select(layer => layer.sharedMaterial).Distinct().Single(), Is.SameAs(flameMaterial));
                Assert.That(flameMaterial.GetFloat("_DepthWrite"), Is.EqualTo(1f));
                Assert.That(flameMaterial.GetFloat("_StencilWriteMask"), Is.EqualTo(64f));

                Assert.That(view.Bell, Is.SameAs(layers.Single(layer => layer.name == "Bell").transform.parent));
                Assert.That(view.Spirit, Is.SameAs(layers.Single(layer => layer.name == "Spirit").transform.parent));
                Assert.That(view.Muzzle, Is.Not.Null);
                Assert.That(view.Muzzle.parent, Is.SameAs(view.Bell));
                Assert.That(view.Muzzle.position.magnitude, Is.LessThan(2f));

                distinctShrines.Add(layers.Single(layer => layer.name == "Shrine").sprite);
                distinctBells.Add(layers.Single(layer => layer.name == "Bell").sprite);
                distinctSpirits.Add(layers.Single(layer => layer.name == "Spirit").sprite);
            }

            Assert.That(distinctShrines.Count, Is.EqualTo(3));
            Assert.That(distinctBells.Count, Is.EqualTo(3));
            Assert.That(distinctSpirits.Count, Is.EqualTo(3));
        }

        [Test]
        public void Ar1a02_TideBindingUsesInkWhenConfiguredAndPreservesFallbackWithoutInk()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/TestTower.prefab");
            var legacyRoot = Object.Instantiate(prefab);
            var inkRoot = Object.Instantiate(prefab);
            try
            {
                var legacyBinding = legacyRoot.GetComponent<FlameModelBinding>();
                Assert.That(legacyBinding.Apply(new TowerDefinitionId("tide"), 1), Is.True);
                Assert.That(legacyBinding.Model.GetComponent<InkTideView>(), Is.Null);
                Assert.That(legacyBinding.Model.GetComponentsInChildren<MeshFilter>().Length, Is.EqualTo(2));

                inkRoot.transform.position = new Vector3(1f, BattleSceneController.TowerRootY, -1f);
                var inkBinding = battle.ConfigureTowerVisual(inkRoot.transform);
                for (var level = 1; level <= 3; level++)
                {
                    Assert.That(inkBinding.Apply(new TowerDefinitionId("tide"), level), Is.True);
                    var view = inkBinding.Model.GetComponent<InkTideView>();
                    Assert.That(view, Is.Not.Null);
                    Assert.That(inkBinding.Model.name, Is.EqualTo("TIDE L" + level));
                    Assert.That(inkBinding.ShotSource, Is.SameAs(view.Muzzle));
                    Assert.That(inkBinding.Model.position.y, Is.EqualTo(BuildCellOverlay.IslandSurfaceY).Within(.0001f));
                    Assert.That(inkRoot.transform.Find("Foundation").GetComponent<Renderer>().enabled, Is.False);
                    // Re-applying same type+level reuses the same instance without cloning materials.
                    var sameModel = inkBinding.Model;
                    Assert.That(inkBinding.Apply(new TowerDefinitionId("tide"), level), Is.True);
                    Assert.That(inkBinding.Model, Is.SameAs(sameModel));
                }

                // Unsupported level falls back cleanly to graybox without leaving active Tide model.
                Assert.That(inkBinding.Apply(new TowerDefinitionId("tide"), 4), Is.False);
                Assert.That(inkBinding.Model, Is.Null);
                Assert.That(inkRoot.transform.Find("Foundation").GetComponent<Renderer>().enabled, Is.True);

                // Alternating FLAME <-> TIDE replaces cleanly.
                Assert.That(inkBinding.Apply(new TowerDefinitionId("flame"), 1), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkFlameView>(), Is.Not.Null);
                Assert.That(inkBinding.Apply(new TowerDefinitionId("tide"), 2), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkTideView>(), Is.Not.Null);
            }
            finally
            {
                Object.DestroyImmediate(legacyRoot);
                Object.DestroyImmediate(inkRoot);
            }
        }

        [Test]
        public void Ar1a04_InkTideViewAnimatesBellAndSpiritIndependentlyAndReactsToShot()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var camera = Camera.main;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(InkBattleArtBuilder.Prefabs + "Tide1.prefab");
            var instance = Object.Instantiate(prefab);
            try
            {
                var view = instance.GetComponent<InkTideView>();
                view.Face(camera);
                var rootPos = instance.transform.localPosition;
                var rootScale = instance.transform.localScale;
                var bellRestRot = view.Bell.localRotation;
                var spiritRestPos = view.Spirit.localPosition;
                var spiritRestRot = view.Spirit.localRotation;

                // Zero delta leaves transforms unchanged.
                view.Advance(0f);
                Assert.That(view.Bell.localRotation, Is.EqualTo(bellRestRot));
                Assert.That(view.Spirit.localPosition, Is.EqualTo(spiritRestPos));

                // Idle advances both bell pendulum and spirit independently without pulsing the root.
                view.Advance(.45f);
                Assert.That(instance.transform.localPosition, Is.EqualTo(rootPos));
                Assert.That(instance.transform.localScale, Is.EqualTo(rootScale));
                Assert.That(view.Bell.localRotation, Is.Not.EqualTo(bellRestRot));
                Assert.That(view.Spirit.localPosition, Is.Not.EqualTo(spiritRestPos));
                Assert.That(view.Spirit.localRotation, Is.Not.EqualTo(spiritRestRot));

                // Aim turns spirit toward target side; Recoil drives stronger toll + strike deflection.
                var beforeShotBellAngle = Quaternion.Angle(bellRestRot, view.Bell.localRotation);
                var beforeShotSpiritAngle = Quaternion.Angle(spiritRestRot, view.Spirit.localRotation);
                var leftTarget = instance.transform.position - camera.transform.right * 3f;
                view.Aim(leftTarget);
                Assert.That(view.Spirit.localScale.x, Is.EqualTo(-1f));
                view.Recoil();
                view.Advance(.09f);
                Assert.That(Quaternion.Angle(bellRestRot, view.Bell.localRotation), Is.GreaterThan(beforeShotBellAngle));
                Assert.That(Quaternion.Angle(spiritRestRot, view.Spirit.localRotation), Is.GreaterThan(beforeShotSpiritAngle));
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test]
        public void Ar1b01_SavedBattleReferencesThreeDifferentLayeredGalePrefabs()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var flameRefs = new SerializedObject(battle).FindProperty("inkFlameLevels");
            var galeRefs = new SerializedObject(battle).FindProperty("inkGaleLevels");
            Assert.That(galeRefs.arraySize, Is.EqualTo(3));

            var sharedFoundation = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/Models/InkFlameFoundation.asset");
            var sharedStone = AssetDatabase.LoadAssetAtPath<Material>(InkBattleArtBuilder.FoundationMaterialPath);
            var flameMaterial = ((InkFlameView)flameRefs.GetArrayElementAtIndex(0).objectReferenceValue)
                .GetComponentInChildren<SpriteRenderer>().sharedMaterial;

            var distinctShrines = new System.Collections.Generic.HashSet<Sprite>();
            var distinctTalismans = new System.Collections.Generic.HashSet<Sprite>();
            var distinctSpirits = new System.Collections.Generic.HashSet<Sprite>();

            for (var i = 0; i < galeRefs.arraySize; i++)
            {
                var view = (InkGaleView)galeRefs.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.That(view, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(view), Is.EqualTo(InkBattleArtBuilder.Prefabs + $"Gale{i + 1}.prefab"));

                var foundationFilter = view.GetComponentInChildren<MeshFilter>();
                var foundationRenderer = view.GetComponentInChildren<MeshRenderer>();
                Assert.That(foundationFilter.sharedMesh, Is.SameAs(sharedFoundation));
                Assert.That(foundationRenderer.sharedMaterial, Is.SameAs(sharedStone));

                var layers = view.GetComponentsInChildren<SpriteRenderer>();
                Assert.That(layers.Length, Is.EqualTo(3));
                Assert.That(layers.Select(layer => layer.sprite.name),
                    Is.EquivalentTo(new[] { $"Gale{i + 1}Shrine", $"Gale{i + 1}Talisman", $"Gale{i + 1}Spirit" }));
                Assert.That(layers.Select(layer => layer.sharedMaterial).Distinct().Single(), Is.SameAs(flameMaterial));
                Assert.That(flameMaterial.GetFloat("_DepthWrite"), Is.EqualTo(1f));
                Assert.That(flameMaterial.GetFloat("_StencilWriteMask"), Is.EqualTo(64f));

                Assert.That(view.Talisman, Is.SameAs(layers.Single(layer => layer.name == "Talisman").transform.parent));
                Assert.That(view.Spirit, Is.SameAs(layers.Single(layer => layer.name == "Spirit").transform.parent));
                Assert.That(view.Muzzle, Is.Not.Null);
                Assert.That(view.Muzzle.parent, Is.SameAs(view.Spirit));
                Assert.That(view.Muzzle.position.magnitude, Is.LessThan(2f));

                distinctShrines.Add(layers.Single(layer => layer.name == "Shrine").sprite);
                distinctTalismans.Add(layers.Single(layer => layer.name == "Talisman").sprite);
                distinctSpirits.Add(layers.Single(layer => layer.name == "Spirit").sprite);
            }

            Assert.That(distinctShrines.Count, Is.EqualTo(3));
            Assert.That(distinctTalismans.Count, Is.EqualTo(3));
            Assert.That(distinctSpirits.Count, Is.EqualTo(3));
        }

        [Test]
        public void Ar1b02_GaleBindingUsesInkWhenConfiguredAndPreservesFallbackWithoutInk()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/TestTower.prefab");
            var legacyRoot = Object.Instantiate(prefab);
            var inkRoot = Object.Instantiate(prefab);
            try
            {
                var legacyBinding = legacyRoot.GetComponent<FlameModelBinding>();
                Assert.That(legacyBinding.Apply(new TowerDefinitionId("gale"), 1), Is.True);
                Assert.That(legacyBinding.Model.GetComponent<InkGaleView>(), Is.Null);
                Assert.That(legacyBinding.Model.GetComponentsInChildren<MeshFilter>().Length, Is.EqualTo(2));

                inkRoot.transform.position = new Vector3(1f, BattleSceneController.TowerRootY, -1f);
                var inkBinding = battle.ConfigureTowerVisual(inkRoot.transform);
                for (var level = 1; level <= 3; level++)
                {
                    Assert.That(inkBinding.Apply(new TowerDefinitionId("gale"), level), Is.True);
                    var view = inkBinding.Model.GetComponent<InkGaleView>();
                    Assert.That(view, Is.Not.Null);
                    Assert.That(inkBinding.Model.name, Is.EqualTo("GALE L" + level));
                    Assert.That(inkBinding.ShotSource, Is.SameAs(view.Muzzle));
                    Assert.That(inkBinding.Model.position.y, Is.EqualTo(BuildCellOverlay.IslandSurfaceY).Within(.0001f));
                    Assert.That(inkRoot.transform.Find("Foundation").GetComponent<Renderer>().enabled, Is.False);
                    var sameModel = inkBinding.Model;
                    Assert.That(inkBinding.Apply(new TowerDefinitionId("gale"), level), Is.True);
                    Assert.That(inkBinding.Model, Is.SameAs(sameModel));
                }

                // Unsupported level falls back cleanly to graybox without leaving active Gale model.
                Assert.That(inkBinding.Apply(new TowerDefinitionId("gale"), 4), Is.False);
                Assert.That(inkBinding.Model, Is.Null);
                Assert.That(inkRoot.transform.Find("Foundation").GetComponent<Renderer>().enabled, Is.True);

                // Alternating FLAME <-> TIDE <-> GALE replaces cleanly.
                Assert.That(inkBinding.Apply(new TowerDefinitionId("flame"), 1), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkFlameView>(), Is.Not.Null);
                Assert.That(inkBinding.Apply(new TowerDefinitionId("tide"), 2), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkTideView>(), Is.Not.Null);
                Assert.That(inkBinding.Apply(new TowerDefinitionId("gale"), 3), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkGaleView>(), Is.Not.Null);
            }
            finally
            {
                Object.DestroyImmediate(legacyRoot);
                Object.DestroyImmediate(inkRoot);
            }
        }

        [Test]
        public void Ar1b04_InkGaleViewAnimatesTalismanAndSpiritIndependentlyAndReactsToShot()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var camera = Camera.main;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(InkBattleArtBuilder.Prefabs + "Gale1.prefab");
            var instance = Object.Instantiate(prefab);
            try
            {
                var view = instance.GetComponent<InkGaleView>();
                view.Face(camera);
                var rootPos = instance.transform.localPosition;
                var rootScale = instance.transform.localScale;
                var talismanRestPos = view.Talisman.localPosition;
                var talismanRestRot = view.Talisman.localRotation;
                var spiritRestPos = view.Spirit.localPosition;
                var spiritRestRot = view.Spirit.localRotation;

                // Zero delta leaves transforms and clock unchanged.
                view.Advance(0f);
                Assert.That(view.Clock, Is.EqualTo(0f));
                Assert.That(view.Talisman.localPosition, Is.EqualTo(talismanRestPos));
                Assert.That(view.Talisman.localRotation, Is.EqualTo(talismanRestRot));
                Assert.That(view.Spirit.localPosition, Is.EqualTo(spiritRestPos));

                // Idle advances both talisman and spirit independently without pulsing the root.
                view.Advance(.45f);
                Assert.That(view.Clock, Is.EqualTo(.45f).Within(.0001f));
                Assert.That(instance.transform.localPosition, Is.EqualTo(rootPos));
                Assert.That(instance.transform.localScale, Is.EqualTo(rootScale));
                Assert.That(view.Talisman.localPosition, Is.Not.EqualTo(talismanRestPos));
                Assert.That(view.Talisman.localRotation, Is.Not.EqualTo(talismanRestRot));
                Assert.That(view.Spirit.localPosition, Is.Not.EqualTo(spiritRestPos));
                Assert.That(view.Spirit.localRotation, Is.Not.EqualTo(spiritRestRot));

                // Aim flips spirit (and muzzle) toward target side; Recoil drives stronger fan flick + talisman gust flare.
                var beforeShotTalismanAngle = Quaternion.Angle(talismanRestRot, view.Talisman.localRotation);
                var beforeShotSpiritAngle = Quaternion.Angle(spiritRestRot, view.Spirit.localRotation);
                var rightMuzzleX = Vector3.Dot(view.Muzzle.position - view.Spirit.position, camera.transform.right);
                var leftTarget = instance.transform.position - camera.transform.right * 3f;
                view.Aim(leftTarget);
                Assert.That(view.Spirit.localScale.x, Is.EqualTo(-1f));
                var leftMuzzleX = Vector3.Dot(view.Muzzle.position - view.Spirit.position, camera.transform.right);
                Assert.That(rightMuzzleX, Is.GreaterThan(0f));
                Assert.That(leftMuzzleX, Is.LessThan(0f));
                view.Recoil();
                view.Advance(.07f);
                Assert.That(Quaternion.Angle(talismanRestRot, view.Talisman.localRotation), Is.GreaterThan(beforeShotTalismanAngle));
                Assert.That(Quaternion.Angle(spiritRestRot, view.Spirit.localRotation), Is.GreaterThan(beforeShotSpiritAngle));
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test]
        public void Ar1c01_SavedBattleReferencesThreeDifferentLayeredStonePrefabs()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var flameRefs = new SerializedObject(battle).FindProperty("inkFlameLevels");
            var stoneRefs = new SerializedObject(battle).FindProperty("inkStoneLevels");
            Assert.That(stoneRefs.arraySize, Is.EqualTo(3));

            var sharedFoundation = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/Models/InkFlameFoundation.asset");
            var sharedStone = AssetDatabase.LoadAssetAtPath<Material>(InkBattleArtBuilder.FoundationMaterialPath);
            var flameMaterial = ((InkFlameView)flameRefs.GetArrayElementAtIndex(0).objectReferenceValue)
                .GetComponentInChildren<SpriteRenderer>().sharedMaterial;

            var distinctShrines = new System.Collections.Generic.HashSet<Sprite>();
            var distinctSeals = new System.Collections.Generic.HashSet<Sprite>();
            var distinctSpirits = new System.Collections.Generic.HashSet<Sprite>();

            for (var i = 0; i < stoneRefs.arraySize; i++)
            {
                var view = (InkStoneView)stoneRefs.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.That(view, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(view), Is.EqualTo(InkBattleArtBuilder.Prefabs + $"Stone{i + 1}.prefab"));

                var foundationFilter = view.GetComponentInChildren<MeshFilter>();
                var foundationRenderer = view.GetComponentInChildren<MeshRenderer>();
                Assert.That(foundationFilter.sharedMesh, Is.SameAs(sharedFoundation));
                Assert.That(foundationRenderer.sharedMaterial, Is.SameAs(sharedStone));

                var layers = view.GetComponentsInChildren<SpriteRenderer>();
                Assert.That(layers.Length, Is.EqualTo(3));
                Assert.That(layers.Select(layer => layer.sprite.name),
                    Is.EquivalentTo(new[] { $"Stone{i + 1}Shrine", $"Stone{i + 1}Seal", $"Stone{i + 1}Spirit" }));
                Assert.That(layers.Select(layer => layer.sharedMaterial).Distinct().Single(), Is.SameAs(flameMaterial));
                Assert.That(flameMaterial.GetFloat("_DepthWrite"), Is.EqualTo(1f));
                Assert.That(flameMaterial.GetFloat("_StencilWriteMask"), Is.EqualTo(64f));

                Assert.That(view.Seal, Is.SameAs(layers.Single(layer => layer.name == "Seal").transform.parent));
                Assert.That(view.Spirit, Is.SameAs(layers.Single(layer => layer.name == "Spirit").transform.parent));
                Assert.That(view.Muzzle, Is.Not.Null);
                Assert.That(view.Muzzle.parent, Is.SameAs(view.Spirit));
                Assert.That(view.Muzzle.position.magnitude, Is.LessThan(2f));

                distinctShrines.Add(layers.Single(layer => layer.name == "Shrine").sprite);
                distinctSeals.Add(layers.Single(layer => layer.name == "Seal").sprite);
                distinctSpirits.Add(layers.Single(layer => layer.name == "Spirit").sprite);
            }

            Assert.That(distinctShrines.Count, Is.EqualTo(3));
            Assert.That(distinctSeals.Count, Is.EqualTo(3));
            Assert.That(distinctSpirits.Count, Is.EqualTo(3));
        }

        [Test]
        public void Ar1c02_StoneBindingUsesInkWhenConfiguredAndPreservesFallbackWithoutInk()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/TestTower.prefab");
            var legacyRoot = Object.Instantiate(prefab);
            var inkRoot = Object.Instantiate(prefab);
            try
            {
                var legacyBinding = legacyRoot.GetComponent<FlameModelBinding>();
                Assert.That(legacyBinding.Apply(new TowerDefinitionId("stone"), 1), Is.True);
                Assert.That(legacyBinding.Model.GetComponent<InkStoneView>(), Is.Null);
                Assert.That(legacyBinding.Model.GetComponentsInChildren<MeshFilter>().Length, Is.EqualTo(2));

                inkRoot.transform.position = new Vector3(1f, BattleSceneController.TowerRootY, -1f);
                var inkBinding = battle.ConfigureTowerVisual(inkRoot.transform);
                for (var level = 1; level <= 3; level++)
                {
                    Assert.That(inkBinding.Apply(new TowerDefinitionId("stone"), level), Is.True);
                    var view = inkBinding.Model.GetComponent<InkStoneView>();
                    Assert.That(view, Is.Not.Null);
                    Assert.That(inkBinding.Model.name, Is.EqualTo("STONE L" + level));
                    Assert.That(inkBinding.ShotSource, Is.SameAs(view.Muzzle));
                    Assert.That(inkBinding.Model.position.y, Is.EqualTo(BuildCellOverlay.IslandSurfaceY).Within(.0001f));
                    Assert.That(inkRoot.transform.Find("Foundation").GetComponent<Renderer>().enabled, Is.False);
                    var sameModel = inkBinding.Model;
                    Assert.That(inkBinding.Apply(new TowerDefinitionId("stone"), level), Is.True);
                    Assert.That(inkBinding.Model, Is.SameAs(sameModel));
                }

                // Unsupported level falls back cleanly to graybox without leaving active Stone model.
                Assert.That(inkBinding.Apply(new TowerDefinitionId("stone"), 4), Is.False);
                Assert.That(inkBinding.Model, Is.Null);
                Assert.That(inkRoot.transform.Find("Foundation").GetComponent<Renderer>().enabled, Is.True);

                // Alternating FLAME <-> TIDE <-> GALE <-> STONE replaces cleanly.
                Assert.That(inkBinding.Apply(new TowerDefinitionId("flame"), 1), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkFlameView>(), Is.Not.Null);
                Assert.That(inkBinding.Apply(new TowerDefinitionId("tide"), 2), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkTideView>(), Is.Not.Null);
                Assert.That(inkBinding.Apply(new TowerDefinitionId("gale"), 3), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkGaleView>(), Is.Not.Null);
                Assert.That(inkBinding.Apply(new TowerDefinitionId("stone"), 2), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkStoneView>(), Is.Not.Null);
            }
            finally
            {
                Object.DestroyImmediate(legacyRoot);
                Object.DestroyImmediate(inkRoot);
            }
        }

        [Test]
        public void Ar1c04_InkStoneViewAnimatesSealAndSpiritIndependentlyAndReactsToShot()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var camera = Camera.main;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(InkBattleArtBuilder.Prefabs + "Stone1.prefab");
            var instance = Object.Instantiate(prefab);
            try
            {
                var view = instance.GetComponent<InkStoneView>();
                view.Face(camera);
                var rootPos = instance.transform.localPosition;
                var rootScale = instance.transform.localScale;
                var sealRestPos = view.Seal.localPosition;
                var sealRestRot = view.Seal.localRotation;
                var spiritRestPos = view.Spirit.localPosition;
                var spiritRestRot = view.Spirit.localRotation;

                // Zero delta leaves transforms and clock unchanged.
                view.Advance(0f);
                Assert.That(view.Clock, Is.EqualTo(0f));
                Assert.That(view.Seal.localPosition, Is.EqualTo(sealRestPos));
                Assert.That(view.Seal.localRotation, Is.EqualTo(sealRestRot));
                Assert.That(view.Spirit.localPosition, Is.EqualTo(spiritRestPos));

                // Idle advances both seal and spirit independently without pulsing the root.
                view.Advance(.45f);
                Assert.That(view.Clock, Is.EqualTo(.45f).Within(.0001f));
                Assert.That(instance.transform.localPosition, Is.EqualTo(rootPos));
                Assert.That(instance.transform.localScale, Is.EqualTo(rootScale));
                Assert.That(view.Seal.localPosition, Is.Not.EqualTo(sealRestPos));
                Assert.That(view.Seal.localRotation, Is.Not.EqualTo(sealRestRot));
                Assert.That(view.Spirit.localPosition, Is.Not.EqualTo(spiritRestPos));
                Assert.That(view.Spirit.localRotation, Is.Not.EqualTo(spiritRestRot));

                // Aim flips spirit (and muzzle) toward target side; Recoil drives heavy mallet slam + seal seismic shift.
                var beforeShotSealAngle = Quaternion.Angle(sealRestRot, view.Seal.localRotation);
                var beforeShotSpiritAngle = Quaternion.Angle(spiritRestRot, view.Spirit.localRotation);
                var rightMuzzleX = Vector3.Dot(view.Muzzle.position - view.Spirit.position, camera.transform.right);
                var leftTarget = instance.transform.position - camera.transform.right * 3f;
                view.Aim(leftTarget);
                Assert.That(view.Spirit.localScale.x, Is.EqualTo(-1f));
                var leftMuzzleX = Vector3.Dot(view.Muzzle.position - view.Spirit.position, camera.transform.right);
                Assert.That(rightMuzzleX, Is.GreaterThan(0f));
                Assert.That(leftMuzzleX, Is.LessThan(0f));
                view.Recoil();
                view.Advance(.10f);
                Assert.That(Quaternion.Angle(sealRestRot, view.Seal.localRotation), Is.GreaterThan(beforeShotSealAngle));
                Assert.That(Quaternion.Angle(spiritRestRot, view.Spirit.localRotation), Is.GreaterThan(beforeShotSpiritAngle));
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test]
        public void Ar1d01_SavedBattleReferencesThreeDifferentLayeredSteamPrefabs()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var flameRefs = new SerializedObject(battle).FindProperty("inkFlameLevels");
            var steamRefs = new SerializedObject(battle).FindProperty("inkSteamLevels");
            Assert.That(steamRefs.arraySize, Is.EqualTo(3));

            var sharedFoundation = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/Models/InkFlameFoundation.asset");
            var sharedStone = AssetDatabase.LoadAssetAtPath<Material>(InkBattleArtBuilder.FoundationMaterialPath);
            var flameMaterial = ((InkFlameView)flameRefs.GetArrayElementAtIndex(0).objectReferenceValue)
                .GetComponentInChildren<SpriteRenderer>().sharedMaterial;

            var distinctShrines = new System.Collections.Generic.HashSet<Sprite>();
            var distinctPlumes = new System.Collections.Generic.HashSet<Sprite>();
            var distinctSpirits = new System.Collections.Generic.HashSet<Sprite>();

            for (var i = 0; i < steamRefs.arraySize; i++)
            {
                var view = (InkSteamView)steamRefs.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.That(view, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(view), Is.EqualTo(InkBattleArtBuilder.Prefabs + $"Steam{i + 1}.prefab"));

                var foundationFilter = view.GetComponentInChildren<MeshFilter>();
                var foundationRenderer = view.GetComponentInChildren<MeshRenderer>();
                Assert.That(foundationFilter.sharedMesh, Is.SameAs(sharedFoundation));
                Assert.That(foundationRenderer.sharedMaterial, Is.SameAs(sharedStone));

                var layers = view.GetComponentsInChildren<SpriteRenderer>();
                Assert.That(layers.Length, Is.EqualTo(3));
                Assert.That(layers.Select(layer => layer.sprite.name),
                    Is.EquivalentTo(new[] { $"Steam{i + 1}Shrine", $"Steam{i + 1}Plume", $"Steam{i + 1}Spirit" }));
                Assert.That(layers.Select(layer => layer.sharedMaterial).Distinct().Single(), Is.SameAs(flameMaterial));
                Assert.That(flameMaterial.GetFloat("_DepthWrite"), Is.EqualTo(1f));
                Assert.That(flameMaterial.GetFloat("_StencilWriteMask"), Is.EqualTo(64f));

                Assert.That(view.Plume, Is.SameAs(layers.Single(layer => layer.name == "Plume").transform.parent));
                Assert.That(view.Spirit, Is.SameAs(layers.Single(layer => layer.name == "Spirit").transform.parent));
                Assert.That(view.Muzzle, Is.Not.Null);
                Assert.That(view.Muzzle.parent, Is.SameAs(view.Spirit));
                Assert.That(view.Muzzle.position.magnitude, Is.LessThan(2f));

                distinctShrines.Add(layers.Single(layer => layer.name == "Shrine").sprite);
                distinctPlumes.Add(layers.Single(layer => layer.name == "Plume").sprite);
                distinctSpirits.Add(layers.Single(layer => layer.name == "Spirit").sprite);
            }

            Assert.That(distinctShrines.Count, Is.EqualTo(3));
            Assert.That(distinctPlumes.Count, Is.EqualTo(3));
            Assert.That(distinctSpirits.Count, Is.EqualTo(3));
        }

        [Test]
        public void Ar1d02_SteamBindingUsesInkWhenConfiguredAndPreservesFallbackWithoutInk()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/TestTower.prefab");
            var legacyRoot = Object.Instantiate(prefab);
            var inkRoot = Object.Instantiate(prefab);
            var fourArgRoot = Object.Instantiate(prefab);
            try
            {
                var legacyBinding = legacyRoot.GetComponent<FlameModelBinding>();
                Assert.That(legacyBinding.Apply(new TowerDefinitionId("steam"), 1), Is.True);
                Assert.That(legacyBinding.Model.GetComponent<InkSteamView>(), Is.Null);
                Assert.That(legacyBinding.Model.GetComponentsInChildren<MeshFilter>().Length, Is.EqualTo(2));

                // Legacy 4-family ConfigureInk overload preserves ART3 steamLevels fallback.
                var fourArgBinding = fourArgRoot.GetComponent<FlameModelBinding>();
                var flameInk = Enumerable.Range(1, 3).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>(InkBattleArtBuilder.Prefabs + $"Flame{i}.prefab").GetComponent<InkFlameView>()).ToArray();
                fourArgBinding.ConfigureInk(flameInk, null, null, null, Camera.main);
                Assert.That(fourArgBinding.Apply(new TowerDefinitionId("steam"), 2), Is.True);
                Assert.That(fourArgBinding.Model.GetComponent<InkSteamView>(), Is.Null);
                Assert.That(fourArgBinding.Model.GetComponentsInChildren<MeshFilter>().Length, Is.EqualTo(2));

                inkRoot.transform.position = new Vector3(1f, BattleSceneController.TowerRootY, -1f);
                var inkBinding = battle.ConfigureTowerVisual(inkRoot.transform);
                for (var level = 1; level <= 3; level++)
                {
                    Assert.That(inkBinding.Apply(new TowerDefinitionId("steam"), level), Is.True);
                    var view = inkBinding.Model.GetComponent<InkSteamView>();
                    Assert.That(view, Is.Not.Null);
                    Assert.That(inkBinding.Model.name, Is.EqualTo("STEAM L" + level));
                    Assert.That(inkBinding.ShotSource, Is.SameAs(view.Muzzle));
                    Assert.That(inkBinding.Model.position.y, Is.EqualTo(BuildCellOverlay.IslandSurfaceY).Within(.0001f));
                    Assert.That(inkRoot.transform.Find("Foundation").GetComponent<Renderer>().enabled, Is.False);
                    var sameModel = inkBinding.Model;
                    Assert.That(inkBinding.Apply(new TowerDefinitionId("steam"), level), Is.True);
                    Assert.That(inkBinding.Model, Is.SameAs(sameModel));
                }

                // Unsupported level falls back cleanly to graybox without leaving active Steam model.
                Assert.That(inkBinding.Apply(new TowerDefinitionId("steam"), 4), Is.False);
                Assert.That(inkBinding.Model, Is.Null);
                Assert.That(inkRoot.transform.Find("Foundation").GetComponent<Renderer>().enabled, Is.True);

                // Alternating FLAME <-> TIDE <-> GALE <-> STONE <-> STEAM replaces cleanly.
                Assert.That(inkBinding.Apply(new TowerDefinitionId("flame"), 1), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkFlameView>(), Is.Not.Null);
                Assert.That(inkBinding.Apply(new TowerDefinitionId("tide"), 2), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkTideView>(), Is.Not.Null);
                Assert.That(inkBinding.Apply(new TowerDefinitionId("gale"), 3), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkGaleView>(), Is.Not.Null);
                Assert.That(inkBinding.Apply(new TowerDefinitionId("stone"), 2), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkStoneView>(), Is.Not.Null);
                Assert.That(inkBinding.Apply(new TowerDefinitionId("steam"), 3), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkSteamView>(), Is.Not.Null);
            }
            finally
            {
                Object.DestroyImmediate(legacyRoot);
                Object.DestroyImmediate(inkRoot);
                Object.DestroyImmediate(fourArgRoot);
            }
        }

        [Test]
        public void Ar1d04_InkSteamViewAnimatesPlumeAndSpiritIndependentlyAndReactsToShot()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var camera = Camera.main;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(InkBattleArtBuilder.Prefabs + "Steam1.prefab");
            var instance = Object.Instantiate(prefab);
            try
            {
                var view = instance.GetComponent<InkSteamView>();
                view.Face(camera);
                var rootPos = instance.transform.localPosition;
                var rootScale = instance.transform.localScale;
                var plumeRestPos = view.Plume.localPosition;
                var plumeRestRot = view.Plume.localRotation;
                var plumeRestScale = view.Plume.localScale;
                var spiritRestPos = view.Spirit.localPosition;
                var spiritRestRot = view.Spirit.localRotation;

                // Zero delta leaves transforms and clock unchanged.
                view.Advance(0f);
                Assert.That(view.Clock, Is.EqualTo(0f));
                Assert.That(view.Plume.localPosition, Is.EqualTo(plumeRestPos));
                Assert.That(view.Plume.localRotation, Is.EqualTo(plumeRestRot));
                Assert.That(view.Plume.localScale, Is.EqualTo(plumeRestScale));
                Assert.That(view.Spirit.localPosition, Is.EqualTo(spiritRestPos));

                // Idle advances both plume and spirit independently without pulsing the root.
                view.Advance(.45f);
                Assert.That(view.Clock, Is.EqualTo(.45f).Within(.0001f));
                Assert.That(instance.transform.localPosition, Is.EqualTo(rootPos));
                Assert.That(instance.transform.localScale, Is.EqualTo(rootScale));
                Assert.That(view.Plume.localPosition, Is.Not.EqualTo(plumeRestPos));
                Assert.That(view.Plume.localRotation, Is.Not.EqualTo(plumeRestRot));
                Assert.That(view.Plume.localScale, Is.Not.EqualTo(plumeRestScale));
                Assert.That(view.Spirit.localPosition, Is.Not.EqualTo(spiritRestPos));
                Assert.That(view.Spirit.localRotation, Is.Not.EqualTo(spiritRestRot));

                // Aim flips spirit (and muzzle) toward target side; Recoil drives ladle flourish + plume surge.
                var beforeShotPlumeLift = view.Plume.localPosition.y - plumeRestPos.y;
                var beforeShotSpiritAngle = Quaternion.Angle(spiritRestRot, view.Spirit.localRotation);
                var rightMuzzleX = Vector3.Dot(view.Muzzle.position - view.Spirit.position, camera.transform.right);
                var leftTarget = instance.transform.position - camera.transform.right * 3f;
                view.Aim(leftTarget);
                Assert.That(view.Spirit.localScale.x, Is.EqualTo(-1f));
                var leftMuzzleX = Vector3.Dot(view.Muzzle.position - view.Spirit.position, camera.transform.right);
                Assert.That(rightMuzzleX, Is.GreaterThan(0f));
                Assert.That(leftMuzzleX, Is.LessThan(0f));
                view.Recoil();
                Assert.That(view.RecoilRemaining, Is.GreaterThan(0f));
                Assert.That(view.PlumeBurstRemaining, Is.GreaterThan(0f));
                view.Advance(.09f);
                Assert.That(view.Plume.localPosition.y - plumeRestPos.y, Is.GreaterThan(beforeShotPlumeLift));
                Assert.That(Quaternion.Angle(spiritRestRot, view.Spirit.localRotation), Is.GreaterThan(beforeShotSpiritAngle));
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test]
        public void Ar1e01_SavedBattleReferencesThreeDifferentLayeredStormPrefabs()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var serialized = new SerializedObject(battle);
            var flameRefs = serialized.FindProperty("inkFlameLevels");
            var stormRefs = serialized.FindProperty("inkStormLevels");
            Assert.That(serialized.FindProperty("inkTideLevels").arraySize, Is.EqualTo(3));
            Assert.That(serialized.FindProperty("inkGaleLevels").arraySize, Is.EqualTo(3));
            Assert.That(serialized.FindProperty("inkStoneLevels").arraySize, Is.EqualTo(3));
            Assert.That(serialized.FindProperty("inkSteamLevels").arraySize, Is.EqualTo(3));
            Assert.That(stormRefs.arraySize, Is.EqualTo(3));

            var sharedFoundation = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/Models/InkFlameFoundation.asset");
            var sharedStone = AssetDatabase.LoadAssetAtPath<Material>(InkBattleArtBuilder.FoundationMaterialPath);
            var flameMaterial = ((InkFlameView)flameRefs.GetArrayElementAtIndex(0).objectReferenceValue)
                .GetComponentInChildren<SpriteRenderer>().sharedMaterial;

            var distinctBases = new System.Collections.Generic.HashSet<Sprite>();
            var distinctCrests = new System.Collections.Generic.HashSet<Sprite>();
            var distinctCarps = new System.Collections.Generic.HashSet<Sprite>();

            for (var i = 0; i < stormRefs.arraySize; i++)
            {
                var view = (InkStormView)stormRefs.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.That(view, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(view), Is.EqualTo(InkBattleArtBuilder.Prefabs + $"Storm{i + 1}.prefab"));

                var foundationFilter = view.GetComponentInChildren<MeshFilter>();
                var foundationRenderer = view.GetComponentInChildren<MeshRenderer>();
                Assert.That(foundationFilter.sharedMesh, Is.SameAs(sharedFoundation));
                Assert.That(foundationRenderer.sharedMaterial, Is.SameAs(sharedStone));

                var layers = view.GetComponentsInChildren<SpriteRenderer>();
                Assert.That(layers.Length, Is.EqualTo(3));
                Assert.That(layers.Select(layer => layer.sprite.name),
                    Is.EquivalentTo(new[] { $"Storm{i + 1}Base", $"Storm{i + 1}Crest", $"Storm{i + 1}Carp" }));
                Assert.That(layers.Select(layer => layer.sharedMaterial).Distinct().Single(), Is.SameAs(flameMaterial));
                Assert.That(flameMaterial.GetFloat("_DepthWrite"), Is.EqualTo(1f));
                Assert.That(flameMaterial.GetFloat("_StencilWriteMask"), Is.EqualTo(64f));

                Assert.That(view.Crest, Is.SameAs(layers.Single(layer => layer.name == "Crest").transform.parent));
                Assert.That(view.Carp, Is.SameAs(layers.Single(layer => layer.name == "Carp").transform.parent));
                Assert.That(view.Muzzle, Is.Not.Null);
                Assert.That(view.Muzzle.parent, Is.SameAs(view.Carp));
                Assert.That(view.Muzzle.position.magnitude, Is.LessThan(2f));

                distinctBases.Add(layers.Single(layer => layer.name == "Base").sprite);
                distinctCrests.Add(layers.Single(layer => layer.name == "Crest").sprite);
                distinctCarps.Add(layers.Single(layer => layer.name == "Carp").sprite);
            }

            Assert.That(distinctBases.Count, Is.EqualTo(3));
            Assert.That(distinctCrests.Count, Is.EqualTo(3));
            Assert.That(distinctCarps.Count, Is.EqualTo(3));
        }

        [Test]
        public void Ar1e02_StormBindingUsesInkWhenConfiguredAndPreservesAllLegacyOverloadsAndFallback()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/TestTower.prefab");
            var legacyRoot = Object.Instantiate(prefab);
            var inkRoot = Object.Instantiate(prefab);
            var overloadRoot = Object.Instantiate(prefab);
            try
            {
                var legacyBinding = legacyRoot.GetComponent<FlameModelBinding>();
                Assert.That(legacyBinding.Apply(new TowerDefinitionId("storm"), 1), Is.True);
                Assert.That(legacyBinding.Model.GetComponent<InkStormView>(), Is.Null);
                Assert.That(legacyBinding.Model.GetComponentsInChildren<MeshFilter>().Length, Is.EqualTo(2));

                // All five legacy ConfigureInk overloads preserve ART3 stormLevels fallback.
                var overloadBinding = overloadRoot.GetComponent<FlameModelBinding>();
                var flameInk = Enumerable.Range(1, 3).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>(InkBattleArtBuilder.Prefabs + $"Flame{i}.prefab").GetComponent<InkFlameView>()).ToArray();
                var tideInk = Enumerable.Range(1, 3).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>(InkBattleArtBuilder.Prefabs + $"Tide{i}.prefab").GetComponent<InkTideView>()).ToArray();
                var galeInk = Enumerable.Range(1, 3).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>(InkBattleArtBuilder.Prefabs + $"Gale{i}.prefab").GetComponent<InkGaleView>()).ToArray();
                var stoneInk = Enumerable.Range(1, 3).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>(InkBattleArtBuilder.Prefabs + $"Stone{i}.prefab").GetComponent<InkStoneView>()).ToArray();
                var steamInk = Enumerable.Range(1, 3).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>(InkBattleArtBuilder.Prefabs + $"Steam{i}.prefab").GetComponent<InkSteamView>()).ToArray();

                overloadBinding.ConfigureInk(flameInk, Camera.main);
                Assert.That(overloadBinding.Apply(new TowerDefinitionId("storm"), 1), Is.True);
                Assert.That(overloadBinding.Model.GetComponent<InkStormView>(), Is.Null);

                overloadBinding.ConfigureInk(flameInk, tideInk, Camera.main);
                Assert.That(overloadBinding.Apply(new TowerDefinitionId("storm"), 2), Is.True);
                Assert.That(overloadBinding.Model.GetComponent<InkStormView>(), Is.Null);

                overloadBinding.ConfigureInk(flameInk, tideInk, galeInk, Camera.main);
                Assert.That(overloadBinding.Apply(new TowerDefinitionId("storm"), 3), Is.True);
                Assert.That(overloadBinding.Model.GetComponent<InkStormView>(), Is.Null);

                overloadBinding.ConfigureInk(flameInk, tideInk, galeInk, stoneInk, Camera.main);
                Assert.That(overloadBinding.Apply(new TowerDefinitionId("storm"), 1), Is.True);
                Assert.That(overloadBinding.Model.GetComponent<InkStormView>(), Is.Null);

                overloadBinding.ConfigureInk(flameInk, tideInk, galeInk, stoneInk, steamInk, Camera.main);
                Assert.That(overloadBinding.Apply(new TowerDefinitionId("storm"), 2), Is.True);
                Assert.That(overloadBinding.Model.GetComponent<InkStormView>(), Is.Null);
                Assert.That(overloadBinding.Model.GetComponentsInChildren<MeshFilter>().Length, Is.EqualTo(2));

                inkRoot.transform.position = new Vector3(1f, BattleSceneController.TowerRootY, -1f);
                var inkBinding = battle.ConfigureTowerVisual(inkRoot.transform);
                for (var level = 1; level <= 3; level++)
                {
                    Assert.That(inkBinding.Apply(new TowerDefinitionId("storm"), level), Is.True);
                    var view = inkBinding.Model.GetComponent<InkStormView>();
                    Assert.That(view, Is.Not.Null);
                    Assert.That(inkBinding.Model.name, Is.EqualTo("STORM L" + level));
                    Assert.That(inkBinding.ShotSource, Is.SameAs(view.Muzzle));
                    Assert.That(inkBinding.Model.position.y, Is.EqualTo(BuildCellOverlay.IslandSurfaceY).Within(.0001f));
                    Assert.That(inkRoot.transform.Find("Foundation").GetComponent<Renderer>().enabled, Is.False);
                    var sameModel = inkBinding.Model;
                    Assert.That(inkBinding.Apply(new TowerDefinitionId("storm"), level), Is.True);
                    Assert.That(inkBinding.Model, Is.SameAs(sameModel));
                }

                // Unsupported level falls back cleanly to graybox without leaving active Storm model.
                Assert.That(inkBinding.Apply(new TowerDefinitionId("storm"), 4), Is.False);
                Assert.That(inkBinding.Model, Is.Null);
                Assert.That(inkRoot.transform.Find("Foundation").GetComponent<Renderer>().enabled, Is.True);

                // Alternating all six Ink families replaces cleanly.
                Assert.That(inkBinding.Apply(new TowerDefinitionId("flame"), 1), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkFlameView>(), Is.Not.Null);
                Assert.That(inkBinding.Apply(new TowerDefinitionId("tide"), 2), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkTideView>(), Is.Not.Null);
                Assert.That(inkBinding.Apply(new TowerDefinitionId("gale"), 3), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkGaleView>(), Is.Not.Null);
                Assert.That(inkBinding.Apply(new TowerDefinitionId("stone"), 2), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkStoneView>(), Is.Not.Null);
                Assert.That(inkBinding.Apply(new TowerDefinitionId("steam"), 1), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkSteamView>(), Is.Not.Null);
                Assert.That(inkBinding.Apply(new TowerDefinitionId("storm"), 3), Is.True);
                Assert.That(inkBinding.Model.GetComponent<InkStormView>(), Is.Not.Null);
            }
            finally
            {
                Object.DestroyImmediate(legacyRoot);
                Object.DestroyImmediate(inkRoot);
                Object.DestroyImmediate(overloadRoot);
            }
        }

        [Test]
        public void Ar1e04_InkStormViewAnimatesCrestAndCarpIndependentlyReactsToShotAndPreservesPreMotionMuzzle()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var camera = Camera.main;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(InkBattleArtBuilder.Prefabs + "Storm1.prefab");
            var instance = Object.Instantiate(prefab);
            try
            {
                var view = instance.GetComponent<InkStormView>();
                view.Face(camera);
                var rootPos = instance.transform.localPosition;
                var rootScale = instance.transform.localScale;
                var crestRestPos = view.Crest.localPosition;
                var crestRestRot = view.Crest.localRotation;
                var crestRestScale = view.Crest.localScale;
                var carpRestPos = view.Carp.localPosition;
                var carpRestRot = view.Carp.localRotation;

                // Zero delta leaves transforms and clock unchanged.
                view.Advance(0f);
                Assert.That(view.Clock, Is.EqualTo(0f));
                Assert.That(view.Crest.localPosition, Is.EqualTo(crestRestPos));
                Assert.That(view.Crest.localRotation, Is.EqualTo(crestRestRot));
                Assert.That(view.Crest.localScale, Is.EqualTo(crestRestScale));
                Assert.That(view.Carp.localPosition, Is.EqualTo(carpRestPos));

                // Idle advances both crest and carp independently without pulsing the root.
                view.Advance(.45f);
                Assert.That(view.Clock, Is.EqualTo(.45f).Within(.0001f));
                Assert.That(instance.transform.localPosition, Is.EqualTo(rootPos));
                Assert.That(instance.transform.localScale, Is.EqualTo(rootScale));
                Assert.That(view.Crest.localPosition, Is.Not.EqualTo(crestRestPos));
                Assert.That(view.Crest.localRotation, Is.Not.EqualTo(crestRestRot));
                Assert.That(view.Crest.localScale, Is.Not.EqualTo(crestRestScale));
                Assert.That(view.Carp.localPosition, Is.Not.EqualTo(carpRestPos));
                Assert.That(view.Carp.localRotation, Is.Not.EqualTo(carpRestRot));

                // Aim flips carp (and muzzle) toward target side; Recoil queues shot response without moving muzzle before Advance.
                var beforeShotCrestLift = view.Crest.localPosition.y - crestRestPos.y;
                var beforeShotCarpAngle = Quaternion.Angle(carpRestRot, view.Carp.localRotation);
                var rightMuzzleX = Vector3.Dot(view.Muzzle.position - view.Carp.position, camera.transform.right);
                var leftTarget = instance.transform.position - camera.transform.right * 3f;
                view.Aim(leftTarget);
                Assert.That(view.Carp.localScale.x, Is.EqualTo(-1f));
                var leftMuzzleX = Vector3.Dot(view.Muzzle.position - view.Carp.position, camera.transform.right);
                Assert.That(rightMuzzleX, Is.GreaterThan(0f));
                Assert.That(leftMuzzleX, Is.LessThan(0f));
                var preRecoilMuzzle = view.Muzzle.position;
                view.Recoil();
                Assert.That(view.Muzzle.position, Is.EqualTo(preRecoilMuzzle), "launch muzzle must stay captured before recoil Advance");
                Assert.That(view.RecoilRemaining, Is.GreaterThan(0f));
                Assert.That(view.SurgeRemaining, Is.GreaterThan(0f));
                view.Advance(.09f);
                Assert.That(view.Crest.localPosition.y - crestRestPos.y, Is.GreaterThan(beforeShotCrestLift));
                Assert.That(Quaternion.Angle(carpRestRot, view.Carp.localRotation), Is.GreaterThan(beforeShotCarpAngle));
                Assert.That(view.Muzzle.position, Is.Not.EqualTo(preRecoilMuzzle));
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test]
        public void Foundations_SharedOctagonalStoneKeepsContactHeightAndMobileTexture()
        {
            const string path = "Assets/_Game/Art/Models/InkFlameFoundation.asset";
            Assert.That(AssetDatabase.AssetPathToGUID(path), Is.EqualTo("9badf72d35f564b79bf2942133674144"));
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var vertices = mesh.vertices;
            Assert.That(mesh.subMeshCount, Is.EqualTo(1));
            Assert.That(mesh.bounds.min.y, Is.EqualTo(0f).Within(.0001f));
            Assert.That(mesh.bounds.max.y, Is.EqualTo(.167f).Within(.0001f));
            Assert.That(vertices.All(p => Mathf.Abs(p.x) <= .45f && Mathf.Abs(p.z) <= .45f), Is.True);

            var cap = vertices.Where(p => Mathf.Abs(p.y - .167f) < .0001f).Distinct().ToArray();
            Assert.That(cap.Length, Is.EqualTo(8));
            // Короткий срез угла старого квадрата тоже давал восемь вершин.
            foreach (var p in cap)
                Assert.That(new Vector2(p.x, p.z).magnitude, Is.InRange(.44f, .46f));
            var normals = mesh.normals;
            var colors = mesh.colors32;
            var uv = mesh.uv;
            var indices = mesh.triangles;
            Assert.That(colors.Length, Is.EqualTo(vertices.Length));
            Assert.That(colors.Any(c => c.a == 0) && colors.Any(c => c.a > 0 && c.a < 255), Is.True);
            Assert.That(normals.Any(n => n.y > .1f && n.y < .95f), Is.True, "Фаска");
            for (int i = 0; i < indices.Length; i += 3)
            {
                int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                var normal = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                if (colors[a].a < 255)
                {
                    Assert.That(normal.y, Is.Positive, "Тень видна сверху");
                    continue;
                }
                Assert.That(Vector3.Dot(normal, vertices[a] - Vector3.up * .08f), Is.Positive, "Нормаль наружу");
                Assert.That(Vector3.Cross(uv[b] - uv[a], uv[c] - uv[a]).sqrMagnitude, Is.Positive, "UV камня");
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(InkBattleArtBuilder.FoundationMaterialPath);
            Assert.That(material.shader.name, Is.EqualTo("Veilward/InkFoundation"));
            Assert.That(ShaderUtil.ShaderHasError(material.shader), Is.False);
            Assert.That(AssetDatabase.GetAssetPath(material.mainTexture), Is.EqualTo(InkBattleArtBuilder.FoundationTexturePath));
            var importer = (TextureImporter)AssetImporter.GetAtPath(InkBattleArtBuilder.FoundationTexturePath);
            Assert.That(importer.isReadable, Is.False);
            Assert.That(importer.mipmapEnabled && importer.sRGBTexture, Is.True);
            Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
            foreach (var platform in new[] { "iPhone", "Android" })
            {
                var settings = importer.GetPlatformTextureSettings(platform);
                Assert.That(settings.overridden, Is.True);
                Assert.That(settings.maxTextureSize, Is.EqualTo(256));
                Assert.That(settings.format, Is.EqualTo(TextureImporterFormat.ASTC_4x4));
            }
        }

        [TestCase("Sanctuary", "EightWaveAbilityBossV3")]
        [TestCase("Bridge", "BridgeBetweenIslandsV2")]
        [TestCase("Observatory", "Observatory")]
        [TestCase("WindGarden", "WindGarden")]
        [TestCase("MistTerraces", "MistTerraces")]
        [TestCase("MoonlitRuins", "MoonlitRuins")]
        [TestCase("StormPass", "StormPass")]
        [TestCase("SunkenArchive", "SunkenArchive")]
        [TestCase("CrimsonGate", "CrimsonGate")]
        [TestCase("LastSeal", "LastSeal")]
        public void Foundations_LeaveRoomForNeighborsAndActualRoute(string route, string scenario)
        {
            var grid = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(
                $"Assets/_Game/Configs/{scenario}.asset").CreateSimulation().Grid;
            var road = AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/_Game/Art/Models/Battlefield/{route}Route.asset");
            var stone = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/Models/InkFlameFoundation.asset");
            // Описанная окружность включает и градиент тени. Проверяем треугольники
            // построенной дороги с учётом скруглений, а не только узлы пути.
            var radius = stone.vertices.Max(v => new Vector2(v.x, v.z).magnitude) * grid.Map.CellSize;
            Assert.That(2 * radius, Is.LessThan(grid.Map.CellSize));
            var vertices = road.vertices.Select(v => new Vector3(v.x, 0, v.z)).ToArray();
            var indices = road.triangles;
            Assert.That(indices, Is.Not.Empty);
            var clearance = float.PositiveInfinity;
            int count = 0;
            for (int y = 0; y < grid.Map.Height; y++)
            for (int x = 0; x < grid.Map.Width; x++)
            {
                var cell = new GridCoordinate(grid.Map.Origin.X + x, grid.Map.Origin.Y + y);
                if (grid.GetState(cell) != GridCellState.Available) continue;
                count++;
                var p = grid.Map.GetCellCenter(cell);
                var center = new Vector3(p.X, 0, p.Y);
                for (int i = 0; i < indices.Length; i += 3)
                {
                    var a = vertices[indices[i]];
                    var b = vertices[indices[i + 1]];
                    var c = vertices[indices[i + 2]];
                    if (Vector3.Cross(b - a, center - a).y >= 0 &&
                        Vector3.Cross(c - b, center - b).y >= 0 &&
                        Vector3.Cross(a - c, center - c).y >= 0)
                        Assert.Fail($"{cell} попала на дорогу");
                    clearance = Mathf.Min(clearance, HandleUtility.DistancePointLine(center, a, b) - radius);
                    clearance = Mathf.Min(clearance, HandleUtility.DistancePointLine(center, b, c) - radius);
                    clearance = Mathf.Min(clearance, HandleUtility.DistancePointLine(center, c, a) - radius);
                }
            }
            Assert.That(count, Is.Positive);
            TestContext.WriteLine($"{route} cells={count} minClearance={clearance:F4}");
            Assert.That(clearance, Is.Positive);
        }

        [Test]
        public void Issue133_AllEightInkFamiliesCenterBaseContactOnSlabTopFaceAcrossGrid()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var camera = Camera.main;
            Assert.That(camera, Is.Not.Null);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/TestTower.prefab");
            var sharedFoundation = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/Models/InkFlameFoundation.asset");
            var material = AssetDatabase.LoadAssetAtPath<Material>(InkBattleArtBuilder.FoundationMaterialPath);
            var slabTopY = sharedFoundation.bounds.max.y;
            const float slabTopRadius = 0.413f;

            var horizontalForward = camera.transform.forward;
            horizontalForward.y = 0f;
            horizontalForward.Normalize();
            var sinPitch = Mathf.Max(0.01f, -camera.transform.forward.y);

            var families = new[] { "flame", "tide", "gale", "stone", "steam", "storm", "wildfire", "magma" };
            var cells = new[]
            {
                new GridCoordinate(1, 1),    // внутренний угол верхнего поворота
                new GridCoordinate(-3, -1),  // прямой участок
                new GridCoordinate(-6, -4),  // ближний левый угол сетки
                new GridCoordinate(5, 3),    // дальний правый угол сетки
            };

            var root = Object.Instantiate(prefab);
            try
            {
                var binding = battle.ConfigureTowerVisual(root.transform);
                foreach (var cell in cells)
                {
                    root.transform.localScale = Vector3.one;
                    root.transform.position = new Vector3(cell.X, BattleSceneController.TowerRootY, cell.Y);
                    var topCenterWorld = new Vector3(cell.X, BuildCellOverlay.IslandSurfaceY + slabTopY, cell.Y);
                    var topCenterScreen = camera.WorldToScreenPoint(topCenterWorld);

                    foreach (var family in families)
                    {
                        for (var level = 1; level <= 3; level++)
                        {
                            Assert.That(binding.Apply(new TowerDefinitionId(family), level), Is.True, $"{family} L{level}");
                            var model = binding.Model;
                            var filter = model.GetComponentsInChildren<MeshFilter>().Single();
                            Assert.That(filter.sharedMesh, Is.SameAs(sharedFoundation));
                            Assert.That(filter.GetComponent<MeshRenderer>().sharedMaterials.Single(), Is.SameAs(material));
                            var billboard = model.Find("Billboard");
                            Assert.That(billboard, Is.Not.Null, $"{family} L{level} Billboard");

                            // 1. Billboard лежит строго на плоскости верхней грани плиты (без провала и Z-отсечения плитой).
                            Assert.That(billboard.position.y, Is.EqualTo(topCenterWorld.y).Within(0.0005f), $"{family} L{level} at {cell} topY");

                            // 2. Сдвиг строго вперёд вдоль -forwardXZ камеры, внутри верхней грани плиты.
                            var delta = billboard.position - topCenterWorld;
                            var forwardProjection = Vector3.Dot(delta, -horizontalForward);
                            var lateralProjection = Vector3.Dot(delta, camera.transform.right);
                            Assert.That(forwardProjection, Is.GreaterThanOrEqualTo(0.24f), $"{family} L{level} at {cell} must shift front contact forward onto slab center");
                            Assert.That(forwardProjection, Is.LessThan(slabTopRadius - 0.05f), $"{family} L{level} at {cell} must stay inside front edge of slab top face");
                            Assert.That(Mathf.Abs(lateralProjection), Is.LessThan(0.001f), $"{family} L{level} at {cell} lateral drift");

                            // 3. Опорный центр 2.5D-основания на плоскости billboard проецируется точно в центр верхней грани.
                            var visualBaseCenter = billboard.position + camera.transform.up * (forwardProjection * sinPitch);
                            var visualBaseScreen = camera.WorldToScreenPoint(visualBaseCenter);
                            Assert.That(Mathf.Abs(visualBaseScreen.x - topCenterScreen.x), Is.LessThan(0.15f), $"{family} L{level} at {cell} screen X");
                            Assert.That(Mathf.Abs(visualBaseScreen.y - topCenterScreen.y), Is.LessThan(0.15f), $"{family} L{level} at {cell} screen Y");

                            // 4. Advance не смещает Billboard, а Muzzle остаётся в допустимой дистанции.
                            var posBeforeAdvance = billboard.localPosition;
                            binding.AdvanceInk(0.35f);
                            Assert.That(billboard.localPosition, Is.EqualTo(posBeforeAdvance), $"{family} L{level} Advance must not move Billboard");
                            Assert.That((binding.ShotSource.position - root.transform.position).magnitude, Is.LessThan(2f), $"{family} L{level} muzzle within guard");
                        }
                    }
                }

                // Проверка масштабирования CellSize = 0.5 и идемпотентности Face(camera).
                root.transform.localScale = Vector3.one * 0.5f;
                root.transform.position = new Vector3(0.5f, BattleSceneController.TowerRootY, 0.5f);
                Assert.That(binding.Apply(new TowerDefinitionId("flame"), 1), Is.True);
                var scaledBillboard = binding.Model.Find("Billboard");
                var scaledTopCenter = new Vector3(0.5f, BuildCellOverlay.IslandSurfaceY + slabTopY * 0.5f, 0.5f);
                var scaledForward = Vector3.Dot(scaledBillboard.position - scaledTopCenter, -horizontalForward);
                Assert.That(scaledForward, Is.GreaterThanOrEqualTo(0.12f));
                Assert.That(scaledForward, Is.LessThan((slabTopRadius - 0.05f) * 0.5f));
                var flameView = binding.Model.GetComponent<InkFlameView>();
                var localBeforeReface = scaledBillboard.localPosition;
                flameView.Face(camera);
                Assert.That(scaledBillboard.localPosition, Is.EqualTo(localBeforeReface), "Repeated Face(camera) must be idempotent");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
