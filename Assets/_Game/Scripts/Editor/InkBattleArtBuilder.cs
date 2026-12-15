using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Veilward.Presentation;
using Object = UnityEngine.Object;

namespace Veilward.Editor
{
    public static class InkBattleArtBuilder
    {
        public const string Sprites = "Assets/_Game/Art/Sprites/InkAndLanterns/";
        public const string Prefabs = "Assets/_Game/Prefabs/InkAndLanterns/";
        private const string Materials = "Assets/_Game/Art/Materials/InkAndLanterns/";
        private const string BattlePath = "Assets/_Game/Scenes/Battle.unity";
        private const string FoundationPath = "Assets/_Game/Art/Models/InkFlameFoundation.asset";
        public const string FoundationMaterialPath = Materials + "MAT_Tower_Foundation.mat";
        public const string FoundationTexturePath = "Assets/_Game/Art/Textures/Tower_Foundation_BaseColor_256.png";
        private const float BillboardHeight = .062f + BattleSceneController.TowerRootY - BuildCellOverlay.IslandSurfaceY;

        [MenuItem("VEILWARD/Ink and Lanterns/Import and bind Battle")]
        public static void ImportAndBindBattle()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Остановите Play Mode перед импортом.");

            Directory.CreateDirectory(Prefabs);
            Directory.CreateDirectory(Materials);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var png in Directory.GetFiles(Sprites, "*.png"))
                ConfigureTexture(png.Replace('\\', '/'));

            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Game/Art/Shaders/InkBattleSprite.shader");
            var tower = Material("Shrine", shader);
            tower.renderQueue = (int)RenderQueue.AlphaTest + 5;
            tower.SetFloat("_Cutoff", .40f);
            tower.SetFloat("_DepthWrite", 1f);
            tower.SetFloat("_StencilPass", (float)StencilOp.Replace);
            tower.SetFloat("_StencilWriteMask", 64f);
            EditorUtility.SetDirty(tower);

            var body = Material("Spirit", shader);
            var ghost = Material("SpiritOccluded", shader);
            ghost.renderQueue = (int)RenderQueue.Transparent + 10;
            ghost.SetFloat("_DepthTest", (float)CompareFunction.Greater);
            ghost.SetFloat("_StencilCompare", (float)CompareFunction.Equal);
            ghost.SetFloat("_Ghost", 1f);
            ghost.SetColor("_Tint", new Color(.48f, .82f, .88f, .46f));
            EditorUtility.SetDirty(ghost);

            RebuildFoundations();
            BuildGroundEnemies(body, ghost);
            BuildEnemy("Flyer", EnemyModelBuilder.ShadePath, body, ghost, .78f, false, flying: true);
            AssetDatabase.SaveAssets();
            foreach (var material in new[] { tower, body, ghost })
                EnemyModelBuilder.NormalizeSerializedWhitespace(AssetDatabase.GetAssetPath(material));

            var scene = EditorSceneManager.OpenScene(BattlePath);
            var controller = Object.FindFirstObjectByType<BattleSceneController>();
            var binding = new SerializedObject(controller);
            BindController(binding);
            binding.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("VEILWARD/Ink and Lanterns/Import and bind TIDE")]
        public static void ImportAndBindTide()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Остановите Play Mode перед импортом.");

            Directory.CreateDirectory(Prefabs);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var png in Directory.GetFiles(Sprites, "Tide*.png"))
                ConfigureTexture(png.Replace('\\', '/'));

            RebuildTidePrefabs();
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.OpenScene(BattlePath);
            var controller = Object.FindFirstObjectByType<BattleSceneController>();
            var binding = new SerializedObject(controller);
            BindTideLevels(binding);
            binding.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("VEILWARD/Ink and Lanterns/Import and bind GALE")]
        public static void ImportAndBindGale()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Остановите Play Mode перед импортом.");

            Directory.CreateDirectory(Prefabs);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var png in Directory.GetFiles(Sprites, "Gale*.png"))
                ConfigureTexture(png.Replace('\\', '/'));

            RebuildGalePrefabs();
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.OpenScene(BattlePath);
            var controller = Object.FindFirstObjectByType<BattleSceneController>();
            var binding = new SerializedObject(controller);
            BindGaleLevels(binding);
            binding.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("VEILWARD/Ink and Lanterns/Import and bind STONE")]
        public static void ImportAndBindStone()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Остановите Play Mode перед импортом.");

            Directory.CreateDirectory(Prefabs);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var png in Directory.GetFiles(Sprites, "Stone*.png"))
                ConfigureTexture(png.Replace('\\', '/'));

            RebuildStonePrefabs();
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.OpenScene(BattlePath);
            var controller = Object.FindFirstObjectByType<BattleSceneController>();
            var binding = new SerializedObject(controller);
            BindStoneLevels(binding);
            binding.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("VEILWARD/Ink and Lanterns/Import and bind STEAM")]
        public static void ImportAndBindSteam()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Остановите Play Mode перед импортом.");

            Directory.CreateDirectory(Prefabs);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var png in Directory.GetFiles(Sprites, "Steam*.png"))
                ConfigureTexture(png.Replace('\\', '/'));

            RebuildSteamPrefabs();
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.OpenScene(BattlePath);
            var controller = Object.FindFirstObjectByType<BattleSceneController>();
            var binding = new SerializedObject(controller);
            BindSteamLevels(binding);
            binding.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("VEILWARD/Ink and Lanterns/Import and bind STORM")]
        public static void ImportAndBindStorm()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Остановите Play Mode перед импортом.");

            Directory.CreateDirectory(Prefabs);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var png in Directory.GetFiles(Sprites, "Storm*.png"))
                ConfigureTexture(png.Replace('\\', '/'));

            RebuildStormPrefabs();
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.OpenScene(BattlePath);
            var controller = Object.FindFirstObjectByType<BattleSceneController>();
            var binding = new SerializedObject(controller);
            BindStormLevels(binding);
            binding.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("VEILWARD/Ink and Lanterns/Import and bind Swarm")]
        public static void ImportAndBindSwarm()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Остановите Play Mode перед импортом.");
            for (var frame = 0; frame < 3; frame++)
                ConfigureTexture(Sprites + "SwarmStride" + frame + ".png");
            BuildEnemy("Swarm", EnemyModelBuilder.ShadePath,
                AssetDatabase.LoadAssetAtPath<Material>(Materials + "Spirit.mat"),
                AssetDatabase.LoadAssetAtPath<Material>(Materials + "SpiritOccluded.mat"), .63f, false);

            var scene = EditorSceneManager.OpenScene(BattlePath);
            var controller = new SerializedObject(Object.FindFirstObjectByType<BattleSceneController>());
            BindSwarm(controller);
            controller.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("VEILWARD/Ink and Lanterns/Import and bind Flyer")]
        public static void ImportAndBindFlyer()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Остановите Play Mode перед импортом.");
            for (var frame = 0; frame < 3; frame++)
                ConfigureTexture(Sprites + "FlyerStride" + frame + ".png");
            BuildEnemy("Flyer", EnemyModelBuilder.ShadePath,
                AssetDatabase.LoadAssetAtPath<Material>(Materials + "Spirit.mat"),
                AssetDatabase.LoadAssetAtPath<Material>(Materials + "SpiritOccluded.mat"), .78f, false, flying: true);

            var scene = EditorSceneManager.OpenScene(BattlePath);
            var controller = new SerializedObject(Object.FindFirstObjectByType<BattleSceneController>());
            BindFlyer(controller);
            controller.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void BindFlyer(SerializedObject binding) =>
            binding.FindProperty("inkFlyerPrefab").objectReferenceValue = Prefab("Flyer").transform;

        private static void BindSwarm(SerializedObject binding) =>
            binding.FindProperty("inkSwarmPrefab").objectReferenceValue = Prefab("Swarm").transform;

        internal static void BindController(SerializedObject binding)
        {
            binding.FindProperty("inkShadePrefab").objectReferenceValue = Prefab("Shade").transform;
            binding.FindProperty("inkArmoredShadePrefab").objectReferenceValue = Prefab("ArmoredShade").transform;
            BindSwarm(binding);
            BindFlyer(binding);
            binding.FindProperty("inkWardenPrefab").objectReferenceValue = Prefab("Warden").transform;
            var levels = binding.FindProperty("inkFlameLevels");
            levels.arraySize = 3;
            for (var i = 0; i < levels.arraySize; i++)
                levels.GetArrayElementAtIndex(i).objectReferenceValue = Prefab("Flame" + (i + 1)).GetComponent<InkFlameView>();
            BindTideLevels(binding);
            BindGaleLevels(binding);
            BindStoneLevels(binding);
            BindSteamLevels(binding);
            BindStormLevels(binding);
            BindExpandedHybrids(binding);
        }

        private static void BindTideLevels(SerializedObject binding)
        {
            var tideLevels = binding.FindProperty("inkTideLevels");
            tideLevels.arraySize = 3;
            for (var i = 0; i < tideLevels.arraySize; i++)
                tideLevels.GetArrayElementAtIndex(i).objectReferenceValue = Prefab("Tide" + (i + 1)).GetComponent<InkTideView>();
        }

        private static void BindGaleLevels(SerializedObject binding)
        {
            var galeLevels = binding.FindProperty("inkGaleLevels");
            galeLevels.arraySize = 3;
            for (var i = 0; i < galeLevels.arraySize; i++)
                galeLevels.GetArrayElementAtIndex(i).objectReferenceValue = Prefab("Gale" + (i + 1)).GetComponent<InkGaleView>();
        }

        private static void BindStoneLevels(SerializedObject binding)
        {
            var stoneLevels = binding.FindProperty("inkStoneLevels");
            stoneLevels.arraySize = 3;
            for (var i = 0; i < stoneLevels.arraySize; i++)
                stoneLevels.GetArrayElementAtIndex(i).objectReferenceValue = Prefab("Stone" + (i + 1)).GetComponent<InkStoneView>();
        }

        private static void BindSteamLevels(SerializedObject binding)
        {
            var steamLevels = binding.FindProperty("inkSteamLevels");
            steamLevels.arraySize = 3;
            for (var i = 0; i < steamLevels.arraySize; i++)
                steamLevels.GetArrayElementAtIndex(i).objectReferenceValue = Prefab("Steam" + (i + 1)).GetComponent<InkSteamView>();
        }

        private static void BindStormLevels(SerializedObject binding)
        {
            var stormLevels = binding.FindProperty("inkStormLevels");
            stormLevels.arraySize = 3;
            for (var i = 0; i < stormLevels.arraySize; i++)
                stormLevels.GetArrayElementAtIndex(i).objectReferenceValue = Prefab("Storm" + (i + 1)).GetComponent<InkStormView>();
        }

        private static GameObject Prefab(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + name + ".prefab")
            ?? throw new InvalidOperationException("Не найден prefab «Чернила и фонари»: " + name);

        private static void ConfigureTexture(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var name = Path.GetFileNameWithoutExtension(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 256f;
            importer.isReadable = false;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.mipMapsPreserveCoverage = name.StartsWith("Flame", StringComparison.Ordinal) ||
                name.StartsWith("Tide", StringComparison.Ordinal) ||
                name.StartsWith("Gale", StringComparison.Ordinal) ||
                name.StartsWith("Stone", StringComparison.Ordinal) ||
                name.StartsWith("Steam", StringComparison.Ordinal) ||
                name.StartsWith("Storm", StringComparison.Ordinal) ||
                name.StartsWith("Wildfire", StringComparison.Ordinal) ||
                name.StartsWith("Magma", StringComparison.Ordinal);
            importer.alphaTestReferenceValue = .40f;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 512;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = name.EndsWith("Fox", StringComparison.Ordinal) ? new Vector2(.68f, .03f)
                : name.StartsWith("Tide", StringComparison.Ordinal) && name.EndsWith("Bell", StringComparison.Ordinal) ? new Vector2(.5f, .90f)
                : name.StartsWith("Tide", StringComparison.Ordinal) && name.EndsWith("Spirit", StringComparison.Ordinal) ? new Vector2(.5f, .05f)
                : name.StartsWith("Gale", StringComparison.Ordinal) && name.EndsWith("Talisman", StringComparison.Ordinal) ? new Vector2(.5f, .50f)
                : name.StartsWith("Gale", StringComparison.Ordinal) && name.EndsWith("Spirit", StringComparison.Ordinal) ? new Vector2(.5f, .05f)
                : name.StartsWith("Stone", StringComparison.Ordinal) && name.EndsWith("Seal", StringComparison.Ordinal) ? new Vector2(.5f, .50f)
                : name.StartsWith("Stone", StringComparison.Ordinal) && name.EndsWith("Spirit", StringComparison.Ordinal) ? new Vector2(.5f, .05f)
                : name.StartsWith("Steam", StringComparison.Ordinal) && name.EndsWith("Plume", StringComparison.Ordinal) ? new Vector2(.5f, .08f)
                : name.StartsWith("Steam", StringComparison.Ordinal) && name.EndsWith("Spirit", StringComparison.Ordinal) ? new Vector2(.5f, .05f)
                : name.StartsWith("Storm", StringComparison.Ordinal) && name.EndsWith("Crest", StringComparison.Ordinal) ? new Vector2(.5f, .50f)
                : name.StartsWith("Storm", StringComparison.Ordinal) && name.EndsWith("Carp", StringComparison.Ordinal) ? new Vector2(.5f, .14f)
                : new Vector2(.5f, .03f);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            var mobile = importer.GetPlatformTextureSettings("iPhone");
            mobile.overridden = true;
            mobile.maxTextureSize = 512;
            mobile.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(mobile);
            importer.SaveAndReimport();
        }

        private static Material Material(string name, Shader shader)
        {
            var path = Materials + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Sprite LoadSprite(string name) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(Sprites + name + ".png")
            ?? throw new InvalidOperationException("Не найден игровой спрайт: " + name);

        public static void RebuildFlamePrefabs()
        {
            var shrine = AssetDatabase.LoadAssetAtPath<Material>(Materials + "Shrine.mat");
            ConfigureFoundationTexture();
            var stone = FoundationMaterial();
            var foundation = BuildFoundation();
            BuildFlame(1, shrine, stone, foundation, .96f, .62f);
            BuildFlame(2, shrine, stone, foundation, 1.06f, .71f);
            BuildFlame(3, shrine, stone, foundation, 1.16f, .78f);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildTidePrefabs()
        {
            var shrine = AssetDatabase.LoadAssetAtPath<Material>(Materials + "Shrine.mat")
                ?? throw new InvalidOperationException("Не найден общий материал Shrine.mat.");
            var stone = FoundationMaterial();
            var foundation = AssetDatabase.LoadAssetAtPath<Mesh>(FoundationPath) ?? BuildFoundation();
            BuildTide(1, shrine, stone, foundation, 1.24f, -.14f, .40f, new Vector2(-.15f, .84f), .94f, new Vector2(.26f, .02f));
            BuildTide(2, shrine, stone, foundation, 1.44f, -.14f, .46f, new Vector2(-.14f, .85f), 1.06f, new Vector2(.29f, .02f));
            BuildTide(3, shrine, stone, foundation, 1.76f, -.16f, .48f, new Vector2(-.21f, .86f), 1.18f, new Vector2(.31f, .02f));
            AssetDatabase.SaveAssets();
        }

        public static void RebuildGalePrefabs()
        {
            var shrine = AssetDatabase.LoadAssetAtPath<Material>(Materials + "Shrine.mat")
                ?? throw new InvalidOperationException("Не найден общий материал Shrine.mat.");
            var stone = FoundationMaterial();
            var foundation = AssetDatabase.LoadAssetAtPath<Mesh>(FoundationPath) ?? BuildFoundation();
            BuildGale(1, shrine, stone, foundation, 1.22f, -.14f, .48f, new Vector2(-.15f, .74f), .94f, new Vector2(.26f, .02f));
            BuildGale(2, shrine, stone, foundation, 1.44f, -.15f, .50f, new Vector2(-.16f, .72f), 1.08f, new Vector2(.30f, .02f));
            BuildGale(3, shrine, stone, foundation, 1.78f, -.17f, .62f, new Vector2(-.18f, .70f), 1.20f, new Vector2(.31f, .02f));
            AssetDatabase.SaveAssets();
        }

        public static void RebuildStonePrefabs()
        {
            var shrine = AssetDatabase.LoadAssetAtPath<Material>(Materials + "Shrine.mat")
                ?? throw new InvalidOperationException("Не найден общий материал Shrine.mat.");
            var stone = FoundationMaterial();
            var foundation = AssetDatabase.LoadAssetAtPath<Mesh>(FoundationPath) ?? BuildFoundation();
            BuildStone(1, shrine, stone, foundation, .96f, -.14f, .46f, new Vector2(-.14f, .94f), .94f, new Vector2(.28f, .02f));
            BuildStone(2, shrine, stone, foundation, 1.24f, -.15f, .54f, new Vector2(-.15f, .98f), 1.08f, new Vector2(.30f, .02f));
            BuildStone(3, shrine, stone, foundation, 1.62f, -.17f, .68f, new Vector2(-.16f, 1.14f), 1.20f, new Vector2(.32f, .02f));
            AssetDatabase.SaveAssets();
        }

        public static void RebuildSteamPrefabs()
        {
            var shrine = AssetDatabase.LoadAssetAtPath<Material>(Materials + "Shrine.mat")
                ?? throw new InvalidOperationException("Не найден общий материал Shrine.mat.");
            var stone = FoundationMaterial();
            var foundation = AssetDatabase.LoadAssetAtPath<Mesh>(FoundationPath) ?? BuildFoundation();
            BuildSteam(1, shrine, stone, foundation, .76f, -.16f, .72f, new Vector2(-.16f, .54f), .96f, new Vector2(.28f, .02f), .45f);
            BuildSteam(2, shrine, stone, foundation, 1.02f, -.16f, .70f, new Vector2(-.16f, .78f), 1.08f, new Vector2(.31f, .02f), .72f);
            BuildSteam(3, shrine, stone, foundation, 1.38f, -.18f, .86f, new Vector2(-.23f, .95f), 1.22f, new Vector2(.33f, .02f), .63f);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildStormPrefabs()
        {
            var shrine = AssetDatabase.LoadAssetAtPath<Material>(Materials + "Shrine.mat")
                ?? throw new InvalidOperationException("Не найден общий материал Shrine.mat.");
            var stone = FoundationMaterial();
            var foundation = AssetDatabase.LoadAssetAtPath<Mesh>(FoundationPath) ?? BuildFoundation();
            BuildStorm(1, shrine, stone, foundation, .64f, 0f, .80f, new Vector2(-.08f, .88f), .96f, new Vector2(.04f, .40f), .84f, .81f);
            BuildStorm(2, shrine, stone, foundation, .64f, 0f, .88f, new Vector2(0f, 1.02f), 1.18f, new Vector2(.02f, .42f), .66f, .71f);
            BuildStorm(3, shrine, stone, foundation, .78f, 0f, 1.04f, new Vector2(0f, 1.22f), 1.40f, new Vector2(.03f, .54f), .82f, .74f);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("VEILWARD/Ink and Lanterns/Rebuild tower foundations")]
        public static void RebuildFoundations()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Остановите Play Mode перед пересборкой.");

            RebuildFlamePrefabs();
            RebuildTidePrefabs();
            RebuildGalePrefabs();
            RebuildStonePrefabs();
            RebuildSteamPrefabs();
            RebuildStormPrefabs();
            RebuildExpandedHybrids();
            EnemyModelBuilder.NormalizeSerializedWhitespace(FoundationMaterialPath);
        }

        private static Material FoundationMaterial()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Game/Art/Shaders/InkFoundation.shader")
                ?? throw new InvalidOperationException("Не найден шейдер основания.");
            var material = Material("MAT_Tower_Foundation", shader);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(FoundationTexturePath)
                ?? throw new InvalidOperationException("Не найдена текстура основания.");
            if (material.shader != shader || material.GetTexture("_BaseMap") != texture)
            {
                material.shader = shader;
                material.SetTexture("_BaseMap", texture);
                EditorUtility.SetDirty(material);
            }
            return material;
        }

        private static void ConfigureFoundationTexture()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(FoundationTexturePath);
            importer.textureType = TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.sRGBTexture = true;
            importer.isReadable = false;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.maxTextureSize = 256;
            foreach (var platform in new[] { "iPhone", "Android" })
            {
                var mobile = importer.GetPlatformTextureSettings(platform);
                mobile.overridden = true;
                mobile.maxTextureSize = 256;
                mobile.format = TextureImporterFormat.ASTC_4x4;
                importer.SetPlatformTextureSettings(mobile);
            }
            importer.SaveAndReimport();
        }

        private static Mesh BuildFoundation()
        {
            // Отсчёт от передней грани. Апофема крышки и её высота сохраняют контакт #136.
            const float top = .413f;
            const float foot = .413f;
            const float shoulder = BillboardHeight - .052f;
            var corners = new[]
            {
                new Vector2(.42f, -1), new Vector2(-.42f, -1), new Vector2(-1, -.40f), new Vector2(-1, .41f),
                new Vector2(-.42f, 1), new Vector2(.42f, 1), new Vector2(1, .40f), new Vector2(1, -.41f)
            };
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var uv = new List<Vector2>();
            var colors = new List<Color32>();

            // Координаты в пикселях от верхнего левого угла Tower_Foundation.svg.
            void Vertex(int i, float radius, float height, float u, float v, Color32 color)
            {
                vertices.Add(new Vector3(corners[i].x * radius, height, corners[i].y * radius));
                uv.Add(new Vector2(u / 256, 1 - v / 256));
                colors.Add(color);
            }

            void Quad()
            {
                int n = vertices.Count - 4;
                triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }

            for (var i = 0; i < 8; i++)
            {
                Vertex(i, top, BillboardHeight, 128 + 84 * corners[i].x, 96 - 84 * corners[i].y, Color.white);
                if (i >= 2) triangles.AddRange(new[] { 0, i - 1, i });
            }

            // Три развёртки стенок. Свет слева, на передней грани золотой ромб.
            byte[] light = { 220, 255, 232, 209, 195, 160, 139, 158 };
            for (var i = 0; i < 8; i++)
            {
                int j = (i + 1) % 8;
                var tint = new Color32(light[i], light[i], light[i], 255);
                int center = i == 0 ? 128 : i % 3 == 1 ? 44 : 212;

                void Band(float r0, float y0, int v0, float r1, float y1, int v1)
                {
                    Vertex(i, r0, y0, center + 36, v0, tint);
                    Vertex(j, r0, y0, center - 36, v0, tint);
                    Vertex(j, r1, y1, center - 36, v1, tint);
                    Vertex(i, r1, y1, center + 36, v1, tint);
                    Quad();
                }

                Band(foot, 0, 248, .438f, shoulder, 217);
                Band(.438f, shoulder, 217, top, BillboardHeight, 196);

                // Короткий градиент на земле. Внешний край не выходит за прежний габарит.
                var outer = new Color32(92, 96, 130, 0);
                var inner = new Color32(92, 96, 130, 174);
                Vertex(i, .45f, .003f, 128, 96, outer);
                Vertex(j, .45f, .003f, 128, 96, outer);
                Vertex(j, foot, 0, 128, 96, inner);
                Vertex(i, foot, 0, 128, 96, inner);
                Quad();
            }

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(FoundationPath);
            var isNew = mesh == null;
            if (isNew) mesh = new Mesh { name = "Ink Flame Foundation" };
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            if (isNew) AssetDatabase.CreateAsset(mesh, FoundationPath);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void BuildFlame(int level, Material material, Material stone, Mesh foundation, float shrineHeight, float foxHeight)
        {
            var name = "Flame" + level;
            var root = new GameObject(name);
            try
            {
                var baseTransform = Child(root.transform, "Flame Foundation", Vector3.zero);
                baseTransform.gameObject.AddComponent<MeshFilter>().sharedMesh = foundation;
                baseTransform.gameObject.AddComponent<MeshRenderer>().sharedMaterial = stone;
                // При переносе основания на остров сохраняем экранную опору спрайта и world-space muzzle.
                var billboard = Child(root.transform, "Billboard", Vector3.up * BillboardHeight);
                var shrine = Draw(billboard, "Shrine", LoadSprite(name + "Shrine"), material);
                var shrineScale = shrineHeight / shrine.sprite.bounds.size.y;
                shrine.transform.localScale = Vector3.one * shrineScale;

                // Плоскость лиса чуть ближе к камере, чтобы лапы лежали поверх конька.
                var perch = Child(billboard, "Fox pose", new Vector3(0f, shrineHeight * .87f, -.012f));
                var fox = Draw(perch, "Fox", LoadSprite(name + "Fox"), material);
                fox.transform.localScale = Vector3.one * (foxHeight / fox.sprite.bounds.size.y);
                var muzzle = Child(perch, "Muzzle", new Vector3(fox.sprite.bounds.max.x * fox.transform.localScale.x - .012f,
                    foxHeight * .75f, -.04f));

                var view = new SerializedObject(root.AddComponent<InkFlameView>());
                view.FindProperty("billboard").objectReferenceValue = billboard;
                view.FindProperty("fox").objectReferenceValue = perch;
                view.FindProperty("muzzle").objectReferenceValue = muzzle;
                view.ApplyModifiedPropertiesWithoutUndo();
                Save(root, name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildTide(int level, Material material, Material stone, Mesh foundation,
            float shrineHeight, float shrineX, float bellHeight, Vector2 bellPos, float spiritHeight, Vector2 spiritPos)
        {
            var name = "Tide" + level;
            var root = new GameObject(name);
            try
            {
                var baseTransform = Child(root.transform, "Tide Foundation", Vector3.zero);
                baseTransform.gameObject.AddComponent<MeshFilter>().sharedMesh = foundation;
                baseTransform.gameObject.AddComponent<MeshRenderer>().sharedMaterial = stone;

                var billboard = Child(root.transform, "Billboard", Vector3.up * BillboardHeight);
                var shrine = Draw(billboard, "Shrine", LoadSprite(name + "Shrine"), material);
                shrine.transform.localPosition = new Vector3(shrineX, 0f, 0f);
                shrine.transform.localScale = Vector3.one * (shrineHeight / shrine.sprite.bounds.size.y);

                // Подвесной колокол висит внутри открытой арки и качается вокруг верхней проушины.
                var bellPose = Child(billboard, "Bell pose", new Vector3(bellPos.x, bellPos.y, -.015f));
                var bell = Draw(bellPose, "Bell", LoadSprite(name + "Bell"), material);
                bell.transform.localScale = Vector3.one * (bellHeight / bell.sprite.bounds.size.y);
                var muzzle = Child(bellPose, "Muzzle", new Vector3(0f, -bellHeight * .75f, -.030f));

                // Водяной дух-хранитель стоит у чаши на переднем плане и поворачивается к цели.
                var spiritPose = Child(billboard, "Spirit pose", new Vector3(spiritPos.x, spiritPos.y, -.030f));
                var spirit = Draw(spiritPose, "Spirit", LoadSprite(name + "Spirit"), material);
                spirit.transform.localScale = Vector3.one * (spiritHeight / spirit.sprite.bounds.size.y);

                var view = new SerializedObject(root.AddComponent<InkTideView>());
                view.FindProperty("billboard").objectReferenceValue = billboard;
                view.FindProperty("bell").objectReferenceValue = bellPose;
                view.FindProperty("spirit").objectReferenceValue = spiritPose;
                view.FindProperty("muzzle").objectReferenceValue = muzzle;
                view.ApplyModifiedPropertiesWithoutUndo();
                Save(root, name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildGale(int level, Material material, Material stone, Mesh foundation,
            float shrineHeight, float shrineX, float talismanHeight, Vector2 talismanPos, float spiritHeight, Vector2 spiritPos)
        {
            var name = "Gale" + level;
            var root = new GameObject(name);
            try
            {
                var baseTransform = Child(root.transform, "Gale Foundation", Vector3.zero);
                baseTransform.gameObject.AddComponent<MeshFilter>().sharedMesh = foundation;
                baseTransform.gameObject.AddComponent<MeshRenderer>().sharedMaterial = stone;

                var billboard = Child(root.transform, "Billboard", Vector3.up * BillboardHeight);
                var shrine = Draw(billboard, "Shrine", LoadSprite(name + "Shrine"), material);
                shrine.transform.localPosition = new Vector3(shrineX, 0f, 0f);
                shrine.transform.localScale = Vector3.one * (shrineHeight / shrine.sprite.bounds.size.y);

                // Парящий ветряной талисман-печать трепещет в пролёте святилища вокруг центрального pivot.
                var talismanPose = Child(billboard, "Talisman pose", new Vector3(talismanPos.x, talismanPos.y, -.015f));
                var talisman = Draw(talismanPose, "Talisman", LoadSprite(name + "Talisman"), material);
                talisman.transform.localScale = Vector3.one * (talismanHeight / talisman.sprite.bounds.size.y);

                // Крылатый дух ветра с веером стоит на переднем плане и разворачивается к цели.
                var spiritPose = Child(billboard, "Spirit pose", new Vector3(spiritPos.x, spiritPos.y, -.030f));
                var spirit = Draw(spiritPose, "Spirit", LoadSprite(name + "Spirit"), material);
                var spiritScale = spiritHeight / spirit.sprite.bounds.size.y;
                spirit.transform.localScale = Vector3.one * spiritScale;
                var muzzle = Child(spiritPose, "Muzzle", new Vector3(
                    spirit.sprite.bounds.max.x * spiritScale * .82f,
                    spiritHeight * .52f,
                    -.040f));

                var view = new SerializedObject(root.AddComponent<InkGaleView>());
                view.FindProperty("billboard").objectReferenceValue = billboard;
                view.FindProperty("talisman").objectReferenceValue = talismanPose;
                view.FindProperty("spirit").objectReferenceValue = spiritPose;
                view.FindProperty("muzzle").objectReferenceValue = muzzle;
                view.ApplyModifiedPropertiesWithoutUndo();
                Save(root, name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildStone(int level, Material material, Material stone, Mesh foundation,
            float shrineHeight, float shrineX, float sealHeight, Vector2 sealPos, float spiritHeight, Vector2 spiritPos)
        {
            var name = "Stone" + level;
            var root = new GameObject(name);
            try
            {
                var baseTransform = Child(root.transform, "Stone Foundation", Vector3.zero);
                baseTransform.gameObject.AddComponent<MeshFilter>().sharedMesh = foundation;
                baseTransform.gameObject.AddComponent<MeshRenderer>().sharedMaterial = stone;

                var billboard = Child(root.transform, "Billboard", Vector3.up * BillboardHeight);
                var shrine = Draw(billboard, "Shrine", LoadSprite(name + "Shrine"), material);
                shrine.transform.localPosition = new Vector3(shrineX, 0f, 0f);
                shrine.transform.localScale = Vector3.one * (shrineHeight / shrine.sprite.bounds.size.y);

                // Парящая расколотая каменная печать держится над ложем святилища вокруг центрального pivot.
                var sealPose = Child(billboard, "Seal pose", new Vector3(sealPos.x, sealPos.y, -.015f));
                var seal = Draw(sealPose, "Seal", LoadSprite(name + "Seal"), material);
                seal.transform.localScale = Vector3.one * (sealHeight / seal.sprite.bounds.size.y);

                // Тяжёлый дух-хранитель камня с молотом стоит на переднем плане и разворачивается к цели.
                var spiritPose = Child(billboard, "Spirit pose", new Vector3(spiritPos.x, spiritPos.y, -.030f));
                var spirit = Draw(spiritPose, "Spirit", LoadSprite(name + "Spirit"), material);
                var spiritScale = spiritHeight / spirit.sprite.bounds.size.y;
                spirit.transform.localScale = Vector3.one * spiritScale;
                var muzzle = Child(spiritPose, "Muzzle", new Vector3(
                    spirit.sprite.bounds.max.x * spiritScale * .85f,
                    spiritHeight * .30f,
                    -.040f));

                var view = new SerializedObject(root.AddComponent<InkStoneView>());
                view.FindProperty("billboard").objectReferenceValue = billboard;
                view.FindProperty("seal").objectReferenceValue = sealPose;
                view.FindProperty("spirit").objectReferenceValue = spiritPose;
                view.FindProperty("muzzle").objectReferenceValue = muzzle;
                view.ApplyModifiedPropertiesWithoutUndo();
                Save(root, name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildSteam(int level, Material material, Material stone, Mesh foundation,
            float shrineHeight, float shrineX, float plumeHeight, Vector2 plumePos, float spiritHeight, Vector2 spiritPos, float muzzleHeightRatio)
        {
            var name = "Steam" + level;
            var root = new GameObject(name);
            try
            {
                var baseTransform = Child(root.transform, "Steam Foundation", Vector3.zero);
                baseTransform.gameObject.AddComponent<MeshFilter>().sharedMesh = foundation;
                baseTransform.gameObject.AddComponent<MeshRenderer>().sharedMaterial = stone;

                var billboard = Child(root.transform, "Billboard", Vector3.up * BillboardHeight);
                var shrine = Draw(billboard, "Shrine", LoadSprite(name + "Shrine"), material);
                shrine.transform.localPosition = new Vector3(shrineX, 0f, 0f);
                shrine.transform.localScale = Vector3.one * (shrineHeight / shrine.sprite.bounds.size.y);

                // Облачный завиток пара поднимается из ритуальной чаши вокруг нижнего pivot.
                var plumePose = Child(billboard, "Plume pose", new Vector3(plumePos.x, plumePos.y, -.015f));
                var plume = Draw(plumePose, "Plume", LoadSprite(name + "Plume"), material);
                plume.transform.localScale = Vector3.one * (plumeHeight / plume.sprite.bounds.size.y);

                // Туманная лисица стоит у чаши на переднем плане и разворачивается к цели.
                var spiritPose = Child(billboard, "Spirit pose", new Vector3(spiritPos.x, spiritPos.y, -.030f));
                var spirit = Draw(spiritPose, "Spirit", LoadSprite(name + "Spirit"), material);
                var spiritScale = spiritHeight / spirit.sprite.bounds.size.y;
                spirit.transform.localScale = Vector3.one * spiritScale;
                var muzzle = Child(spiritPose, "Muzzle", new Vector3(
                    spirit.sprite.bounds.max.x * spiritScale * .86f,
                    spiritHeight * muzzleHeightRatio,
                    -.040f));

                var view = new SerializedObject(root.AddComponent<InkSteamView>());
                view.FindProperty("billboard").objectReferenceValue = billboard;
                view.FindProperty("plume").objectReferenceValue = plumePose;
                view.FindProperty("spirit").objectReferenceValue = spiritPose;
                view.FindProperty("muzzle").objectReferenceValue = muzzle;
                view.ApplyModifiedPropertiesWithoutUndo();
                Save(root, name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [MenuItem("VEILWARD/Ink and Lanterns/Import and bind Wildfire and Magma")]
        public static void ImportAndBindExpandedHybrids()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Остановите Play Mode перед импортом.");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var family in new[] { "Wildfire", "Magma" })
                foreach (var png in Directory.GetFiles(Sprites, family + "*.png"))
                    ConfigureTexture(png.Replace('\\', '/'));
            RebuildExpandedHybrids();
            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.OpenScene(BattlePath);
            var binding = new SerializedObject(Object.FindFirstObjectByType<BattleSceneController>());
            BindExpandedHybrids(binding);
            binding.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void BindExpandedHybrids(SerializedObject binding)
        {
            foreach (var family in new[] { "Wildfire", "Magma" })
            {
                var levels = binding.FindProperty("ink" + family + "Levels");
                levels.arraySize = 3;
                for (int i = 0; i < 3; i++)
                    levels.GetArrayElementAtIndex(i).objectReferenceValue = Prefab(family + (i + 1)).GetComponent<InkHybridView>();
            }
        }

        private static void RebuildExpandedHybrids()
        {
            var shrine = AssetDatabase.LoadAssetAtPath<Material>(Materials + "Shrine.mat")
                ?? throw new InvalidOperationException("Не найден общий материал Shrine.");
            var stone = FoundationMaterial();
            var foundation = AssetDatabase.LoadAssetAtPath<Mesh>(FoundationPath) ?? BuildFoundation();
            Build("Wildfire1", false, .65f, .80f, .46f, .32f, .68f);
            Build("Wildfire2", false, .79f, 1.02f, .53f, .36f, .67f);
            Build("Wildfire3", false, .96f, 1.22f, .63f, .38f, .65f);
            Build("Magma1", true, .54f, .80f, .35f, .11f, .61f);
            Build("Magma2", true, .68f, .96f, .47f, .08f, .65f);
            Build("Magma3", true, .81f, 1.13f, .55f, .05f, .63f);

            void Build(string name, bool heavy, float height, float size, float y, float mouthX, float mouthY)
            {
                var root = new GameObject(name);
                try
                {
                    var slab = Child(root.transform, "Foundation", Vector3.zero);
                    slab.gameObject.AddComponent<MeshFilter>().sharedMesh = foundation;
                    slab.gameObject.AddComponent<MeshRenderer>().sharedMaterial = stone;
                    var board = Child(root.transform, "Billboard", Vector3.up * BillboardHeight);
                    var pedestal = Draw(board, "Base", LoadSprite(name + "Base"), shrine);
                    pedestal.transform.localScale = Vector3.one * (height / pedestal.sprite.bounds.size.y);
                    var pose = Child(board, "Spirit pose", new Vector3(0, y, .025f));
                    var spirit = Draw(pose, "Spirit", LoadSprite(name + "Spirit"), shrine);
                    var bounds = spirit.sprite.bounds;
                    spirit.transform.localScale = Vector3.one * (size / bounds.size.y);
                    var muzzle = Child(pose, "Muzzle", new Vector3(mouthX * bounds.size.x / bounds.size.y, mouthY, -.06f) * size);
                    var view = new SerializedObject(root.AddComponent<InkHybridView>());
                    view.FindProperty("billboard").objectReferenceValue = board;
                    view.FindProperty("spirit").objectReferenceValue = pose;
                    view.FindProperty("muzzle").objectReferenceValue = muzzle;
                    view.FindProperty("heavy").boolValue = heavy;
                    view.ApplyModifiedPropertiesWithoutUndo();
                    Save(root, name);
                }
                finally { Object.DestroyImmediate(root); }
            }
        }

        private static void BuildStorm(int level, Material material, Material stone, Mesh foundation,
            float baseHeight, float baseX, float crestHeight, Vector2 crestPos, float carpHeight, Vector2 carpPos,
            float muzzleXRatio, float muzzleYRatio)
        {
            var name = "Storm" + level;
            var root = new GameObject(name);
            try
            {
                var baseTransform = Child(root.transform, "Storm Foundation", Vector3.zero);
                baseTransform.gameObject.AddComponent<MeshFilter>().sharedMesh = foundation;
                baseTransform.gameObject.AddComponent<MeshRenderer>().sharedMaterial = stone;

                var billboard = Child(root.transform, "Billboard", Vector3.up * BillboardHeight);
                var pedestal = Draw(billboard, "Base", LoadSprite(name + "Base"), material);
                pedestal.transform.localPosition = new Vector3(baseX, 0f, 0f);
                pedestal.transform.localScale = Vector3.one * (baseHeight / pedestal.sprite.bounds.size.y);

                // Задний слой ветровых лент и грозового венца парит и усиливается на выстреле вокруг центрального pivot.
                var crestPose = Child(billboard, "Crest pose", new Vector3(crestPos.x, crestPos.y, -.015f));
                var crest = Draw(crestPose, "Crest", LoadSprite(name + "Crest"), material);
                crest.transform.localScale = Vector3.one * (crestHeight / crest.sprite.bounds.size.y);

                // Живой Грозовой карп поднимается из водоворота на переднем плане и разворачивается к цели.
                var carpPose = Child(billboard, "Carp pose", new Vector3(carpPos.x, carpPos.y, -.030f));
                var carp = Draw(carpPose, "Carp", LoadSprite(name + "Carp"), material);
                var carpScale = carpHeight / carp.sprite.bounds.size.y;
                carp.transform.localScale = Vector3.one * carpScale;
                var muzzle = Child(carpPose, "Muzzle", new Vector3(
                    carp.sprite.bounds.max.x * carpScale * muzzleXRatio,
                    Mathf.Lerp(carp.sprite.bounds.min.y, carp.sprite.bounds.max.y, muzzleYRatio) * carpScale,
                    -.040f));

                var view = new SerializedObject(root.AddComponent<InkStormView>());
                view.FindProperty("billboard").objectReferenceValue = billboard;
                view.FindProperty("crest").objectReferenceValue = crestPose;
                view.FindProperty("carp").objectReferenceValue = carpPose;
                view.FindProperty("muzzle").objectReferenceValue = muzzle;
                view.ApplyModifiedPropertiesWithoutUndo();
                Save(root, name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [MenuItem("VEILWARD/Ink and Lanterns/Rebuild ground enemies")]
        public static void RebuildGroundEnemies()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Остановите Play Mode перед пересборкой.");
            BuildGroundEnemies(AssetDatabase.LoadAssetAtPath<Material>(Materials + "Spirit.mat"),
                AssetDatabase.LoadAssetAtPath<Material>(Materials + "SpiritOccluded.mat"));
        }

        private static void BuildGroundEnemies(Material body, Material ghost)
        {
            BuildEnemy("Shade", EnemyModelBuilder.ShadePath, body, ghost, 1.19f, false);
            BuildEnemy("ArmoredShade", EnemyModelBuilder.ShadePath, body, ghost, 1.24f, false);
            BuildEnemy("Swarm", EnemyModelBuilder.ShadePath, body, ghost, .63f, false);
            BuildEnemy("Warden", EnemyModelBuilder.BossPath, body, ghost, 1.83f, true);
        }

        // Измеряем нижнюю границу рисунка до сжатия. В игре текстура остаётся non-readable.
        private static float GroundOffset(Sprite sprite)
        {
            var png = new Texture2D(2, 2);
            try
            {
                if (png.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite))))
                {
                    var pixels = png.GetPixels32();
                    for (int i = 0; i < pixels.Length; i++)
                        if (pixels[i].a >= 128)
                            return (i / png.width - sprite.pivot.y) / sprite.pixelsPerUnit;
                }
                throw new InvalidDataException(sprite.name);
            }
            finally { Object.DestroyImmediate(png); }
        }

        private static void BuildEnemy(string name, string legacyPath, Material material, Material ghost,
            float height, bool warden, bool flying = false)
        {
            // Существующий root сохраняет HP и статусы вместе со всеми ссылками.
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(legacyPath));
            root.name = name;
            try
            {
                if (name == "Swarm" || flying)
                {
                    var health = new SerializedObject(root.GetComponentInChildren<EnemyHealthBarView>());
                    var bar = (Transform)health.FindProperty("barRoot").objectReferenceValue;
                    bar.localPosition = Vector3.up * (flying ? 1.15f : .74f);
                    bar.localScale = new Vector3(.38f, .65f, 1f);
                }
                var model = root.GetComponentInChildren<EnemyModelView>();
                Object.DestroyImmediate(model.Model.gameObject);
                var billboard = Child(model.transform, "Billboard", Vector3.up * (flying ? .35f : EnemyRoad.SurfaceY));
                var ink = billboard.gameObject.AddComponent<InkEnemyView>();
                var first = LoadSprite(name + "Stride0");
                var body = Draw(billboard, "Paper pose", first, material);
                var scale = height / first.bounds.size.y;
                billboard.localScale = Vector3.one * scale;
                var cue = Draw(body.transform, "Occlusion", first, ghost);

                var inkData = new SerializedObject(ink);
                inkData.FindProperty("body").objectReferenceValue = body;
                inkData.FindProperty("occluded").objectReferenceValue = cue;
                inkData.FindProperty("warden").boolValue = warden;
                inkData.FindProperty("flying").boolValue = flying;
                inkData.FindProperty("cyclesPerSecond").floatValue = name switch
                {
                    "Warden" => 1.7f,
                    "ArmoredShade" => 1.95f,
                    "Swarm" => 4.15f,
                    "Flyer" => 4.5f,
                    _ => 3.5f
                };
                var stride = inkData.FindProperty("stride");
                stride.arraySize = 4;
                stride.GetArrayElementAtIndex(0).objectReferenceValue = first;
                stride.GetArrayElementAtIndex(1).objectReferenceValue = LoadSprite(name + "Stride1");
                stride.GetArrayElementAtIndex(2).objectReferenceValue = first;
                stride.GetArrayElementAtIndex(3).objectReferenceValue = LoadSprite(name + "Stride2");
                if (!flying)
                {
                    var offsets = inkData.FindProperty("groundOffsets");
                    offsets.arraySize = stride.arraySize;
                    for (int i = 0; i < stride.arraySize; i++)
                        offsets.GetArrayElementAtIndex(i).floatValue = GroundOffset((Sprite)stride.GetArrayElementAtIndex(i).objectReferenceValue);
                }
                inkData.ApplyModifiedPropertiesWithoutUndo();

                var view = new SerializedObject(model);
                view.FindProperty("model").objectReferenceValue = billboard;
                view.FindProperty("ink").objectReferenceValue = ink;
                foreach (var clip in new[] { "idle", "move", "hit", "death", "leak" })
                    view.FindProperty(clip).objectReferenceValue = null;
                view.ApplyModifiedPropertiesWithoutUndo();
                Save(root, name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static Transform Child(Transform parent, string name, Vector3 position)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        private static SpriteRenderer Draw(Transform parent, string name, Sprite sprite, Material material)
        {
            var renderer = Child(parent, name, Vector3.zero).gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.spriteSortPoint = SpriteSortPoint.Pivot;
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static void Save(GameObject root, string name)
        {
            var path = Prefabs + name + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            EnemyModelBuilder.NormalizeSerializedWhitespace(path);
        }
    }
}
