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

        [TestCase("Shade")]
        [TestCase("Warden")]
        public void Ar0a01_SpiritsShareDepthContractAndHaveThreeRegisteredStrideDrawings(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(InkBattleArtBuilder.Prefabs + name + ".prefab");
            Assert.That(prefab.GetComponents<EnemyStatusView>().Length, Is.EqualTo(name == "Shade" ? 1 : 0));
            Assert.That(prefab.GetComponent<EnemyHealthBarView>(), Is.Not.Null);
            var legacy = AssetDatabase.LoadAssetAtPath<GameObject>(name == "Shade"
                ? EnemyModelBuilder.ShadePath : EnemyModelBuilder.BossPath);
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
            Assert.That(sprites.Select(sprite => sprite.rect.size).Distinct().Count(), Is.EqualTo(1));
            Assert.That(sprites.Select(sprite => sprite.pivot).Distinct().Count(), Is.EqualTo(1));
        }

        [Test]
        public void Ar0a01_ImportRetainsAlphaPivotAndMobileSettings()
        {
            var paths = AssetDatabase.FindAssets("t:Sprite", new[] { InkBattleArtBuilder.Sprites.TrimEnd('/') })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.That(paths.Length, Is.EqualTo(21));
            foreach (var path in paths)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                var name = System.IO.Path.GetFileNameWithoutExtension(path);
                var expectedPivotX = name.EndsWith("Fox", System.StringComparison.Ordinal) ? .68f : .5f;
                var expectedPivotY = name.StartsWith("Tide", System.StringComparison.Ordinal) && name.EndsWith("Bell", System.StringComparison.Ordinal) ? .90f
                    : name.StartsWith("Tide", System.StringComparison.Ordinal) && name.EndsWith("Spirit", System.StringComparison.Ordinal) ? .05f
                    : .03f;
                Assert.That(importer.DoesSourceTextureHaveAlpha(), Is.True, path);
                Assert.That(importer.alphaIsTransparency, Is.True, path);
                Assert.That(importer.isReadable, Is.False, path);
                Assert.That(sprite.texture.mipmapCount, Is.GreaterThan(1), path);
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Trilinear), path);
                Assert.That(importer.mipMapsPreserveCoverage,
                    Is.EqualTo(name.StartsWith("Flame", System.StringComparison.Ordinal) || name.StartsWith("Tide", System.StringComparison.Ordinal)), path);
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
            var sharedStone = AssetDatabase.LoadAssetAtPath<Material>(ArtReferenceBuilder.MaterialFolder + "MAT_Art1_Surface.mat");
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
    }
}
