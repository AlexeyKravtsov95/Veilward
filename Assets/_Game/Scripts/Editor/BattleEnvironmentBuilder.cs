using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Veilward.Domain;
using Veilward.Presentation;
using Object = UnityEngine.Object;

namespace Veilward.Editor
{
    // Статическое и презентационное окружение первой карты (Hybrid A + спокойный фон B + компактное Сердце Печати A).
    // Не владеет Domain/input и сохраняет совместимость с историческим ART.4 FBX kit.
    public static class BattleEnvironmentBuilder
    {
        public const string RootName = "Sanctuary Environment";
        public const string LegacyArt4RootName = "Sanctuary Environment ART4";
        public const string ModelFolder = "Assets/_Game/Art/Models/ART4/";
        public const string PrefabFolder = "Assets/_Game/Prefabs/ART4/";
        public const string BattlefieldTexturesFolder = "Assets/_Game/Art/Textures/Battlefield/";
        public const string BattlefieldSpritesFolder = "Assets/_Game/Art/Sprites/Battlefield/";
        public const string BattlefieldMaterialsFolder = "Assets/_Game/Art/Materials/Battlefield/";
        public const string BattlefieldModelsFolder = "Assets/_Game/Art/Models/Battlefield/";
        public const string BattlefieldPrefabsFolder = "Assets/_Game/Prefabs/Battlefield/";
        public const string SealHeartPrefabPath = BattlefieldPrefabsFolder + "P_Environment_SealHeart_Ink.prefab";
        public const string SpawnGatePrefabPath = BattlefieldPrefabsFolder + "P_Environment_SpawnGate_Ink.prefab";
        private const string SanctuaryTempleSprite = "SanctuaryTempleFacade";
        private static readonly Vector2 SanctuaryTempleSocketPivot = new Vector2(.516f, .402f);
        private const string BridgeAltarSprite = "BridgeHeartAltar";
        private static readonly Vector2 BridgeAltarSocketPivot = new Vector2(.5667f, .4866f);
        private const string WindGardenMillBackSprite = "WindGardenHeartMill";
        private const string WindGardenMillCrownSprite = "WindGardenHeartMillCrown";
        private static readonly Vector2 WindGardenMillSocketPivot = new Vector2(.4596f, .1520f);
        internal const string WindGardenPrefabPath = BattlefieldPrefabsFolder + "P_Environment_WindGarden.prefab";
        internal const string StormPassPrefabPath = BattlefieldPrefabsFolder + "P_Environment_StormPass.prefab";
        internal const string LastSealPrefabPath = BattlefieldPrefabsFolder + "P_Environment_LastSeal.prefab";
        internal const string CrimsonGatePrefabPath = BattlefieldPrefabsFolder + "P_Environment_CrimsonGate.prefab";
        internal const string SunkenArchivePrefabPath = BattlefieldPrefabsFolder + "P_Environment_SunkenArchive.prefab";
        internal const string MoonlitRuinsPrefabPath = BattlefieldPrefabsFolder + "P_Environment_MoonlitRuins.prefab";
        internal const string MistTerracesPrefabPath = BattlefieldPrefabsFolder + "P_Environment_MistTerraces.prefab";
        internal const string ObservatoryPrefabPath = BattlefieldPrefabsFolder + "P_Environment_Observatory.prefab";
        internal const string BridgePrefabPath = BattlefieldPrefabsFolder + "P_Environment_BridgeBetweenIslands.prefab";

        public static readonly Vector3 CameraPosition = new Vector3(-2.2f, 10.6f, -13.6f);
        public static readonly Vector3 CameraLookTarget = new Vector3(-0.5f, 0.18f, -0.15f);
        public const float CameraBaseOrthoSize = BattleCameraFraming.DefaultOrthoSize;
        public const float CameraReferenceMinAspect = BattleCameraFraming.DefaultReferenceMinAspect;
        public const float RoadSurfaceY = EnemyRoad.SurfaceY;
        private const string BridgeRouteMeshName = "BridgeRoute";
        private const float RoadHalfWidth = .48f;
        private const float RoadTextureRepeatsPerUnit = .48f;

        public static readonly string[] ModelNames =
        {
            "Environment_SanctuaryIsland", "Environment_SanctuaryPath",
            "Environment_BuildSocket", "Environment_SpawnGate", "Environment_SealHeart", "Environment_RimPine"
        };

        [MenuItem("VEILWARD/ART.4/Import environment kit")]
        public static void Import()
        {
            if (UnityEngine.Application.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            Directory.CreateDirectory(PrefabFolder); AssetDatabase.Refresh();
            var surface = Shared("MAT_Art1_Surface"); var glow = Shared("MAT_Art1_Glow");
            var mask = Shared("MAT_Art21_TowerMask");
            foreach (var name in ModelNames)
            {
                var path = ModelFolder + name + ".fbx";
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) throw new InvalidOperationException("Missing original model: " + path);
                importer.globalScale = 1; importer.useFileScale = true; importer.bakeAxisConversion = true;
                importer.isReadable = false; importer.importAnimation = false; importer.importCameras = false;
                importer.importLights = false; importer.addCollider = false;
                importer.importNormals = ModelImporterNormals.Import; importer.importTangents = ModelImporterTangents.None;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Art1Surface"), surface);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Art1Glow"), glow);
                importer.SaveAndReimport();
                var root = new GameObject("P_" + name);
                try
                {
                    var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                    model.transform.SetParent(root.transform, false);
                    if (name == "Environment_SpawnGate" || name == "Environment_SealHeart")
                        ShadeOcclusionView.Create(model.transform, mask);
                    PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(name));
                }
                finally { Object.DestroyImmediate(root); }
            }
            AssetDatabase.SaveAssets();
        }

        public static string PrefabPath(string name) => PrefabFolder + "P_" + name + ".prefab";

        [MenuItem("VEILWARD/ART.REWORK.2b/Import battlefield art")]
        public static void ImportBattlefieldArt()
        {
            if (UnityEngine.Application.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            Directory.CreateDirectory(BattlefieldMaterialsFolder);
            Directory.CreateDirectory(BattlefieldModelsFolder);
            Directory.CreateDirectory(BattlefieldPrefabsFolder);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigureBattlefieldTexture("BattleBackdropSky", TextureWrapMode.Clamp, 1024, false);
            ConfigureBattlefieldTexture("BattleBackdropClouds", TextureWrapMode.Clamp, 1024, true);
            ConfigureBattlefieldTexture("BattleBackdropMist", TextureWrapMode.Clamp, 1024, true);
            ConfigureBattlefieldTexture("BattleCloudSkirt", TextureWrapMode.Clamp, 1024, true);
            ConfigureBattlefieldTexture("BattleIslandTop", TextureWrapMode.Clamp, 2048, false);
            ConfigureBattlefieldTexture("BattleIslandCliff", TextureWrapMode.Clamp, 2048, false);
            ConfigureBattlefieldTexture("BattleRoadFlagstone", TextureWrapMode.Repeat, 1024, true);
            ConfigureBattlefieldTexture("BattleWaterfall", TextureWrapMode.Clamp, 512, true);
            ConfigureBattlefieldTexture("BattleSpawnThreshold", TextureWrapMode.Clamp, 1024, true);
            ConfigureBattlefieldTexture("BattleSanctuaryStairs", TextureWrapMode.Clamp, 512, true);

            ConfigureBattlefieldSprite("SealHeartDais", new Vector2(0.5f, 0.08f), 512, true);
            ConfigureBattlefieldSprite("SealHeartCrystal", new Vector2(0.5f, 0.5f), 512, true);
            ConfigureBattlefieldSprite("SealHeartCrystalDamaged", new Vector2(0.5f, 0.5f), 512, false);
            ConfigureBattlefieldSprite("SealHeartRing", new Vector2(0.5f, 0.5f), 512, false);
            ConfigureBattlefieldSprite("SealHeartRingFront", new Vector2(0.5f, 0.5f), 512, false);
            ConfigureBattlefieldSprite("SealHeartRingDamaged", new Vector2(0.5f, 0.5f), 512, false);
            ConfigureBattlefieldSprite("SealHeartGlow", new Vector2(0.5f, 0.5f), 256, false);
            ConfigureBattlefieldSprite("SealHeartShock", new Vector2(0.5f, 0.5f), 256, false);
            ConfigureBattlefieldSprite("SealHeartWisps", new Vector2(0.5f, 0.15f), 256, false);
            var toriiPivot = new Vector2(0.4933f, 0.1533f);
            ConfigureBattlefieldSprite("SpawnToriiGate", toriiPivot, 512, true);
            ConfigureBattlefieldSprite("SpawnToriiBack", toriiPivot, 512, true);
            ConfigureBattlefieldSprite("SpawnToriiFront", toriiPivot, 512, true);
            ConfigureBattlefieldSprite("SpawnPortalVeil", toriiPivot, 512, false);
            ConfigureBattlefieldSprite("SpawnPortalFlare", toriiPivot, 512, false);
            ConfigureBattlefieldSprite("SpawnPortalSilhouette", toriiPivot, 512, false);
            ConfigureBattlefieldSprite("WaterfallBasinLeft", new Vector2(0.5f, 0.72f), 512, false);
            ConfigureBattlefieldSprite("WaterfallBasinRight", new Vector2(0.5f, 0.72f), 512, false);
            ConfigureBattlefieldSprite("PropSakuraBranch", new Vector2(0.20f, 0.08f), 512, true);
            ConfigureBattlefieldSprite("PropStoneLantern", new Vector2(0.5f, 0.04f), 512, true);
            ConfigureBattlefieldSprite("PropMossRocksA", new Vector2(0.5f, 0.08f), 256, true);
            ConfigureBattlefieldSprite("PropBonsaiShrub", new Vector2(0.5f, 0.08f), 256, true);
            ConfigureBattlefieldSprite("PropFernTuft", new Vector2(0.5f, 0.08f), 256, true);
            ConfigureBattlefieldSprite("PropRiverBoulders", new Vector2(0.5f, 0.08f), 256, true);

            EnsureUnlitMaterial("MAT_Battle_BackdropSky", LoadTex("BattleBackdropSky"), transparent: false, renderQueue: (int)RenderQueue.Background + 100);
            EnsureUnlitMaterial("MAT_Battle_BackdropClouds", LoadTex("BattleBackdropClouds"), transparent: true, renderQueue: (int)RenderQueue.Background + 120);
            EnsureUnlitMaterial("MAT_Battle_BackdropMist", LoadTex("BattleBackdropMist"), transparent: true, renderQueue: (int)RenderQueue.Background + 140);
            EnsureUnlitMaterial("MAT_Battle_CloudSkirt", LoadTex("BattleCloudSkirt"), transparent: true, renderQueue: (int)RenderQueue.Transparent - 10);
            EnsureUnlitMaterial("MAT_Battle_IslandTop", LoadTex("BattleIslandTop"), transparent: false, renderQueue: (int)RenderQueue.Geometry);
            EnsureUnlitMaterial("MAT_Battle_IslandCliff", LoadTex("BattleIslandCliff"), transparent: false, renderQueue: (int)RenderQueue.Geometry + 1);
            EnsureUnlitMaterial("MAT_Battle_RoadFlagstone", LoadTex("BattleRoadFlagstone"), transparent: true, renderQueue: (int)RenderQueue.Transparent - 30);
            EnsureUnlitMaterial("MAT_Battle_SpawnThreshold", LoadTex("BattleSpawnThreshold"), transparent: true, renderQueue: (int)RenderQueue.Transparent - 26);
            EnsureUnlitMaterial("MAT_Battle_SanctuaryStairs", LoadTex("BattleSanctuaryStairs"), transparent: true, renderQueue: (int)RenderQueue.Transparent - 26);
            EnsureUnlitMaterial("MAT_Battle_Waterfall", LoadTex("BattleWaterfall"), transparent: true, renderQueue: (int)RenderQueue.Transparent - 20);
            EnsureWaterfallBasinMaterial();
            EnsureToriiMaterial();
            EnsurePortalVeilMaterial();
            EnsureHeartGlowMaterial();

            BuildIslandMeshes();
            BuildSpawnGatePrefab();
            BuildSealHeartPrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        public static GameObject Create(BattleScenarioConfig config, Camera worldCamera = null)
        {
            var simulation = config.CreateSimulation();
            var map = simulation.Grid.Map;
            // Asset рассчитан на принятую первую карту; чужие map contracts не нормализуются молча.
            if (map.Width != 12 || map.Height != 8 || map.Origin != new GridCoordinate(-6, -4) || map.CellSize != 1)
                throw new InvalidOperationException("Battlefield hybrid kit requires the unchanged first mission geometry.");

            EnsureBattlefieldAssetsExist();
            var camRot = worldCamera != null
                ? worldCamera.transform.rotation
                : Quaternion.LookRotation((CameraLookTarget - CameraPosition).normalized, Vector3.up);
            var root = new GameObject(RootName);
            var route = Child("Sanctuary Route", root.transform);
            CreateStaticMesh("Sanctuary Path Surface", route, LoadMesh("SanctuaryRoute"),
                LoadMat("MAT_Battle_RoadFlagstone"), false);
            var heart = CreateRouteLandmarks(simulation, root.transform, camRot);
            AddSanctuaryTemple(heart);
            SetSanctuaryLandscape(root, camRot);
            return root;
        }

        [MenuItem("VEILWARD/Rebuild Sanctuary Landscape")]
        public static void RebuildSanctuaryLandscape()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var root = GameObject.Find(RootName);
            if (root == null) throw new InvalidOperationException("Missing Sanctuary environment");
            SetSanctuaryLandscape(root, Camera.main.transform.rotation);
            AddSanctuaryTemple(root.GetComponentInChildren<SealHeartView>().transform);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        }

        private static void SetSanctuaryLandscape(GameObject root, Quaternion rotation)
        {
            var parent = root.transform;
            // Меняем только прежние декоративные слои. У дороги, ворот и Сердца остаются их scene ID.
            foreach (var name in new[] { "Sanctuary Island/Island Top Plateau", "Sanctuary Island/Island Cliff Skirt",
                         "Sanctuary Waterfalls", "Peripheral Sanctuary Garden" })
            {
                var old = parent.Find(name);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
            var island = parent.Find("Sanctuary Island") ?? Child("Sanctuary Island", parent);
            if (parent.Find("Sanctuary Backdrop") == null) CreateBattleBackdrop(parent, rotation);
            var backdrop = parent.Find("Sanctuary Backdrop");
            // Ближняя дымка за габаритом всей скалы, дальнее небо внутри farClipPlane=65.
            backdrop.localPosition = rotation * Vector3.forward * 7.25f;
            backdrop.Find("Backdrop Sky").GetComponent<Renderer>().sharedMaterial = DaySky("Sanctuary");
            foreach (var (layer, source, alpha, queue) in new[]
                     { ("Backdrop Clouds Mid", "Clouds", .12f, 2930), ("Backdrop Mist Near", "Mist", .09f, 2940) })
            {
                var haze = EnsureUnlitMaterial("MAT_Sanctuary_" + source, LoadTex("BattleBackdrop" + source), true, queue);
                haze.SetColor("_BaseColor", new Color(1f, .90f, .82f, alpha));
                SaveLayer(haze);
                backdrop.Find(layer).GetComponent<Renderer>().sharedMaterial = haze;
            }

            // Переходы к сосне и водопадам сжаты по вертикали вне зоны фундаментов.
            // У правого края кромка поднимается вслед за проекцией рядов сетки.
            var mesh = new Mesh { name = "SanctuaryMeadow" };
            var verts = new List<Vector3>();
            var uv = new List<Vector2>();
            var indices = new List<int>();
            foreach (var (v, west, east) in new[] { (1f, .5f, .5f), (.67f, .237f, .299f),
                         (.31f, -.312f, -.211f), (0f, -.5f, -.5f) })
            {
                int i = verts.Count;
                verts.Add(new Vector3(-.5f, west, 0));
                verts.Add(new Vector3(.5f, east, 0));
                uv.Add(new Vector2(0, v));
                uv.Add(new Vector2(1, v));
                if (i > 0) indices.AddRange(new[] { i - 2, i - 1, i, i, i - 1, i + 1 });
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            SaveMeshAsset(mesh.name, mesh);
            var meadow = LoadMesh("SanctuaryMeadow");
            AssetDatabase.SaveAssetIfDirty(meadow);
            var land = DayLand("Sanctuary");
            var surface = island.Find("Dawn Meadow");
            if (surface == null)
                surface = CreateStaticMesh("Dawn Meadow", island, meadow, land, false).transform;
            surface.GetComponent<MeshFilter>().sharedMesh = meadow;
            surface.GetComponent<Renderer>().sharedMaterial = land;
            surface.SetPositionAndRotation(CameraLookTarget + rotation * new Vector3(0, -.62f, 12f), rotation);
            surface.localScale = new Vector3(17.65f, 9.35f, 1f);
            DressPaintedGate(root.GetComponentInChildren<SpawnPortalView>(), null);
        }

        private static Material DaySky(string location)
        {
            ConfigureBattlefieldTexture(location + "DaySky", TextureWrapMode.Clamp, 1024, false);
            var sky = EnsureUnlitMaterial("MAT_" + location + "_Sky", LoadTex(location + "DaySky"), false, 2000);
            SaveLayer(sky);
            return sky;
        }

        private static Material DayLand(string location)
        {
            ConfigureBattlefieldTexture(location + "DayLand", TextureWrapMode.Clamp, 2048, true);
            var land = EnsureUnlitMaterial("MAT_" + location + "_Land", LoadTex(location + "DayLand"), true, 2950);
            SaveLayer(land);
            return land;
        }

        private static void SaveLayer(Material material)
        {
            material.SetTexture("_MainTex", material.GetTexture("_BaseMap"));
            material.SetColor("_Color", material.GetColor("_BaseColor"));
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            EnemyModelBuilder.NormalizeSerializedWhitespace(AssetDatabase.GetAssetPath(material));
        }

        internal static void AddSanctuaryTemple(Transform heart)
        {
            var artPath = BattlefieldSpritesFolder + SanctuaryTempleSprite + ".png";
            if (AssetDatabase.LoadAssetAtPath<Sprite>(artPath) == null)
                ConfigureBattlefieldSprite(SanctuaryTempleSprite, SanctuaryTempleSocketPivot, 1024, true);

            var billboard = heart.GetComponent<SealHeartView>().BillboardTransform;
            var temple = heart.Find("Sanctuary Temple");
            // Pivot рисованного храма — центр каменного гнезда. Все слои Сердца привязаны к нему.
            var socket = new Vector3(.10f, .49f, -.56f);
            var art = temple != null ? temple.GetComponent<SpriteRenderer>() :
                CreateSpriteChild("Sanctuary Temple", heart, LoadSprite(SanctuaryTempleSprite), LoadShrineMaterial(),
                    Vector3.zero, 2.68f);
            art.transform.localPosition = billboard.localPosition + billboard.localRotation * socket;
            art.transform.localRotation = billboard.localRotation;

            var shadowObject = heart.Find("Temple Contact Shadow");
            var shadow = shadowObject != null ? shadowObject.GetComponent<SpriteRenderer>() :
                CreateSpriteChild("Temple Contact Shadow", heart, LoadSprite("SealHeartGlow"), LoadMat("MAT_Battle_HeartGlow"),
                    Vector3.zero, 1.95f);
            shadow.transform.localPosition = new Vector3(.02f, RoadSurfaceY + .005f, .24f);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var shadowScale = 1.95f / shadow.sprite.bounds.size.y;
            shadow.transform.localScale = new Vector3(1.68f * shadowScale, shadowScale, shadowScale);
            shadow.color = new Color(.05f, .06f, .06f, .44f);

            foreach (var legacy in new[] { heart.Find("Sanctuary Stairs"), billboard.Find("Dais") })
            {
                legacy.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(legacy.gameObject);
            }

            PlaceHeartLayer(billboard.Find("Crystal Pose"), socket + new Vector3(0f, .285f, -.13f), Vector3.one * .53f);
            PlaceHeartLayer(billboard.Find("Rune Ring Pose"), socket + new Vector3(0f, .025f, -.19f),
                new Vector3(.34f, .18f, .34f));
            var idleGlow = billboard.Find("Idle Glow").GetComponent<SpriteRenderer>();
            PlaceHeartLayer(idleGlow.transform, socket + new Vector3(0f, .07f, -.08f),
                Vector3.one * (.66f / idleGlow.sprite.bounds.size.y));
            PlaceHeartLayer(billboard.Find("Shock Ring Pose"), socket + new Vector3(0f, .08f, -.22f), Vector3.one * .75f);
            PlaceHeartLayer(billboard.Find("Void Wisps Pose"), socket + new Vector3(0f, -.01f, -.22f), Vector3.one * .70f);
        }

        internal static void AddBridgeAltar(Transform heart)
        {
            var artPath = BattlefieldSpritesFolder + BridgeAltarSprite + ".png";
            if (AssetDatabase.LoadAssetAtPath<Sprite>(artPath) == null)
                ConfigureBattlefieldSprite(BridgeAltarSprite, BridgeAltarSocketPivot, 1024, true);

            var billboard = heart.GetComponent<SealHeartView>().BillboardTransform;
            var altar = heart.Find("Bridge Altar");
            var basinMat = LoadMat("MAT_Battle_WaterfallBasin");
            // Pivot рисованного алтаря — центр каменного гнезда. Используем не пишущий в Z/Stencil материал,
            // чтобы враги свободно поднимались по низким ступеням без синего силуэта и корректно сортировались с башнями.
            var socket = new Vector3(.02f, .25f, -.82f);
            var art = altar != null ? altar.GetComponent<SpriteRenderer>() :
                CreateSpriteChild("Bridge Altar", heart, LoadSprite(BridgeAltarSprite), basinMat,
                    Vector3.zero, 2.18f);
            art.sharedMaterial = basinMat;
            art.sortingOrder = 0;
            art.transform.localScale = Vector3.one * (2.18f / art.sprite.bounds.size.y);
            art.transform.localPosition = billboard.localPosition + billboard.localRotation * socket;
            art.transform.localRotation = billboard.localRotation;

            var shadowObject = heart.Find("Bridge Contact Shadow");
            var shadow = shadowObject != null ? shadowObject.GetComponent<SpriteRenderer>() :
                CreateSpriteChild("Bridge Contact Shadow", heart, LoadSprite("SealHeartGlow"), basinMat,
                    Vector3.zero, 1.98f);
            shadow.sharedMaterial = basinMat;
            shadow.sortingOrder = -2;
            shadow.transform.localPosition = new Vector3(.06f, RoadSurfaceY + .005f, -.02f);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var shadowScale = 1.98f / shadow.sprite.bounds.size.y;
            shadow.transform.localScale = new Vector3(1.56f * shadowScale, shadowScale, shadowScale);
            shadow.color = new Color(.04f, .06f, .06f, .50f);

            foreach (var legacy in new[] { heart.Find("Sanctuary Stairs"), billboard.Find("Dais") })
            {
                legacy.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(legacy.gameObject);
            }

            PlaceHeartLayer(billboard.Find("Crystal Pose"), socket + new Vector3(0f, .395f, -.13f), Vector3.one * .74f);
            PlaceHeartLayer(billboard.Find("Rune Ring Pose"), socket + new Vector3(0f, .08f, -.19f),
                new Vector3(.48f, .24f, .48f));
            var idleGlow = billboard.Find("Idle Glow").GetComponent<SpriteRenderer>();
            PlaceHeartLayer(idleGlow.transform, socket + new Vector3(0f, .10f, -.08f),
                Vector3.one * (.84f / idleGlow.sprite.bounds.size.y));
            PlaceHeartLayer(billboard.Find("Shock Ring Pose"), socket + new Vector3(0f, .14f, -.22f), Vector3.one * .90f);
            PlaceHeartLayer(billboard.Find("Void Wisps Pose"), socket + new Vector3(0f, .01f, -.22f), Vector3.one * .82f);
        }

        internal static void AddObservatoryArmillary(Transform heart)
        {
            // Центр боковой лестницы лежит на оси дороги. У фасада и сферы один равномерный масштаб.
            ConfigureBattlefieldSprite("ObservatoryRotunda", new Vector2(.376f, .412f), 1024, false, mipBias: -.65f);
            var billboard = heart.GetComponent<SealHeartView>().BillboardTransform;
            var basinMat = LoadMat("MAT_Battle_WaterfallBasin");
            var landing = new Vector3(.04f, 0f, -.81f);
            var socket = landing + new Vector3(0f, -.10f, 0f);
            var back = CreateSpriteChild("Observatory Armillary", heart, LoadSprite("ObservatoryRotunda"), basinMat,
                billboard.localPosition + billboard.localRotation * landing, 2.07f);
            back.transform.localRotation = billboard.localRotation;

            var shadow = CreateSpriteChild("Observatory Contact Shadow", heart, LoadSprite("SealHeartGlow"), basinMat,
                new Vector3(.37f, RoadSurfaceY + .005f, -.84f), 2.05f);
            shadow.sortingOrder = -2;
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadow.transform.localScale = Vector3.Scale(shadow.transform.localScale, new Vector3(1.70f, 1f, 1f));
            shadow.color = new Color(.04f, .06f, .12f, .58f);

            var coreGlow = CreateSpriteChild("Observatory Core Glow", heart, LoadSprite("SealHeartGlow"), basinMat,
                billboard.localPosition + billboard.localRotation * (socket + new Vector3(0f, 0f, -.08f)), .78f);
            coreGlow.sortingOrder = 1;
            coreGlow.transform.localRotation = billboard.localRotation;
            coreGlow.color = new Color(.04f, .96f, 1f, .67f);

            var ringPose = billboard.Find("Rune Ring Pose");
            foreach (var legacy in new[]
                     {
                         heart.Find("Sanctuary Stairs"),
                         billboard.Find("Dais"),
                         ringPose.Find("Rune Ring"),
                         ringPose.Find("Rune Ring Front")
                     })
            {
                legacy.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(legacy.gameObject);
            }

            PlaceHeartLayer(billboard.Find("Crystal Pose"), socket + new Vector3(0f, 0f, -.14f), new Vector3(.89f, .49f, .49f));
            PlaceHeartLayer(ringPose, socket + new Vector3(0f, 0f, -.20f), new Vector3(.56f, .36f, .56f));
            var idleGlow = billboard.Find("Idle Glow").GetComponent<SpriteRenderer>();
            PlaceHeartLayer(idleGlow.transform, socket + new Vector3(0f, 0f, -.08f),
                Vector3.one * (.68f / idleGlow.sprite.bounds.size.y));
            PlaceHeartLayer(billboard.Find("Shock Ring Pose"), socket + new Vector3(0f, 0f, -.23f), Vector3.one * .72f);
            PlaceHeartLayer(billboard.Find("Void Wisps Pose"), socket + new Vector3(0f, 0f, -.23f), Vector3.one * .72f);
        }

        internal static void AddWindGardenMill(Transform heart)
        {
            foreach (var spriteName in new[] { WindGardenMillBackSprite, WindGardenMillCrownSprite })
            {
                var artPath = BattlefieldSpritesFolder + spriteName + ".png";
                var importer = AssetImporter.GetAtPath(artPath) as TextureImporter;
                if (AssetDatabase.LoadAssetAtPath<Sprite>(artPath) == null ||
                    (importer != null && (importer.spritePivot - WindGardenMillSocketPivot).sqrMagnitude > 1e-6f))
                    ConfigureBattlefieldSprite(spriteName, WindGardenMillSocketPivot, 1024, true);
            }

            var billboard = heart.GetComponent<SealHeartView>().BillboardTransform;
            var basinMat = LoadMat("MAT_Battle_WaterfallBasin");
            var toriiMat = LoadMat("MAT_Battle_Torii");
            // Pivot рисованной мельницы — центр пустого бирюзового гнезда в глубине каменного проёма, раскрытого
            // вправо к подходу дороги. Основание, каменная арка и порог вровень с обеими кромками последних плит
            // (Wind Garden Mill, Queue 2985, _DepthWrite=0, _StencilWriteMask=0) стыкуются с WindGardenRoute по фазе
            // кладки и не перекрывают подходящих врагов; верхний силуэт крыши, лопастей и алого вымпела
            // (Wind Garden Mill Crown, MAT_Battle_Torii, Queue 2450, _DepthWrite=1, _StencilWriteMask=0) стоит на
            // +1.15f глубже вдоль оси камеры (за трассой врагов на (5,2)->(1,2), но перед облаками/туманом фона),
            // поэтому отсекает небесный туман без шва обрезки и без перекрытия голов врагов на пороге.
            const float millHeight = 2.42f;
            var socket = new Vector3(-.001f, .014f, -.80f);
            var backObject = heart.Find("Wind Garden Mill");
            var back = backObject != null ? backObject.GetComponent<SpriteRenderer>() :
                CreateSpriteChild("Wind Garden Mill", heart, LoadSprite(WindGardenMillBackSprite), basinMat,
                    Vector3.zero, millHeight);
            back.sharedMaterial = basinMat;
            back.sortingOrder = 0;
            back.transform.localScale = Vector3.one * (millHeight / back.sprite.bounds.size.y);
            back.transform.localPosition = billboard.localPosition + billboard.localRotation * socket;
            back.transform.localRotation = billboard.localRotation;

            var crownObject = heart.Find("Wind Garden Mill Crown");
            var crown = crownObject != null ? crownObject.GetComponent<SpriteRenderer>() :
                CreateSpriteChild("Wind Garden Mill Crown", heart, LoadSprite(WindGardenMillCrownSprite), toriiMat,
                    Vector3.zero, millHeight);
            crown.sharedMaterial = toriiMat;
            crown.sortingOrder = 0;
            crown.transform.localScale = back.transform.localScale;
            crown.transform.localPosition = billboard.localPosition + billboard.localRotation * (socket + new Vector3(0f, 0f, 1.15f));
            crown.transform.localRotation = billboard.localRotation;

            var shadowObject = heart.Find("Wind Garden Contact Shadow");
            var shadow = shadowObject != null ? shadowObject.GetComponent<SpriteRenderer>() :
                CreateSpriteChild("Wind Garden Contact Shadow", heart, LoadSprite("SealHeartGlow"), basinMat,
                    Vector3.zero, 2.04f);
            shadow.sharedMaterial = basinMat;
            shadow.sortingOrder = -2;
            shadow.transform.localPosition = new Vector3(-.04f, RoadSurfaceY + .005f, .02f);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var shadowScale = 2.04f / shadow.sprite.bounds.size.y;
            shadow.transform.localScale = new Vector3(1.68f * shadowScale, shadowScale, shadowScale);
            shadow.color = new Color(.04f, .06f, .05f, .48f);

            // Контрастная бирюзовая подложка внутри открытого каменного проёма (за живым кристаллом):
            // усиливает мгновенную читаемость бирюзового Сердца на штатной камере, в том числе с врагами и башнями рядом.
            var coreShadowObject = heart.Find("Wind Garden Core Shadow");
            var coreShadow = coreShadowObject != null ? coreShadowObject.GetComponent<SpriteRenderer>() :
                CreateSpriteChild("Wind Garden Core Shadow", heart, LoadSprite("SealHeartGlow"), basinMat,
                    Vector3.zero, .52f);
            coreShadow.sharedMaterial = basinMat;
            coreShadow.sortingOrder = 0;
            coreShadow.transform.localScale = Vector3.one * (.52f / coreShadow.sprite.bounds.size.y);
            coreShadow.transform.localPosition = billboard.localPosition + billboard.localRotation * (socket + new Vector3(0f, .19f, -.07f));
            coreShadow.transform.localRotation = billboard.localRotation;
            coreShadow.color = new Color(.02f, .14f, .18f, .55f);

            var coreGlowObject = heart.Find("Wind Garden Core Glow");
            var coreGlow = coreGlowObject != null ? coreGlowObject.GetComponent<SpriteRenderer>() :
                CreateSpriteChild("Wind Garden Core Glow", heart, LoadSprite("SealHeartGlow"), basinMat,
                    Vector3.zero, .50f);
            coreGlow.sharedMaterial = basinMat;
            coreGlow.sortingOrder = 1;
            coreGlow.transform.localScale = Vector3.one * (.50f / coreGlow.sprite.bounds.size.y);
            coreGlow.transform.localPosition = billboard.localPosition + billboard.localRotation * (socket + new Vector3(0f, .19f, -.08f));
            coreGlow.transform.localRotation = billboard.localRotation;
            coreGlow.color = new Color(.12f, 1f, .96f, .92f);

            var ringPose = billboard.Find("Rune Ring Pose");
            foreach (var legacy in new[]
                     {
                         heart.Find("Sanctuary Stairs"),
                         billboard.Find("Dais"),
                         ringPose.Find("Rune Ring"),
                         ringPose.Find("Rune Ring Front")
                     })
            {
                legacy.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(legacy.gameObject);
            }

            PlaceHeartLayer(billboard.Find("Crystal Pose"), socket + new Vector3(0f, .19f, -.14f), new Vector3(.60f, .43f, .43f));
            PlaceHeartLayer(ringPose, socket + new Vector3(0f, .16f, -.20f), new Vector3(.40f, .25f, .40f));
            var idleGlow = billboard.Find("Idle Glow").GetComponent<SpriteRenderer>();
            PlaceHeartLayer(idleGlow.transform, socket + new Vector3(0f, .13f, -.08f),
                Vector3.one * (.58f / idleGlow.sprite.bounds.size.y));
            PlaceHeartLayer(billboard.Find("Shock Ring Pose"), socket + new Vector3(0f, .19f, -.23f), Vector3.one * .66f);
            PlaceHeartLayer(billboard.Find("Void Wisps Pose"), socket + new Vector3(0f, .04f, -.23f), Vector3.one * .66f);
        }

        private static void PlaceHeartLayer(Transform layer, Vector3 position, Vector3 scale)
        {
            layer.localPosition = position;
            layer.localScale = scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(layer);
        }

        private static void CreateBattleBackdrop(Transform parent, Quaternion camRot)
        {
            var camForward = camRot * Vector3.forward;
            var camUp = camRot * Vector3.up;
            var backdrop = Child("Sanctuary Backdrop", parent);
            var quadMesh = LoadMesh("SanctuaryBackdropQuad");
            CreateBackdropPlane("Backdrop Sky", backdrop, quadMesh, LoadMat("MAT_Battle_BackdropSky"),
                CameraLookTarget + camForward * 38f + camUp * 0.25f, camRot, new Vector3(26.5f, 14.2f, 1f));
            CreateBackdropPlane("Backdrop Clouds Mid", backdrop, quadMesh, LoadMat("MAT_Battle_BackdropClouds"),
                CameraLookTarget + camForward * 32f + camUp * 0.10f, camRot, new Vector3(26.5f, 13.8f, 1f));
            CreateBackdropPlane("Backdrop Mist Near", backdrop, quadMesh, LoadMat("MAT_Battle_BackdropMist"),
                CameraLookTarget + camForward * 26f - camUp * 0.95f, camRot, new Vector3(26.5f, 13.5f, 1f));
        }

        internal static void SaveBridgeEnvironment(BattleScenarioConfig config, Camera camera)
        {
            EnsureBattlefieldAssetsExist();
            var simulation = config.CreateSimulation();
            ConfigureBattlefieldTexture("BridgeIslandGrass", TextureWrapMode.Clamp, 1024, false);
            var grass = EnsureUnlitMaterial("MAT_Bridge_IslandGrass", LoadTex("BridgeIslandGrass"),
                transparent: false, renderQueue: (int)RenderQueue.Geometry);
            SaveMeshAsset(BridgeRouteMeshName, CreateRoundedRouteMesh(BridgeRouteMeshName, simulation.Path.Points));
            var route = LoadMesh(BridgeRouteMeshName);
            var root = new GameObject("Bridge Between Islands Environment");
            try
            {
                var camRot = camera.transform.rotation;
                CreateBattleBackdrop(root.transform, camRot);
                CreateBridgeIsland("Gate Island", root.transform, new Vector3(-4.25f, 0f, -.55f), .61f, 0f, grass);
                CreateBridgeIsland("Heart Island", root.transform, new Vector3(4.25f, 0f, .55f), .67f, 180f, grass);
                CreateStaticMesh("Route", root.transform, route,
                    LoadMat("MAT_Battle_RoadFlagstone"), receiveShadows: false);

                var deck = Child("Bridge", root.transform);
                var cliff = LoadMat("MAT_Battle_IslandCliff");
                TerraceBlock("Deck", deck, cliff, new Vector3(0, RoadSurfaceY - .16f, 0), new Vector3(3.96f, .30f, 1.26f));
                foreach (var side in new[] { -.65f, .65f })
                {
                    var sideName = side < 0f ? "South" : "North";
                    TerraceBlock($"{sideName} Parapet", deck, cliff, new Vector3(0, .08f, side), new Vector3(3.94f, .13f, .11f));
                    var posts = new[] { -1.9f, -.98f, .98f, 1.9f };
                    for (var i = 0; i < posts.Length; i++)
                        TerraceBlock($"{sideName} Post {i + 1}", deck, cliff, new Vector3(posts[i], .02f, side), new Vector3(.14f, .33f, .14f));
                }

                var shrine = LoadShrineMaterial();
                var lantern = LoadSprite("PropStoneLantern");
                PlaceDecorSprite("West Lantern", root.transform, lantern, shrine,
                    new Vector3(-2.2f, BuildCellOverlay.IslandSurfaceY, -.45f), camRot, .47f, false);
                PlaceDecorSprite("East Lantern", root.transform, lantern, shrine,
                    new Vector3(2.2f, BuildCellOverlay.IslandSurfaceY, .48f), camRot, .47f, false);
                var sakura = LoadSprite("PropSakuraBranch");
                PlaceDecorSprite("Gate Sakura", root.transform, sakura, shrine,
                    new Vector3(-6.48f, BuildCellOverlay.IslandSurfaceY, 1.48f), camRot, 1.35f, false);
                PlaceDecorSprite("Heart Sakura", root.transform, sakura, shrine,
                    new Vector3(6.52f, BuildCellOverlay.IslandSurfaceY, -.65f), camRot, 1.35f, true);
                AddBridgeAltar(CreateRouteLandmarks(simulation, root.transform, camRot,
                    spawnBillboardPosition: new Vector3(0f, RoadSurfaceY, 0f)));
                if (PrefabUtility.SaveAsPrefabAsset(root, BridgePrefabPath) == null)
                    throw new InvalidOperationException("Failed to save bridge environment.");
                EditorUtility.SetDirty(route);
                AssetDatabase.SaveAssetIfDirty(route);
                AssetDatabase.SaveAssetIfDirty(grass);
                EnemyModelBuilder.NormalizeSerializedWhitespace(AssetDatabase.GetAssetPath(grass));
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static Material EnsureObservatoryRift()
        {
            var path = BattlefieldMaterialsFolder + "MAT_Observatory_Rift.mat";
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Game/Art/Shaders/ObservatoryRift.shader");
            if (shader == null) throw new InvalidOperationException("Missing ObservatoryRift shader.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.renderQueue = (int)RenderQueue.Transparent - 4;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void DressPaintedGate(SpawnPortalView gate, Material rift)
        {
            var billboard = gate.BillboardTransform;
            // Днём используем те же рисованные опоры, но оставляем штатные дымку и порядок слоёв.
            bool daylight = rift == null;
            billboard.localScale = new Vector3(daylight ? 1.43f : 1.64f, 1f, 1f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(billboard);
            // Обе стойки и подвесы перед завесой. Торцевая стойка перекрывает Тень, дальняя остаётся за ней.
            // Pivot проёма на оси пути. Ширина учитывает масштаб родителя силуэта Тени.
            foreach (var (layer, spriteName, pivot, width, height, depth) in new[]
                     {
                         ("Torii Back", "ObservatoryToriiBack", new Vector2(.500f, .263f), 1.57f, 3.18f, daylight ? -.02f : -.16f),
                         ("Torii Front", "ObservatoryToriiFront", new Vector2(.381f, .333f), 1.27f, 2.65f, -.82f),
                         ("Portal Veil", "ObservatoryVeil", new Vector2(.497f, .210f), .49f, 1.745f, -.12f)
                     })
            {
                if (!daylight) ConfigureBattlefieldSprite(spriteName, pivot, 512, layer != "Portal Veil", mipBias: -.65f);
                var renderer = billboard.Find(layer).GetComponent<SpriteRenderer>();
                renderer.sprite = LoadSprite(spriteName);
                renderer.transform.localPosition = new Vector3(0f, 0f, depth);
                var size = renderer.sprite.bounds.size;
                renderer.transform.localScale = new Vector3(width / size.x, height / size.y, 1f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer.transform);
            }
            // Тёмная глубина за живой завесой не даёт светлой кладке просвечивать в фазе покоя.
            var veil = billboard.Find("Portal Veil").GetComponent<SpriteRenderer>();
            var veilMaterial = LoadMat("MAT_Battle_PortalVeil");
            SpriteRenderer GateLight(string name, Transform parent, Sprite sprite, Material material,
                Vector3 position, float height)
            {
                var existing = parent.Find(name);
                if (existing == null) return CreateSpriteChild(name, parent, sprite, material, position, height);
                var light = existing.GetComponent<SpriteRenderer>();
                light.sprite = sprite;
                light.sharedMaterial = material;
                existing.localPosition = position;
                existing.localScale = Vector3.one * (height / sprite.bounds.size.y);
                return light;
            }
            var depthLayer = GateLight("Rift Depth", billboard, veil.sprite, veilMaterial,
                new Vector3(0f, 0f, -.10f), veil.sprite.bounds.size.y);
            depthLayer.transform.localScale = veil.transform.localScale;
            depthLayer.color = new Color(.78f, .87f, 1f, 1f);
            var threshold = gate.transform.Find("Spawn Threshold");
            // Повернуть порог по линии центров опор, не смещая точку появления врагов.
            threshold.localScale = new Vector3(2.30f, 1.49f, 1f);
            threshold.localPosition = new Vector3(-.305f, RoadSurfaceY + .012f, -.10f);
            threshold.localRotation = Quaternion.Euler(0f, -13f, 0f) * Quaternion.Euler(90f, 0f, 0f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(threshold);
            var glow = LoadSprite("SealHeartGlow");
            var material = LoadMat("MAT_Battle_WaterfallBasin");
            var shadow = GateLight("Torii Contact", gate.transform, glow, material,
                new Vector3(-.08f, RoadSurfaceY + .002f, -.03f), 2.22f);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadow.transform.localScale = Vector3.Scale(shadow.transform.localScale, new Vector3(.66f, 1f, 1f));
            shadow.color = new Color(.10f, .04f, .16f, .55f);
            // Только живая завеса получает разряды. Фон и искра используют прежний материал.
            if (!daylight) veil.sharedMaterial = rift;
            PrefabUtility.RecordPrefabInstancePropertyModifications(veil);
            // Отсвет порога остаётся на земле за стойками, а нижняя искра видна сквозь завесу.
            var spill = GateLight("Rift Threshold Light", billboard, glow, material,
                new Vector3(-.03f, -.048f, -.08f), .96f);
            spill.transform.localScale = Vector3.Scale(spill.transform.localScale, new Vector3(.73f, .69f, 1f));
            spill.color = new Color(.61f, .14f, 1f, .68f);
            var spark = GateLight("Rift Spark", billboard, glow, veilMaterial,
                new Vector3(.009f, .023f, -.14f), .255f);
            spark.transform.localScale = Vector3.Scale(spark.transform.localScale, new Vector3(.61f, 1f, 1f));
            spark.color = new Color(1f, .72f, 1f, 1f);
            foreach (var (name, x, y, depth) in new[]
                     {
                         ("West Lamp Light", -.328f, 1.04f, -.22f),
                         ("East Lamp Light", .258f, .442f, -.88f)
                     })
            {
                var lamp = GateLight(name, billboard, glow, material, new Vector3(x, y, depth), .82f);
                lamp.transform.localScale = Vector3.Scale(lamp.transform.localScale, new Vector3(.65f, 1f, 1f));
                lamp.color = new Color(1f, .55f, .08f, .47f);
                var flame = GateLight(name + " Core", billboard, glow, material, new Vector3(x, y, depth), .26f);
                flame.transform.localScale = Vector3.Scale(flame.transform.localScale, new Vector3(.56f, 1f, 1f));
                flame.color = new Color(1f, 1f, .77f, 1f);
            }
        }

        // Область звезды и левый край остаются плоскими. Для правой нижней четверти
        // совмещаем золотую кайму исходника с контуром площадки около (2, -1).
        private static Mesh CreateObservatoryInlay()
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var indices = new List<int>();

            int Vertex(Vector2 position, Vector2 texcoord)
            {
                vertices.Add(position);
                uv.Add(texcoord);
                return vertices.Count - 1;
            }

            void Quad(int a, int b, int c, int d)
            {
                indices.Add(a); indices.Add(b); indices.Add(c);
                indices.Add(a); indices.Add(c); indices.Add(d);
            }

            // Продольные полосы до левой и правой крайних плит.
            foreach (var (x, u) in new[] { (-2.16f, 0f), (-1.535f, .18f), (-.25f, .40f), (.67f, .60f) })
            {
                int i = vertices.Count;
                Vertex(new Vector2(x, -1.29f), new Vector2(u, 0f));
                Vertex(new Vector2(x, 1.29f), new Vector2(u, 1f));
                if (i > 0) Quad(i - 2, i - 1, i + 1, i);
            }

            var center = new Vector2(.67f, 0f);
            var origin = new Vector2(.6f, .5f);
            int topLeft = vertices.Count - 1;
            int pivot = Vertex(center, origin);
            int topRight = Vertex(new Vector2(2.51f, 1.29f), new Vector2(1f, 1f));
            int right = Vertex(new Vector2(2.51f, 0f), new Vector2(1f, .5f));
            Quad(pivot, topLeft, topRight, right);

            // Точки наружной линии камня в пикселях PNG и их положение относительно оси террасы.
            var rim = new (float u, float v, float x, float y)[]
            {
                (1950, 400.5f, 2.477f, 0f),
                (1948, 430, 2.481f, -.155f),
                (1940, 461, 2.48f, -.293f),
                (1920, 498, 2.479f, -.43f),
                (1880, 535, 2.476f, -.575f),
                (1840, 551, 2.473f, -.669f),
                (1817, 554, 2.465f, -.705f),
                (1810, 575, 2.478f, -.799f),
                (1790, 603, 2.469f, -.906f),
                (1775, 615, 2.458f, -.936f),
                (1760, 622, 2.446f, -.951f),
                (1720, 629, 2.372f, -.967f),
                (1702, 627, 2.302f, -.961f),
                (1690, 651, 2.15f, -.973f),
                (1680, 664, 2.055f, -.97f),
                (1660, 682, 1.917f, -.973f),
                (1640, 692, 1.811f, -.97f),
                (1600, 700, 1.657f, -.97f),
                (1178.4f, 700, .67f, -.97f)
            };

            // От центра до первого кольца сохраняем пропорции орбит. Промежуток до
            // второго кольца растягивает камень, а наружная полоса сохраняет ширину каймы.
            const float inside = .765f, border = .942f, outside = 1.025f;
            int previous = -1;
            foreach (var point in rim)
            {
                var offset = new Vector2(point.u / 1964f, 1f - point.v / 801f) - origin;
                var original = Vector2.Scale(offset, new Vector2(4.6f, 2.58f));
                var end = new Vector2(point.x, point.y) - center;
                int current = Vertex(center + original * inside, origin + offset * inside);
                Vertex(center + end * border, origin + offset * border);
                Vertex(center + end * outside, origin + offset * outside);
                if (previous >= 0)
                {
                    indices.Add(pivot); indices.Add(previous); indices.Add(current);
                    Quad(previous, previous + 1, current + 1, current);
                    Quad(previous + 1, previous + 2, current + 2, current + 1);
                }
                previous = current;
            }

            var mesh = new Mesh { name = "ObservatoryInlay" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        internal static void SaveObservatoryEnvironment(BattleScenarioConfig config, Camera camera)
        {
            EnsureBattlefieldAssetsExist();
            var simulation = config.CreateSimulation();
            SaveMeshAsset("ObservatoryRoute", CreateRoundedRouteMesh("ObservatoryRoute", simulation.Path.Points));
            var route = LoadMesh("ObservatoryRoute");
            SaveMeshAsset("ObservatoryInlay", CreateObservatoryInlay());
            var terrace = LoadMesh("ObservatoryInlay");
            ConfigureBattlefieldTexture("ObservatorySky", TextureWrapMode.Clamp, 1024, false);
            ConfigureBattlefieldTexture("ObservatoryIsland", TextureWrapMode.Clamp, 2048, true);
            ConfigureBattlefieldTexture("ObservatoryInlay", TextureWrapMode.Clamp, 1024, true);
            var sky = EnsureUnlitMaterial("MAT_Observatory_Sky", LoadTex("ObservatorySky"), false, (int)RenderQueue.Geometry);
            var island = EnsureUnlitMaterial("MAT_Observatory_Island", LoadTex("ObservatoryIsland"), true, 2950);
            var inlay = EnsureUnlitMaterial("MAT_Observatory_Inlay", LoadTex("ObservatoryInlay"), true, 2960);
            var road = EnsureUnlitMaterial("MAT_Observatory_Road", LoadTex("BattleRoadFlagstone"), true, 2970);
            road.SetColor("_BaseColor", new Color(1.17f, 1.16f, 1.29f));
            sky.SetColor("_BaseColor", new Color(.86f, .89f, .96f));
            var root = new GameObject("Observatory Environment");
            try
            {
                var rotation = camera.transform.rotation;
                var quad = LoadMesh("SanctuaryBackdropQuad");
                // Статичные планы за игровым полем. Размер острова задан в единицах мира и не зависит от aspect.
                CreateBackdropPlane("Twilight Sky", root.transform, quad, sky,
                    CameraLookTarget + camera.transform.forward * 38f - camera.transform.up * 1.6f,
                    rotation, new Vector3(27f, 16.8f, 1f));
                CreateBackdropPlane("Observatory Island", root.transform, quad, island,
                    CameraLookTarget + rotation * new Vector3(0f, -.50f, 12f), rotation, new Vector3(17.48f, 9.81f, 1f));

                // Покрытие остаётся между плоскостью травы и подсветкой клеток.
                CreateBackdropPlane("Star Terrace", root.transform, terrace, inlay,
                    new Vector3(0f, BuildCellOverlay.IslandSurfaceY + .001f, -.5f),
                    Quaternion.Euler(90f, 0f, 0f), Vector3.one);
                CreateStaticMesh("Route", root.transform, route, road, false);

                var heart = CreateRouteLandmarks(simulation, root.transform, rotation,
                    spawnBillboardPosition: new Vector3(0f, RoadSurfaceY, 0f));
                var rift = EnsureObservatoryRift();
                DressPaintedGate(root.GetComponentInChildren<SpawnPortalView>(), rift);
                AddObservatoryArmillary(heart);
                if (PrefabUtility.SaveAsPrefabAsset(root, ObservatoryPrefabPath) == null)
                    throw new InvalidOperationException("Failed to save Observatory environment.");
                EnemyModelBuilder.NormalizeSerializedWhitespace(ObservatoryPrefabPath);
                AssetDatabase.SaveAssetIfDirty(route);
                AssetDatabase.SaveAssetIfDirty(terrace);
                foreach (var material in new[] { sky, island, inlay, road, rift })
                {
                    AssetDatabase.SaveAssetIfDirty(material);
                    EnemyModelBuilder.NormalizeSerializedWhitespace(AssetDatabase.GetAssetPath(material));
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        internal static void SaveWindGardenEnvironment(BattleScenarioConfig config, Camera camera)
        {
            EnsureBattlefieldAssetsExist();
            var simulation = config.CreateSimulation();
            SaveMeshAsset("WindGardenRoute", CreateRoundedRouteMesh("WindGardenRoute", simulation.Path.Points));
            var root = new GameObject("Wind Garden Environment");
            try
            {
                var rotation = camera.transform.rotation;
                CreateBattleBackdrop(root.transform, rotation);
                var island = Child("Garden Island", root.transform);
                // Общий transform сохраняет UV-переход травы в скалу на компактном контуре сада.
                island.localPosition = new Vector3(.2f, 0f, .48f);
                island.localScale = new Vector3(.92f, 1f, .76f);
                CreateStaticMesh("Plateau", island, LoadMesh("SanctuaryIslandTop"), LoadMat("MAT_Bridge_IslandGrass"), false);
                CreateStaticMesh("Cliff", island, LoadMesh("SanctuaryIslandCliff"), LoadMat("MAT_Battle_IslandCliff"), false);
                CreateStaticMesh("Route", root.transform, LoadMesh("WindGardenRoute"), LoadMat("MAT_Battle_RoadFlagstone"), false);

                var plantings = Child("Wind Garden Beds", root.transform);
                var shrine = LoadShrineMaterial();
                foreach (var (name, sprite, x, z, height, flip) in new[]
                         {
                             ("West Sakura", "PropSakuraBranch", -4.85f, 1.75f, 1.45f, false),
                             ("North Bonsai", "PropBonsaiShrub", -2.6f, 2.85f, .84f, false),
                             ("North Moss", "PropMossRocksA", -1.9f, 3.03f, .61f, false),
                             ("North Fern", "PropFernTuft", -1.36f, 3.28f, .58f, true),
                             ("West Inkstone", "PropRiverBoulders", -4.25f, 2.64f, .69f, false),
                             ("West Fern", "PropFernTuft", -4.64f, 2.82f, .64f, true),
                             ("Garden Lantern West", "PropStoneLantern", -3.72f, 1.58f, .52f, true),
                             ("Garden Lantern East", "PropStoneLantern", -1.50f, 1.58f, .52f, false),
                             ("East Sakura", "PropSakuraBranch", 5.85f, 1.55f, 1.17f, true),
                             ("Gate Lantern", "PropStoneLantern", -5.95f, -2.25f, .62f, false),
                             ("Bend Lantern", "PropStoneLantern", 5.45f, -2.15f, .57f, true),
                             ("South Fern West", "PropFernTuft", -4.35f, -3.1f, .52f, true),
                             ("South Moss", "PropMossRocksA", -.80f, -3.25f, .58f, false),
                             ("South Fern", "PropFernTuft", .45f, -3.35f, .52f, true),
                             ("South Bonsai", "PropBonsaiShrub", 3.8f, -3.05f, .79f, true)
                         })
                    PlaceDecorSprite(name, plantings, LoadSprite(sprite), shrine,
                        new Vector3(x, BuildCellOverlay.IslandSurfaceY, z), rotation, height, flip);

                var heart = CreateRouteLandmarks(simulation, root.transform, rotation,
                    spawnBillboardPosition: new Vector3(0f, RoadSurfaceY, 0f));
                // Дорога подходит к Сердцу с востока.
                var stairs = heart.Find("Sanctuary Stairs");
                var stepsPosition = stairs.localPosition;
                stairs.localPosition = new Vector3(-stepsPosition.x, stepsPosition.y, stepsPosition.z);
                stairs.localRotation = Quaternion.AngleAxis(180f, Vector3.up) * stairs.localRotation;
                AddWindGardenMill(heart);
                if (PrefabUtility.SaveAsPrefabAsset(root, WindGardenPrefabPath) == null)
                    throw new InvalidOperationException("Failed to save Wind Garden environment.");
                var route = LoadMesh("WindGardenRoute");
                AssetDatabase.SaveAssetIfDirty(route);
                EnemyModelBuilder.NormalizeSerializedWhitespace(AssetDatabase.GetAssetPath(route));
                EnemyModelBuilder.NormalizeSerializedWhitespace(WindGardenPrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        internal static void SaveMistTerracesEnvironment(BattleScenarioConfig config, Camera camera)
        {
            EnsureBattlefieldAssetsExist();
            var simulation = config.CreateSimulation();
            const string meshName = "MistTerracesRoute";
            SaveMeshAsset(meshName, CreateRoundedRouteMesh(meshName, simulation.Path.Points));
            var route = LoadMesh(meshName);
            var root = new GameObject("Mist Terraces Environment");
            try
            {
                var rotation = camera.transform.rotation;
                CreateBattleBackdrop(root.transform, rotation);
                var island = Child("Terrace Island", root.transform);
                island.localPosition = new Vector3(.15f, 0f, .22f);
                island.localScale = new Vector3(.98f, 1f, .83f);
                CreateStaticMesh("Plateau", island, LoadMesh("SanctuaryIslandTop"), LoadMat("MAT_Bridge_IslandGrass"), false);
                var rock = LoadMat("MAT_Battle_IslandCliff");
                CreateStaticMesh("Cliff", island, LoadMesh("SanctuaryIslandCliff"), rock, false);
                CreateStaticMesh("Route", root.transform, route, LoadMat("MAT_Battle_RoadFlagstone"), false);

                var waterfalls = Child("Terrace Waterfalls", root.transform);
                var waterfall = LoadMat("MAT_Battle_WaterfallBasin");
                var towardCamera = rotation * Vector3.back;
                PlaceWaterfallBasin("West Spillway", waterfalls, LoadSprite("WaterfallBasinLeft"), waterfall,
                    new Vector3(-5.4f, -.21f, -3.82f) + towardCamera * 1.05f, rotation, 2.64f);
                PlaceWaterfallBasin("East Spillway", waterfalls, LoadSprite("WaterfallBasinRight"), waterfall,
                    new Vector3(3.75f, -.27f, -4.01f) + towardCamera * 1.02f, rotation, 2.58f);

                var shrine = LoadShrineMaterial();
                var garden = Child("Terrace Plantings", root.transform);
                foreach (var (name, sprite, x, z, height, flip) in new[]
                         {
                             ("West Sakura", "PropSakuraBranch", -5.15f, 2.40f, 1.48f, false),
                             ("Gate Lantern", "PropStoneLantern", -5.95f, -2.22f, .57f, false),
                             ("West Moss", "PropMossRocksA", -3.32f, 2.86f, .60f, false),
                             ("West Fern", "PropFernTuft", -4.18f, -3.21f, .60f, true),
                             ("North Rocks", "PropMossRocksA", -.58f, 2.85f, .52f, false),
                             ("North Lantern", "PropStoneLantern", .03f, 2.37f, .55f, false),
                             ("North Pine", "PropBonsaiShrub", .57f, 3.08f, .96f, true),
                             ("South Boulders", "PropRiverBoulders", -.75f, -2.88f, .65f, true),
                             ("South Fern", "PropFernTuft", .55f, -2.8f, .62f, false),
                             ("Heart Sakura", "PropSakuraBranch", 2.46f, 3.35f, 1.18f, true),
                             ("East Lantern", "PropStoneLantern", 5.84f, -1.73f, .58f, true),
                             ("East Bonsai", "PropBonsaiShrub", 6.05f, 2.53f, .82f, true),
                             ("East Fern", "PropFernTuft", 4.42f, -2.75f, .52f, false)
                         })
                    PlaceDecorSprite(name, garden, LoadSprite(sprite), shrine,
                        new Vector3(x, BuildCellOverlay.IslandSurfaceY, z), rotation, height, flip);

                var heart = CreateRouteLandmarks(simulation, root.transform, rotation,
                    spawnBillboardPosition: new Vector3(0f, RoadSurfaceY, 0f));
                var stairs = heart.Find("Sanctuary Stairs");
                var stepsPosition = stairs.localPosition;
                stairs.localPosition = new Vector3(-stepsPosition.x, stepsPosition.y, stepsPosition.z);
                stairs.localRotation = Quaternion.AngleAxis(180f, Vector3.up) * stairs.localRotation;

                if (PrefabUtility.SaveAsPrefabAsset(root, MistTerracesPrefabPath) == null)
                    throw new InvalidOperationException("Failed to save Mist Terraces environment.");
                AssetDatabase.SaveAssetIfDirty(route);
                EnemyModelBuilder.NormalizeSerializedWhitespace(AssetDatabase.GetAssetPath(route));
                EnemyModelBuilder.NormalizeSerializedWhitespace(MistTerracesPrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        internal static void SaveMoonlitRuinsEnvironment(BattleScenarioConfig config, Camera camera)
        {
            EnsureBattlefieldAssetsExist();
            var simulation = config.CreateSimulation();
            const string meshName = "MoonlitRuinsRoute";
            SaveMeshAsset(meshName, CreateRoundedRouteMesh(meshName, simulation.Path.Points));
            var route = LoadMesh(meshName);
            var root = new GameObject("Moonlit Ruins Environment");
            try
            {
                var rotation = camera.transform.rotation;
                CreateBattleBackdrop(root.transform, rotation);
                var backdrop = root.transform.Find("Sanctuary Backdrop");
                TintMoonlitBackdrop(backdrop, "Backdrop Sky", "Sky", new Color(.40f, .51f, .79f));
                TintMoonlitBackdrop(backdrop, "Backdrop Clouds Mid", "Clouds", new Color(.60f, .70f, .92f));
                TintMoonlitBackdrop(backdrop, "Backdrop Mist Near", "Mist", new Color(.51f, .65f, .90f));
                var moonPosition = CameraLookTarget + rotation * new Vector3(1.70f, 3.55f, 35f);
                CreateBackdropPlane("Moon", backdrop, LoadMesh("SanctuaryBackdropQuad"), EnsureMoonlitMoon(),
                    moonPosition, rotation, new Vector3(3.35f, 3.35f, 1f));

                var island = Child("Ruined Sanctuary Island", root.transform);
                island.localPosition = new Vector3(.1f, 0f, .15f);
                island.localScale = new Vector3(.98f, 1f, .89f);
                var plateau = MoonlitMaterial("Plateau", LoadMat("MAT_Bridge_IslandGrass"), new Color(.56f, .68f, .81f));
                var cliff = MoonlitMaterial("Cliff", LoadMat("MAT_Battle_IslandCliff"), new Color(.57f, .67f, .86f));
                var flagstone = MoonlitMaterial("Flagstone", LoadMat("MAT_Battle_RoadFlagstone"), new Color(.67f, .80f, 1f));
                CreateStaticMesh("Plateau", island, LoadMesh("SanctuaryIslandTop"), plateau, false);
                CreateStaticMesh("Cliff", island, LoadMesh("SanctuaryIslandCliff"), cliff, false);
                CreateStaticMesh("Route", root.transform, route, flagstone, false);

                var stone = MoonlitMaterial("Masonry", cliff, new Color(.68f, .75f, .88f),
                    new Rect(.14f, .14f, .26f, .32f));
                var ruins = Child("Collapsed Sanctuary Walls", root.transform);
                foreach (var (name, x, z, width, height, depth, yaw, tilt) in new[]
                         {
                             ("West Pier Footing", -4.74f, 1.87f, .72f, .19f, .81f, -8f, 0f),
                             ("North Pier Footing", -4.66f, 3.28f, .77f, .16f, .80f, 5f, 0f),
                             ("West Pier", -4.74f, 1.87f, .49f, 1.23f, .55f, -8f, -7f),
                             ("North Pier", -4.66f, 3.28f, .56f, 1.52f, .57f, 5f, 2f),
                             ("Fallen Lintel", -4.61f, 2.67f, .42f, .26f, 1.66f, 10f, -9f),
                             ("Broken Apse", -2.18f, 3.42f, 1.49f, .52f, .44f, 6f, 0f),
                             ("Apse Coping", -2.21f, 3.42f, .72f, .18f, .49f, 2f, -13f),
                             ("North Altar", -.25f, 3.38f, 1.13f, .66f, .61f, -4f, 4f),
                             ("Separated Masonry", .60f, 3.53f, .53f, .27f, .41f, 22f, -8f),
                             ("East Pier Base", 5.86f, 2.65f, .79f, .21f, .76f, 6f, 0f),
                             ("East Pier", 5.88f, 2.64f, .48f, 1.22f, .45f, 8f, 9f),
                             ("South Wall", -1.02f, -3.60f, 1.58f, .37f, .47f, 4f, 0f),
                             ("South Rubble", .29f, -3.72f, .59f, .25f, .39f, -23f, -9f)
                         })
                {
                    TerraceBlock(name, ruins, stone, new Vector3(x, BuildCellOverlay.IslandSurfaceY + height * .5f, z),
                        new Vector3(width, height, depth));
                    ruins.Find(name).localRotation = Quaternion.Euler(0f, yaw, tilt);
                }

                var shrine = LoadShrineMaterial();
                PlaceDecorSprite("Broken West Footing", ruins, LoadSprite("PropRiverBoulders"), shrine,
                    new Vector3(-5.43f, BuildCellOverlay.IslandSurfaceY, 1.55f), rotation, .38f, false);
                PlaceDecorSprite("Fallen Apse Stones", ruins, LoadSprite("PropRiverBoulders"), shrine,
                    new Vector3(-1.32f, BuildCellOverlay.IslandSurfaceY, 3.12f), rotation, .43f, true);
                PlaceDecorSprite("Heart Lantern", ruins, LoadSprite("PropStoneLantern"), shrine,
                    new Vector3(5.85f, BuildCellOverlay.IslandSurfaceY, 1.90f), rotation, .53f, false);

                var heart = CreateRouteLandmarks(simulation, root.transform, rotation,
                    spawnBillboardPosition: new Vector3(0f, RoadSurfaceY, 0f));
                var stairs = heart.Find("Sanctuary Stairs");
                var stepsPosition = stairs.localPosition;
                stairs.localPosition = new Vector3(-stepsPosition.x, stepsPosition.y, stepsPosition.z);
                stairs.localRotation = Quaternion.AngleAxis(180f, Vector3.up) * stairs.localRotation;

                if (PrefabUtility.SaveAsPrefabAsset(root, MoonlitRuinsPrefabPath) == null)
                    throw new InvalidOperationException("Failed to save Moonlit Ruins environment.");
                AssetDatabase.SaveAssetIfDirty(route);
                EnemyModelBuilder.NormalizeSerializedWhitespace(AssetDatabase.GetAssetPath(route));
                EnemyModelBuilder.NormalizeSerializedWhitespace(MoonlitRuinsPrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        internal static void SaveStormPassEnvironment(BattleScenarioConfig config, Camera camera)
        {
            EnsureBattlefieldAssetsExist();
            var simulation = config.CreateSimulation();
            const string routeName = "StormPassRoute";
            const string plateauName = "StormPassPlateau";
            const string cliffName = "StormPassCliff";
            var rim = new[]
            {
                new Vector2(6.65f, .35f), new Vector2(6.15f, 1.65f), new Vector2(4.65f, 2.50f),
                new Vector2(2.50f, 2.18f), new Vector2(.48f, 2.55f), new Vector2(-1.90f, 2.35f),
                new Vector2(-3.55f, 2.72f), new Vector2(-5.65f, 1.85f), new Vector2(-6.95f, .75f),
                new Vector2(-7.20f, -1.32f), new Vector2(-6.35f, -2.35f), new Vector2(-4.42f, -2.47f),
                new Vector2(-2.33f, -1.95f), new Vector2(-.65f, -2.95f), new Vector2(1.63f, -3.48f),
                new Vector2(3.72f, -3.15f), new Vector2(5.52f, -2.60f), new Vector2(6.45f, -1.38f)
            };
            SaveMeshAsset(routeName, CreateRoundedRouteMesh(routeName, simulation.Path.Points));
            var plateauMesh = CreateIslandTopMesh(rim);
            plateauMesh.name = plateauName;
            SaveMeshAsset(plateauName, plateauMesh);
            var cliffMesh = CreateIslandCliffMesh(rim);
            cliffMesh.name = cliffName;
            SaveMeshAsset(cliffName, cliffMesh);

            var root = new GameObject("Storm Pass Environment");
            try
            {
                var rotation = camera.transform.rotation;
                CreateBattleBackdrop(root.transform, rotation);
                var backdrop = root.transform.Find("Sanctuary Backdrop");
                TintBackdrop("Backdrop Sky", "Sky", new Color(.37f, .53f, .63f));
                TintBackdrop("Backdrop Clouds Mid", "Clouds", new Color(.51f, .65f, .72f));
                TintBackdrop("Backdrop Mist Near", "Mist", new Color(.54f, .72f, .76f));

                var plateau = TintMaterial("MAT_StormPass_Plateau", LoadMat("MAT_Bridge_IslandGrass"), new Color(.50f, .70f, .68f));
                var cliff = TintMaterial("MAT_StormPass_Cliff", LoadMat("MAT_Battle_IslandCliff"), new Color(.50f, .65f, .72f));
                var stone = TintMaterial("MAT_StormPass_Flagstone", LoadMat("MAT_Battle_RoadFlagstone"), new Color(.78f, .90f, .96f));
                CreateStaticMesh("Plateau", root.transform, LoadMesh(plateauName), plateau, false);
                CreateStaticMesh("Cliff", root.transform, LoadMesh(cliffName), cliff, false);
                CreateStaticMesh("Route", root.transform, LoadMesh(routeName), stone, false);

                var ridge = Child("Wind-cut Ridge", root.transform);
                var boulders = LoadSprite("PropRiverBoulders");
                var lantern = LoadSprite("PropStoneLantern");
                var props = LoadShrineMaterial();
                foreach (var (name, x, z, height, flip) in new[]
                         {
                             ("West Ridge", -5.2f, 1.42f, .96f, false),
                             ("North Shoulder", -3.83f, 1.76f, .79f, true),
                             ("Central Ridge", -1.69f, 2.01f, 1.26f, false),
                             ("Central Shoulder", -.65f, 2.02f, .86f, true),
                             ("East Ridge", 2.52f, 1.46f, 1.12f, false),
                             ("East Shoulder", 3.53f, 1.42f, .70f, true),
                             ("South Spur", 1.53f, -3.05f, .58f, true)
                         })
                    PlaceDecorSprite(name, ridge, boulders, props,
                        new Vector3(x, BuildCellOverlay.IslandSurfaceY, z), rotation, height, flip);
                PlaceDecorSprite("Heart Lantern", ridge, lantern, props,
                    new Vector3(5.90f, BuildCellOverlay.IslandSurfaceY, 1.02f), rotation, .62f, false);

                CreateRouteLandmarks(simulation, root.transform, rotation,
                    spawnBillboardPosition: new Vector3(0f, RoadSurfaceY, 0f));
                if (PrefabUtility.SaveAsPrefabAsset(root, StormPassPrefabPath) == null)
                    throw new InvalidOperationException("Failed to save Storm Pass environment.");
                EnemyModelBuilder.NormalizeSerializedWhitespace(StormPassPrefabPath);

                void TintBackdrop(string layer, string materialName, Color tint)
                {
                    var renderer = backdrop.Find(layer).GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = TintMaterial("MAT_StormPass_" + materialName, renderer.sharedMaterial, tint);
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        internal static void SaveSunkenArchiveEnvironment(BattleScenarioConfig config, Camera camera)
        {
            EnsureBattlefieldAssetsExist();
            var simulation = config.CreateSimulation();
            const string routeName = "SunkenArchiveRoute";
            const string plateauName = "SunkenArchivePlateau";
            const string cliffName = "SunkenArchiveCliff";
            var rim = new[]
            {
                new Vector2(6.76f, .20f), new Vector2(6.15f, 1.65f), new Vector2(4.67f, 3.08f),
                new Vector2(2.40f, 3.25f), new Vector2(-1.75f, 3.21f), new Vector2(-4.52f, 2.96f),
                new Vector2(-6.40f, 1.86f), new Vector2(-7.21f, -.44f), new Vector2(-6.37f, -2.80f),
                new Vector2(-4.75f, -3.72f), new Vector2(-1.60f, -3.96f), new Vector2(1.40f, -3.98f),
                new Vector2(3.95f, -3.81f), new Vector2(5.41f, -2.82f), new Vector2(6.48f, -1.49f)
            };
            SaveMeshAsset(routeName, CreateRoundedRouteMesh(routeName, simulation.Path.Points));
            var plateauMesh = CreateIslandTopMesh(rim);
            plateauMesh.name = plateauName;
            SaveMeshAsset(plateauName, plateauMesh);
            var cliffMesh = CreateIslandCliffMesh(rim);
            cliffMesh.name = cliffName;
            SaveMeshAsset(cliffName, cliffMesh);

            var root = new GameObject("Sunken Archive Environment");
            try
            {
                var rotation = camera.transform.rotation;
                CreateBattleBackdrop(root.transform, rotation);
                var plateau = TintMaterial("MAT_SunkenArchive_Plateau", LoadMat("MAT_Bridge_IslandGrass"), new Color(.65f, .77f, .69f));
                var cliff = TintMaterial("MAT_SunkenArchive_Cliff", LoadMat("MAT_Battle_IslandCliff"), new Color(.65f, .74f, .72f));
                var road = TintMaterial("MAT_SunkenArchive_Flagstone", LoadMat("MAT_Battle_RoadFlagstone"), new Color(.97f, .93f, .81f));
                var masonry = TintMaterial("MAT_SunkenArchive_Masonry", LoadMat("MAT_Battle_IslandCliff"),
                    new Color(.66f, .80f, .80f), new Rect(.14f, .18f, .26f, .27f));
                CreateStaticMesh("Plateau", root.transform, LoadMesh(plateauName), plateau, false);
                CreateStaticMesh("Cliff", root.transform, LoadMesh(cliffName), cliff, false);
                CreateStaticMesh("Route", root.transform, LoadMesh(routeName), road, false);

                var water = EnsureArchiveWater();
                var quad = LoadMesh("SanctuaryBackdropQuad");
                var horizontal = Quaternion.Euler(90f, 0f, 0f);
                var basin = TintMaterial("MAT_SunkenArchive_Basin", water, new Color(.75f, .88f, .91f),
                    new Rect(.17f, .38f, 3.8f, 3.8f));
                CreateBackdropPlane("Lower Basin", root.transform, quad, basin, new Vector3(0f, -1.28f, 0f),
                    horizontal, new Vector3(42f, 40f, 1f));

                var pools = Child("Flooded Reading Rooms", root.transform);
                AddPool("West Reading Room", -4.46f, -2.19f, 1.95f, 1.30f);
                AddPool("South Reading Room", .44f, -2.00f, 3.70f, .90f);
                AddPool("North Stacks", .18f, 2.24f, 7.24f, 1.22f);

                var shelves = Child("Stone Stacks", root.transform);
                AddStack("West Stack", -2.70f, 2.38f, 1.25f);
                AddStack("Index Stack", -.85f, 2.44f, 1.42f);
                AddStack("Map Stack", 1.05f, 2.47f, 1.15f);
                AddStack("East Stack", 2.99f, 2.34f, .83f);
                TerraceBlock("Fallen Shelf", pools, masonry, new Vector3(-4.72f, .01f, -2.22f), new Vector3(.92f, .15f, .30f));
                pools.Find("Fallen Shelf").localRotation = Quaternion.Euler(0f, -24f, 3f);

                var lantern = LoadSprite("PropStoneLantern");
                var shrine = LoadShrineMaterial();
                PlaceDecorSprite("Gallery Lantern", shelves, lantern, shrine,
                    new Vector3(1.63f, BuildCellOverlay.IslandSurfaceY, 1.39f), rotation, .50f, false);
                PlaceDecorSprite("Heart Lantern", shelves, lantern, shrine,
                    new Vector3(5.90f, BuildCellOverlay.IslandSurfaceY, .83f), rotation, .55f, true);
                var mossRocks = LoadSprite("PropMossRocksA");
                PlaceDecorSprite("West Moss Rocks", shelves, mossRocks, shrine,
                    new Vector3(-5.84f, BuildCellOverlay.IslandSurfaceY, .77f), rotation, .51f, true);
                PlaceDecorSprite("South Moss Rocks", shelves, mossRocks, shrine,
                    new Vector3(-3.92f, BuildCellOverlay.IslandSurfaceY, -3.27f), rotation, .39f, false);
                PlaceDecorSprite("East Fern", shelves, LoadSprite("PropFernTuft"), shrine,
                    new Vector3(5.18f, BuildCellOverlay.IslandSurfaceY, -1.69f), rotation, .47f, true);

                CreateRouteLandmarks(simulation, root.transform, rotation,
                    spawnBillboardPosition: new Vector3(0f, RoadSurfaceY, 0f));
                if (PrefabUtility.SaveAsPrefabAsset(root, SunkenArchivePrefabPath) == null)
                    throw new InvalidOperationException("Failed to save Sunken Archive environment.");
                EnemyModelBuilder.NormalizeSerializedWhitespace(SunkenArchivePrefabPath);

                void AddPool(string name, float x, float z, float width, float depth)
                {
                    var pool = Child(name, pools);
                    pool.localPosition = new Vector3(x, BuildCellOverlay.IslandSurfaceY, z);
                    CreateBackdropPlane(name + " Water", pool, quad, water,
                        pool.position + Vector3.up * .008f, horizontal, new Vector3(width, depth, 1f));
                    foreach (var (side, longEdge, end) in new[] { (-1f, "South", "West"), (1f, "North", "East") })
                    {
                        TerraceBlock($"{name} {longEdge} Coping", pool, masonry,
                            new Vector3(0f, .035f, side * depth * .5f), new Vector3(width + .12f, .10f, .10f));
                        TerraceBlock($"{name} {end} Coping", pool, masonry,
                            new Vector3(side * width * .5f, .035f, 0f), new Vector3(.10f, .10f, depth - .10f));
                    }
                }

                void AddStack(string name, float x, float z, float height)
                {
                    var shelf = Child(name, shelves);
                    shelf.localPosition = new Vector3(x, BuildCellOverlay.IslandSurfaceY, z);
                    foreach (var (side, label) in new[] { (-1f, "West"), (1f, "East") })
                        TerraceBlock($"{name} {label} Pier", shelf, masonry,
                            new Vector3(.60f * side, height * .5f, 0f), new Vector3(.23f, height, .49f));
                    for (var level = 0; level < 3; level++)
                        TerraceBlock($"{name} Shelf {level + 1}", shelf, masonry, new Vector3(0f, height * (.23f + .31f * level), 0f),
                            new Vector3(level == 2 ? 1.51f : 1.33f, .11f, level == 2 ? .56f : .45f));
                    TerraceBlock(name + " Stone Folio", shelf, masonry,
                        new Vector3(-.26f, height * .39f, -.04f), new Vector3(.19f, height * .23f, .28f));
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        internal static void SaveCrimsonGateEnvironment(BattleScenarioConfig config, Camera camera)
        {
            EnsureBattlefieldAssetsExist();
            var simulation = config.CreateSimulation();
            const string routeName = "CrimsonGateRoute";
            const string plateauName = "CrimsonGatePlateau";
            const string cliffName = "CrimsonGateCliff";
            const string spurName = "CrimsonGateSpur";
            var rim = new[]
            {
                new Vector2(6.78f, -.64f), new Vector2(6.55f, .98f), new Vector2(5.42f, 2.67f),
                new Vector2(3.50f, 3.40f), new Vector2(.42f, 3.69f), new Vector2(-2.44f, 3.49f),
                new Vector2(-5.34f, 3.26f), new Vector2(-6.60f, 2.74f), new Vector2(-7.12f, .55f),
                new Vector2(-7.16f, -1.72f), new Vector2(-6.14f, -2.97f), new Vector2(-4.37f, -3.48f),
                new Vector2(-1.06f, -3.15f), new Vector2(1.76f, -3.28f), new Vector2(4.44f, -3.57f),
                new Vector2(5.68f, -2.94f), new Vector2(6.49f, -2.08f)
            };
            SaveMeshAsset(routeName, CreateRoundedRouteMesh(routeName, simulation.Path.Points));
            var plateauMesh = CreateIslandTopMesh(rim);
            plateauMesh.name = plateauName;
            SaveMeshAsset(plateauName, plateauMesh);
            var cliffMesh = CreateIslandCliffMesh(rim);
            cliffMesh.name = cliffName;
            SaveMeshAsset(cliffName, cliffMesh);
            SaveMeshAsset(spurName, CreateCrimsonSpur(spurName));
            foreach (var name in new[] { routeName, plateauName, cliffName, spurName })
            {
                var mesh = LoadMesh(name);
                AssetDatabase.SaveAssetIfDirty(mesh);
                EnemyModelBuilder.NormalizeSerializedWhitespace(AssetDatabase.GetAssetPath(mesh));
            }

            var root = new GameObject("Crimson Gate Environment");
            try
            {
                var rotation = camera.transform.rotation;
                CreateBattleBackdrop(root.transform, rotation);
                var backdrop = root.transform.Find("Sanctuary Backdrop");
                TintLayer("Backdrop Sky", "Sky", new Color(.73f, .57f, .65f));
                TintLayer("Backdrop Clouds Mid", "Clouds", new Color(.92f, .69f, .64f));
                TintLayer("Backdrop Mist Near", "Mist", new Color(.96f, .64f, .53f));

                var stoneSource = LoadMat("MAT_Battle_IslandCliff");
                var plateau = TintMaterial("MAT_CrimsonGate_Plateau", LoadMat("MAT_Bridge_IslandGrass"),
                    new Color(1f, .79f, .68f));
                var cliff = TintMaterial("MAT_CrimsonGate_Cliff", stoneSource, new Color(.99f, .38f, .32f));
                var road = TintMaterial("MAT_CrimsonGate_Flagstone", LoadMat("MAT_Battle_RoadFlagstone"),
                    new Color(1f, .91f, .77f));
                var masonry = TintMaterial("MAT_CrimsonGate_Masonry", stoneSource, new Color(.67f, .52f, .54f),
                    new Rect(.14f, .18f, .26f, .27f));
                CreateStaticMesh("Plateau", root.transform, LoadMesh(plateauName), plateau, false);
                CreateStaticMesh("Cliff", root.transform, LoadMesh(cliffName), cliff, false);
                CreateStaticMesh("Route", root.transform, LoadMesh(routeName), road, false);

                var ridge = Child("Red escarpment", root.transform);
                var spur = LoadMesh(spurName);
                foreach (var (name, x, z, width, height, depth, yaw) in new[]
                         {
                             ("West Split", -5.73f, 2.50f, 1.24f, 2.07f, .86f, -14f),
                             ("West Shoulder", -4.78f, 2.70f, .87f, 1.24f, .69f, 32f),
                             ("North Tower", -2.72f, 2.96f, 1.39f, 1.77f, .74f, -28f),
                             ("North Shelf", -1.43f, 3.10f, .96f, 1.29f, .74f, 22f),
                             ("East Split", 2.71f, 2.77f, 1.16f, 1.65f, .72f, 14f),
                             ("East Shoulder", 3.73f, 2.54f, .98f, 1.20f, .80f, -30f),
                             ("South Spur", .47f, -2.64f, 1.50f, .49f, .60f, 40f)
                         })
                {
                    var rock = CreateStaticMesh(name, ridge, spur, cliff, false).transform;
                    rock.localPosition = new Vector3(x, BuildCellOverlay.IslandSurfaceY, z);
                    rock.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    rock.localScale = new Vector3(width, height, depth);
                }

                var wall = Child("Fortress parapet", root.transform);
                foreach (var (x, z, length) in new[] { (.24f, 2.71f, 2.20f), (4.60f, 1.80f, 1.56f), (-3.73f, -2.60f, 1.86f) })
                {
                    var baseY = BuildCellOverlay.IslandSurfaceY;
                    var section = Child($"Parapet {wall.childCount + 1}", wall);
                    section.localPosition = new Vector3(x, baseY, z);
                    // Уникальные имена сохраняют local file ID при повторной сборке префаба.
                    TerraceBlock(section.name + " Wall", section, masonry, new Vector3(0f, .22f, 0f),
                        new Vector3(length, .44f, .40f));
                    TerraceBlock(section.name + " Coping", section, masonry, new Vector3(0f, .45f, 0f),
                        new Vector3(length + .06f, .10f, .44f));
                    for (var merlon = -1; merlon <= 1; merlon++)
                        TerraceBlock($"{section.name} Merlon {merlon + 2}", section, masonry,
                            new Vector3(merlon * length * .37f, .58f, 0f), new Vector3(.26f, .20f, .35f));
                }

                var lanterns = Child("Fortress lanterns", root.transform);
                var lantern = LoadSprite("PropStoneLantern");
                var shrine = LoadShrineMaterial();
                foreach (var (name, x, z, height) in new[]
                         {
                             ("Gate Lantern", -6.14f, -.09f, .64f),
                             ("Bend Lantern", -3.88f, 1.47f, .53f),
                             ("Wall Lantern", 1.48f, 2.27f, .59f),
                             ("Watch Lantern", 3.96f, 1.37f, .56f),
                             ("Heart Lantern", 5.83f, -.43f, .64f)
                         })
                    PlaceDecorSprite(name, lanterns, lantern, shrine,
                        new Vector3(x, BuildCellOverlay.IslandSurfaceY, z), rotation, height, false);

                CreateRouteLandmarks(simulation, root.transform, rotation,
                    spawnBillboardPosition: new Vector3(0f, RoadSurfaceY, 0f));
                if (PrefabUtility.SaveAsPrefabAsset(root, CrimsonGatePrefabPath) == null)
                    throw new InvalidOperationException("Failed to save Crimson Gate environment.");
                EnemyModelBuilder.NormalizeSerializedWhitespace(CrimsonGatePrefabPath);

                void TintLayer(string layer, string materialName, Color tint)
                {
                    var renderer = backdrop.Find(layer).GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = TintMaterial("MAT_CrimsonGate_" + materialName, renderer.sharedMaterial, tint);
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        internal static void SaveLastSealEnvironment(BattleScenarioConfig config, Camera camera)
        {
            EnsureBattlefieldAssetsExist();
            var simulation = config.CreateSimulation();
            const string routeName = "LastSealRoute";
            const string plateauName = "LastSealPlateau";
            const string cliffName = "LastSealCliff";
            var rim = new[]
            {
                new Vector2(6.72f, .20f), new Vector2(6.31f, 2.15f), new Vector2(5.17f, 3.06f),
                new Vector2(2.91f, 3.19f), new Vector2(.31f, 3.02f), new Vector2(-2.31f, 3.32f),
                new Vector2(-4.89f, 3.79f), new Vector2(-6.48f, 3.23f), new Vector2(-7.12f, 1.65f),
                new Vector2(-7.02f, -1.87f), new Vector2(-5.41f, -2.96f), new Vector2(-2.62f, -3.32f),
                new Vector2(.15f, -2.59f), new Vector2(3.43f, -2.74f), new Vector2(5.63f, -1.92f)
            };
            SaveMeshAsset(routeName, CreateRoundedRouteMesh(routeName, simulation.Path.Points));
            var plateauMesh = CreateIslandTopMesh(rim);
            plateauMesh.name = plateauName;
            SaveMeshAsset(plateauName, plateauMesh);
            var cliffMesh = CreateIslandCliffMesh(rim);
            cliffMesh.name = cliffName;
            SaveMeshAsset(cliffName, cliffMesh);
            foreach (var name in new[] { routeName, plateauName, cliffName })
            {
                var mesh = LoadMesh(name);
                AssetDatabase.SaveAssetIfDirty(mesh);
                EnemyModelBuilder.NormalizeSerializedWhitespace(AssetDatabase.GetAssetPath(mesh));
            }

            var root = new GameObject("Last Seal Environment");
            try
            {
                var rotation = camera.transform.rotation;
                CreateBattleBackdrop(root.transform, rotation);
                var backdrop = root.transform.Find("Sanctuary Backdrop");
                foreach (var (layer, materialName, tint) in new[]
                         {
                             ("Backdrop Sky", "Sky", new Color(.56f, .52f, .76f)),
                             ("Backdrop Clouds Mid", "Clouds", new Color(.72f, .66f, .88f)),
                             ("Backdrop Mist Near", "Mist", new Color(.86f, .73f, .93f))
                         })
                {
                    var renderer = backdrop.Find(layer).GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = TintMaterial("MAT_LastSeal_" + materialName, renderer.sharedMaterial, tint);
                }

                var stone = LoadMat("MAT_Battle_IslandCliff");
                var plateau = TintMaterial("MAT_LastSeal_Plateau", LoadMat("MAT_Bridge_IslandGrass"), new Color(.58f, .69f, .76f));
                var cliff = TintMaterial("MAT_LastSeal_Cliff", stone, new Color(.57f, .53f, .77f));
                var road = TintMaterial("MAT_LastSeal_Flagstone", LoadMat("MAT_Battle_RoadFlagstone"), new Color(.92f, .90f, 1f));
                var masonry = TintMaterial("MAT_LastSeal_Masonry", stone, new Color(.58f, .61f, .77f), new Rect(.14f, .18f, .26f, .27f));
                CreateStaticMesh("Plateau", root.transform, LoadMesh(plateauName), plateau, false);
                CreateStaticMesh("Cliff", root.transform, LoadMesh(cliffName), cliff, false);
                CreateStaticMesh("Route", root.transform, LoadMesh(routeName), road, false);

                var rift = Child("Open Rift", root.transform);
                rift.localPosition = new Vector3(-5.45f, BuildCellOverlay.IslandSurfaceY, 2.23f);
                var shard = LoadMesh("CrimsonGateSpur");
                foreach (var (name, x, y, z, width, height, tilt) in new[]
                         {
                             ("West jamb", -.72f, 0f, .02f, .40f, 2.14f, -18f),
                             ("East jamb", .59f, 0f, .15f, .36f, 1.76f, 21f),
                             ("West fragment", -.98f, 1.63f, .10f, .29f, .48f, -42f),
                             ("Lintel fragment", -.26f, 2.34f, .10f, .32f, .48f, -68f),
                             ("East fragment", .68f, 1.88f, .19f, .29f, .42f, 46f)
                         })
                {
                    var fragment = CreateStaticMesh(name, rift, shard, masonry, false).transform;
                    fragment.localPosition = new Vector3(x, y, z);
                    fragment.localRotation = Quaternion.Euler(0f, 0f, tilt);
                    fragment.localScale = new Vector3(width, height, .33f);
                }
                var veil = EnsureUnlitMaterial("MAT_LastSeal_Rift", null, false, (int)RenderQueue.Geometry + 2);
                var riftColor = new Color(.34f, .12f, .51f);
                veil.SetColor("_BaseColor", riftColor);
                veil.SetColor("_Color", riftColor);
                AssetDatabase.SaveAssetIfDirty(veil);
                EnemyModelBuilder.NormalizeSerializedWhitespace(AssetDatabase.GetAssetPath(veil));
                var fissure = CreateStaticMesh("Rift veil", rift, shard, veil, false).transform;
                fissure.localPosition = new Vector3(-.12f, .15f, -.06f);
                fissure.localRotation = Quaternion.Euler(0f, 0f, -13f);
                fissure.localScale = new Vector3(.43f, 2.16f, .22f);

                var light = EnsureUnlitMaterial("MAT_LastSeal_RiftLight", null, false, (int)RenderQueue.Geometry + 2);
                var lightColor = new Color(.81f, .54f, 1f);
                light.SetColor("_BaseColor", lightColor);
                light.SetColor("_Color", lightColor);
                AssetDatabase.SaveAssetIfDirty(light);
                EnemyModelBuilder.NormalizeSerializedWhitespace(AssetDatabase.GetAssetPath(light));
                foreach (var (name, x, y, z, width, height, tilt) in new[]
                         {
                             ("Lower fracture", -.28f, .28f, -.26f, .07f, .95f, -18f),
                             ("Upper fracture", .03f, 1.10f, -.23f, .05f, .94f, -11f),
                             ("Rift spark", .39f, 2.04f, -.21f, .06f, .23f, 29f)
                         })
                {
                    var fragment = CreateStaticMesh(name, rift, shard, light, false).transform;
                    fragment.localPosition = new Vector3(x, y, z);
                    fragment.localRotation = Quaternion.Euler(0f, 0f, tilt);
                    fragment.localScale = new Vector3(width, height, .09f);
                }

                var shrine = Child("Sanctuary colonnade", root.transform);
                foreach (var (x, height) in new[] { (-1.28f, .78f), (.81f, .55f), (2.79f, 1.06f), (4.72f, .84f) })
                {
                    var column = Child($"Column {shrine.childCount + 1}", shrine);
                    column.localPosition = new Vector3(x, BuildCellOverlay.IslandSurfaceY, 2.77f);
                    TerraceBlock(column.name + " Foot", column, masonry, new Vector3(0f, .09f, 0f), new Vector3(.51f, .18f, .45f));
                    TerraceBlock(column.name + " Shaft", column, masonry, new Vector3(0f, height * .5f, 0f),
                        new Vector3(.27f, height, .29f));
                    TerraceBlock(column.name + " Cap", column, masonry, new Vector3(0f, height, 0f), new Vector3(.40f, .14f, .38f));
                }

                var lanterns = Child("Sanctuary lanterns", root.transform);
                var lantern = LoadSprite("PropStoneLantern");
                var shrineMaterial = LoadShrineMaterial();
                foreach (var (name, x, z, height) in new[]
                         {
                             ("Entrance Lantern", -6.31f, -.15f, .56f),
                             ("Bend Lantern", -4.43f, 1.05f, .49f),
                             ("Path Lantern", 1.16f, -1.61f, .59f),
                             ("Heart Lantern", 5.57f, 1.81f, .60f)
                         })
                    PlaceDecorSprite(name, lanterns, lantern, shrineMaterial,
                        new Vector3(x, BuildCellOverlay.IslandSurfaceY, z), rotation, height, false);

                CreateRouteLandmarks(simulation, root.transform, rotation,
                    spawnBillboardPosition: new Vector3(0f, RoadSurfaceY, 0f));
                if (PrefabUtility.SaveAsPrefabAsset(root, LastSealPrefabPath) == null)
                    throw new InvalidOperationException("Failed to save The Last Seal environment.");
                EnemyModelBuilder.NormalizeSerializedWhitespace(LastSealPrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static Mesh CreateCrimsonSpur(string name)
        {
            var footprint = new[]
            {
                new Vector2(1f, -.19f), new Vector2(.64f, .72f), new Vector2(-.37f, .87f),
                new Vector2(-.91f, .23f), new Vector2(-.67f, -.73f), new Vector2(.32f, -.82f)
            };
            var rings = new[] { (0f, 1f, 0f), (.25f, .94f, -.09f), (.72f, .63f, .13f), (1f, .32f, .20f) };
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            for (var side = 0; side < footprint.Length; side++)
            {
                var next = (side + 1) % footprint.Length;
                // Отдельные вершины граней оставляют резкие сколы по вертикали.
                var offset = vertices.Count;
                foreach (var (height, scale, drift) in rings)
                {
                    foreach (var edge in new[] { side, next })
                    {
                        var point = footprint[edge];
                        var rim = height == 0 ? 0f : Mathf.Sin(edge * 2.7f) * .10f;
                        vertices.Add(new Vector3(point.x * scale + drift, height + rim, point.y * scale));
                        uv.Add(new Vector2(.13f + edge * .12f, .16f + height * .78f));
                    }
                }
                for (var level = 0; level < rings.Length - 1; level++)
                {
                    var a = offset + level * 2;
                    triangles.AddRange(new[] { a, a + 2, a + 3, a, a + 3, a + 1 });
                }
                var top = offset + (rings.Length - 1) * 2;
                var center = vertices.Count;
                vertices.Add(new Vector3(.20f, .98f, 0f));
                uv.Add(new Vector2(.5f, .90f));
                triangles.AddRange(new[] { center, top + 1, top });
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Material EnsureArchiveWater()
        {
            const string name = "SunkenArchiveWater";
            const int size = 128;
            var path = BattlefieldTexturesFolder + name + ".png";
            var texture = new Texture2D(size, size, TextureFormat.RGB24, true);
            var pixels = new Color[size * size];
            var deep = new Color(.09f, .24f, .29f);
            var ripple = new Color(.27f, .54f, .54f);
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var u = 2f * Mathf.PI * x / size;
                var v = 2f * Mathf.PI * y / size;
                var band = Mathf.Pow(.5f + .5f * Mathf.Sin(9f * v + 1.5f * Mathf.Sin(u + 2f * v)), 12);
                var crest = .5f + .5f * Mathf.Cos(3f * u - 2f * v);
                var swell = .5f + .5f * Mathf.Sin(u - 3f * v);
                pixels[y * size + x] = Color.Lerp(deep, ripple, .10f + .19f * swell + .51f * band * crest);
            }
            texture.SetPixels(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            ConfigureBattlefieldTexture(name, TextureWrapMode.Repeat, size, alpha: false);
            var material = EnsureUnlitMaterial("MAT_SunkenArchive_Water", LoadTex(name), false, (int)RenderQueue.Geometry);
            AssetDatabase.SaveAssetIfDirty(material);
            EnemyModelBuilder.NormalizeSerializedWhitespace(AssetDatabase.GetAssetPath(material));
            return material;
        }

        private static void TintMoonlitBackdrop(Transform backdrop, string layer, string materialName, Color tint)
        {
            var renderer = backdrop.Find(layer).GetComponent<MeshRenderer>();
            renderer.sharedMaterial = MoonlitMaterial(materialName, renderer.sharedMaterial, tint);
        }

        private static Material MoonlitMaterial(string name, Material source, Color tint, Rect? textureWindow = null)
            => TintMaterial("MAT_MoonlitRuins_" + name, source, tint, textureWindow);

        private static Material TintMaterial(string name, Material source, Color tint, Rect? textureWindow = null)
        {
            var path = BattlefieldMaterialsFolder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(source);
                AssetDatabase.CreateAsset(material, path);
            }
            material.CopyPropertiesFromMaterial(source);
            material.SetColor("_BaseColor", tint);
            // Эти свойства Unity синхронизирует при импорте URP Unlit.
            material.SetColor("_Color", tint);
            if (textureWindow is Rect window)
            {
                material.SetTextureOffset("_BaseMap", window.position);
                material.SetTextureScale("_BaseMap", window.size);
                material.SetTextureOffset("_MainTex", window.position);
                material.SetTextureScale("_MainTex", window.size);
            }
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            EnemyModelBuilder.NormalizeSerializedWhitespace(path);
            return material;
        }

        private static Material EnsureMoonlitMoon()
        {
            const string name = "MoonlitRuinsMoon";
            var path = BattlefieldTexturesFolder + name + ".png";
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var point = new Vector2((x + .5f) / size - .5f, (y + .5f) / size - .5f);
                    var distance = point.magnitude;
                    var disc = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.199f, .213f, distance));
                    var glow = .27f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.085f, .47f, distance)));
                    var shade = Mathf.PerlinNoise(point.x * 17f + 4f, point.y * 17f + 2f);
                    var color = Color.Lerp(new Color(.49f, .67f, .93f), new Color(.87f, .94f, 1f), disc * (.62f + .38f * shade));
                    color.a = Mathf.Max(disc * .89f, glow);
                    pixels[y * size + x] = color;
                }
            texture.SetPixels(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            ConfigureBattlefieldTexture(name, TextureWrapMode.Clamp, 128, alpha: true);
            var material = EnsureUnlitMaterial("MAT_MoonlitRuins_Moon", LoadTex(name), true, (int)RenderQueue.Transparent);
            AssetDatabase.SaveAssetIfDirty(material);
            EnemyModelBuilder.NormalizeSerializedWhitespace(AssetDatabase.GetAssetPath(material));
            return material;
        }

        private static void CreateBridgeIsland(string name, Transform parent, Vector3 center, float depth, float rotation, Material grass)
        {
            var island = Child(name, parent);
            island.localPosition = center;
            island.localRotation = Quaternion.Euler(0f, rotation, 0f);
            var mesh = Child($"{name} Terrain", island);
            mesh.localScale = new Vector3(.365f, .86f, depth);
            mesh.localPosition = new Vector3(.5f * .365f, .14f * BuildCellOverlay.IslandSurfaceY, .5f * depth);
            CreateStaticMesh($"{name} Plateau", mesh, LoadMesh("SanctuaryIslandTop"), grass, false);
            CreateStaticMesh($"{name} Cliff", mesh, LoadMesh("SanctuaryIslandCliff"), LoadMat("MAT_Battle_IslandCliff"), false);
        }

        private static void TerraceBlock(string name, Transform parent, Material material, Vector3 position, Vector3 scale)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(block.GetComponent<Collider>());
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localScale = scale;
            var renderer = block.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static Transform CreateRouteLandmarks(BattleSimulation simulation, Transform parent, Quaternion camRot,
            Vector3? spawnBillboardPosition = null)
        {
            var start = simulation.Path.GetPosition(0f);
            var spawnPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SpawnGatePrefabPath);
            var spawn = Instance(spawnPrefab, new Vector3(start.X, 0f, start.Y), parent);
            spawn.name = "Spawn Entrance";
            var portalView = spawn.GetComponent<SpawnPortalView>();
            var spawnBillboard = portalView != null ? portalView.BillboardTransform : null;
            if (spawnBillboard == null) spawnBillboard = spawn.Find("Billboard");
            if (spawnBillboard != null)
            {
                spawnBillboard.rotation = camRot;
                if (spawnBillboardPosition.HasValue) spawnBillboard.localPosition = spawnBillboardPosition.Value;
            }

            var end = simulation.Path.GetPosition(simulation.Path.TotalLength);
            var heartPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SealHeartPrefabPath);
            var heart = Instance(heartPrefab, new Vector3(end.X, 0f, end.Y), parent);
            heart.name = "Seal Heart";
            var heartView = heart.GetComponent<SealHeartView>();
            if (heartView != null && heartView.BillboardTransform != null)
            {
                heartView.BillboardTransform.rotation = camRot;
            }
            return heart;
        }

        public static void ApplyAtmosphere(Camera camera, Light sun)
        {
            camera.backgroundColor = new Color(0.24f, 0.31f, 0.41f);
            if (sun != null)
            {
                sun.color = new Color(1f, 0.95f, 0.86f);
                sun.intensity = 1.15f;
                RenderSettings.sun = sun;
            }
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.68f, 0.74f, 0.78f);
            RenderSettings.fog = false;
        }

        private static void PlaceDecorSprite(string name, Transform parent, Sprite sprite, Material material,
            Vector3 worldPos, Quaternion camRot, float worldHeight, bool flipX)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = camRot;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = material;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            sr.shadowCastingMode = ShadowCastingMode.Off;
            sr.receiveShadows = false;
            var scale = worldHeight / sprite.bounds.size.y;
            go.transform.localScale = new Vector3(flipX ? -scale : scale, scale, scale);
        }

        private static void PlaceWaterfallBasin(string name, Transform parent, Sprite sprite, Material material,
            Vector3 worldPos, Quaternion camRot, float worldHeight)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = camRot;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = material;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            sr.shadowCastingMode = ShadowCastingMode.Off;
            sr.receiveShadows = false;
            sr.sortingOrder = -2;
            var scale = worldHeight / sprite.bounds.size.y;
            go.transform.localScale = Vector3.one * scale;
        }

        private static void EnsureBattlefieldAssetsExist()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SealHeartPrefabPath) == null ||
                AssetDatabase.LoadAssetAtPath<GameObject>(SpawnGatePrefabPath) == null ||
                AssetDatabase.LoadAssetAtPath<Mesh>(BattlefieldModelsFolder + "SanctuaryRoute.asset") == null ||
                AssetDatabase.LoadAssetAtPath<Material>(BattlefieldMaterialsFolder + "MAT_Battle_CloudSkirt.mat") == null ||
                AssetDatabase.LoadAssetAtPath<Material>(BattlefieldMaterialsFolder + "MAT_Battle_SpawnThreshold.mat") == null ||
                AssetDatabase.LoadAssetAtPath<Material>(BattlefieldMaterialsFolder + "MAT_Battle_SanctuaryStairs.mat") == null ||
                AssetDatabase.LoadAssetAtPath<Material>(BattlefieldMaterialsFolder + "MAT_Battle_PortalVeil.mat") == null)
            {
                ImportBattlefieldArt();
            }
        }

        private static void ConfigureBattlefieldTexture(string name, TextureWrapMode wrap, int maxSize, bool alpha)
        {
            var path = BattlefieldTexturesFolder + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing battlefield texture: " + path);
            importer.textureType = TextureImporterType.Default;
            importer.isReadable = false;
            importer.sRGBTexture = true;
            importer.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = alpha;
            importer.mipmapEnabled = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = wrap;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.maxTextureSize = maxSize;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            ApplyMobileTextureOverrides(importer, maxSize);
            importer.SaveAndReimport();
        }

        private static void ConfigureBattlefieldSprite(string name, Vector2 pivot, int maxSize, bool preserveCoverage,
            float? mipBias = null)
        {
            var path = BattlefieldSpritesFolder + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing battlefield sprite: " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 256f;
            importer.isReadable = false;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.mipMapsPreserveCoverage = preserveCoverage;
            importer.alphaTestReferenceValue = 0.40f;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.maxTextureSize = maxSize;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (mipBias.HasValue) settings.mipmapBias = mipBias.Value;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            ApplyMobileTextureOverrides(importer, maxSize);
            importer.SaveAndReimport();
        }

        private static void ApplyMobileTextureOverrides(TextureImporter importer, int maxSize)
        {
            foreach (var platform in new[] { "iPhone", "Android" })
            {
                var mobile = importer.GetPlatformTextureSettings(platform);
                mobile.overridden = true;
                mobile.maxTextureSize = maxSize;
                mobile.format = TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(mobile);
            }
        }

        private static Material EnsureUnlitMaterial(string name, Texture2D texture, bool transparent, int renderQueue)
        {
            var path = BattlefieldMaterialsFolder + name + ".mat";
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetTexture("_BaseMap", texture);
            mat.SetColor("_BaseColor", Color.white);
            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Transparent");
            }
            else
            {
                mat.SetFloat("_Surface", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.One);
                mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
                mat.SetFloat("_ZWrite", 1f);
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Opaque");
            }
            mat.SetFloat("_Cull", (float)CullMode.Back);
            var baseQueue = transparent ? (int)RenderQueue.Transparent : (int)RenderQueue.Geometry;
            var offset = renderQueue - baseQueue;
            if (Mathf.Abs(offset) <= 50)
            {
                mat.SetFloat("_QueueOffset", offset);
            }
            mat.renderQueue = renderQueue;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureWaterfallBasinMaterial()
        {
            var path = BattlefieldMaterialsFolder + "MAT_Battle_WaterfallBasin.mat";
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Game/Art/Shaders/InkBattleSprite.shader");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_Tint", Color.white);
            mat.SetFloat("_Cutoff", 0.005f);
            mat.SetFloat("_Ghost", 0f);
            mat.SetFloat("_DepthTest", (float)CompareFunction.LessEqual);
            mat.SetFloat("_DepthWrite", 0f);
            mat.SetFloat("_StencilCompare", (float)CompareFunction.Always);
            mat.SetFloat("_StencilPass", (float)StencilOp.Keep);
            mat.SetFloat("_StencilWriteMask", 0f);
            mat.renderQueue = (int)RenderQueue.Transparent - 15;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureToriiMaterial()
        {
            var path = BattlefieldMaterialsFolder + "MAT_Battle_Torii.mat";
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Game/Art/Shaders/InkBattleSprite.shader");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_Tint", Color.white);
            mat.SetFloat("_Cutoff", 0.5f);
            mat.SetFloat("_Ghost", 0f);
            mat.SetFloat("_DepthTest", (float)CompareFunction.LessEqual);
            mat.SetFloat("_DepthWrite", 1f);
            mat.SetFloat("_StencilCompare", (float)CompareFunction.Always);
            mat.SetFloat("_StencilPass", (float)StencilOp.Keep);
            mat.SetFloat("_StencilWriteMask", 0f);
            mat.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsurePortalVeilMaterial()
        {
            var path = BattlefieldMaterialsFolder + "MAT_Battle_PortalVeil.mat";
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Game/Art/Shaders/InkBattleSprite.shader");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_Tint", Color.white);
            mat.SetFloat("_Cutoff", 0.005f);
            mat.SetFloat("_Ghost", 0f);
            mat.SetFloat("_DepthTest", (float)CompareFunction.LessEqual);
            mat.SetFloat("_DepthWrite", 0f);
            mat.SetFloat("_StencilCompare", (float)CompareFunction.Always);
            mat.SetFloat("_StencilPass", (float)StencilOp.Keep);
            mat.SetFloat("_StencilWriteMask", 0f);
            mat.renderQueue = (int)RenderQueue.Transparent - 4;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureHeartGlowMaterial()
        {
            var path = BattlefieldMaterialsFolder + "MAT_Battle_HeartGlow.mat";
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Game/Art/Shaders/InkBattleSprite.shader");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_Tint", Color.white);
            mat.SetFloat("_Cutoff", 0.005f);
            mat.SetFloat("_Ghost", 0f);
            mat.SetFloat("_DepthTest", (float)CompareFunction.LessEqual);
            mat.SetFloat("_DepthWrite", 0f);
            mat.SetFloat("_StencilCompare", (float)CompareFunction.Always);
            mat.SetFloat("_StencilPass", (float)StencilOp.Keep);
            mat.SetFloat("_StencilWriteMask", 0f);
            mat.renderQueue = (int)RenderQueue.Transparent + 2;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildIslandMeshes()
        {
            // Контур парящего террасного острова строго снаружи игровой площадки [-6.5, 5.5] x [-4.5, 3.5].
            var rim = BuildIslandRimPolygon();
            SaveMeshAsset("SanctuaryIslandTop", CreateIslandTopMesh(rim));
            SaveMeshAsset("SanctuaryIslandCliff", CreateIslandCliffMesh(rim));
            SaveMeshAsset("SanctuaryRoute", CreateRouteMesh());
            SaveMeshAsset("SanctuaryWaterfall", CreateWaterfallMesh());
            SaveMeshAsset("SanctuaryBackdropQuad", CreateUnitQuadMesh());
        }

        private static Vector2[] BuildIslandRimPolygon()
        {
            // 64-точечный асимметричный террасный периметр острова (1-к-1 с prepare_battlefield_art.py),
            // строго снаружи игровой площадки [-6.5, 5.5] x [-4.5, 3.5] с крупными асимметричными скальными бастионами.
            const int count = 64;
            const float cx = -0.5f;
            const float cz = -0.5f;
            const float rx = 7.22f;
            const float rz = 4.94f;
            var pts = new Vector2[count];
            for (var i = 0; i < count; i++)
            {
                var a = i * (2f * Mathf.PI / count);
                var ca = Mathf.Cos(a);
                var sa = Mathf.Sin(a);
                var sx = Mathf.Sign(ca) * Mathf.Pow(Mathf.Abs(ca), 2f / 5.4f);
                var sz = Mathf.Sign(sa) * Mathf.Pow(Mathf.Abs(sa), 2f / 5.4f);
                var wx = cx + sx * rx;
                var wz = cz + sz * rz;
                var wobble = 0.08f * Mathf.Sin(a * 5f + 0.45f) + 0.05f * Mathf.Cos(a * 9f - 0.35f);
                wx += sx * wobble;
                wz += sz * wobble;
                if (wz < -4.2f)
                {
                    var bastionLC = 0.62f * Mathf.Exp(-Mathf.Pow((wx - (-3.05f)) / 1.55f, 2f));
                    var recessMid = -0.12f * Mathf.Exp(-Mathf.Pow((wx - 0.55f) / 1.35f, 2f));
                    var ledgeR = 0.34f * Mathf.Exp(-Mathf.Pow((wx - 2.85f) / 1.25f, 2f));
                    var alcoveL = -0.16f * Mathf.Exp(-Mathf.Pow((wx - (-5.75f)) / 0.80f, 2f));
                    var alcoveR = -0.14f * Mathf.Exp(-Mathf.Pow((wx - 4.25f) / 0.80f, 2f));
                    wz -= (bastionLC + recessMid + ledgeR + alcoveL + alcoveR);
                }
                pts[i] = new Vector2(wx, wz);
            }
            return pts;
        }

        private static Mesh CreateIslandTopMesh(Vector2[] rim)
        {
            var mesh = new Mesh { name = "SanctuaryIslandTop" };
            var verts = new List<Vector3>(rim.Length + 1);
            var uvs = new List<Vector2>(rim.Length + 1);
            var tris = new List<int>(rim.Length * 3);

            const float y = BuildCellOverlay.IslandSurfaceY;
            const float minX = -8.4f, maxX = 7.4f, minZ = -6.3f, maxZ = 4.8f;
            Vector2 MapUv(float x, float z) => new Vector2(Mathf.InverseLerp(minX, maxX, x), Mathf.InverseLerp(minZ, maxZ, z));

            verts.Add(new Vector3(-0.5f, y, -0.5f));
            uvs.Add(MapUv(-0.5f, -0.5f));
            for (var i = 0; i < rim.Length; i++)
            {
                verts.Add(new Vector3(rim[i].x, y, rim[i].y));
                uvs.Add(MapUv(rim[i].x, rim[i].y));
            }
            for (var i = 0; i < rim.Length; i++)
            {
                var curr = 1 + i;
                var next = 1 + (i + 1) % rim.Length;
                tris.Add(0);
                tris.Add(next);
                tris.Add(curr);
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateIslandCliffMesh(Vector2[] rim)
        {
            // Монолитный асимметричный террасный утёс (неповторяющаяся панорамная UV 0..1 от левого до правого края
            // в точном соответствии с AsymmetricTerracedCliff.jpg + крупные асимметричные 3D-уступы).
            var mesh = new Mesh { name = "SanctuaryIslandCliff" };
            var rings = new (float y, float scale, float frontJut, float v)[]
            {
                // Верхний ряд текстуры скалы совпадает по тону с краем плато.
                (BuildCellOverlay.IslandSurfaceY, 1.000f, 0.00f, 1.000f),
                (BuildCellOverlay.IslandSurfaceY - 0.24f, 0.996f, 0.05f, 0.850f),
                (-0.74f, 0.986f, 0.60f, 0.640f),  // Крупный верхний асимметричный каменный бастион
                (-1.26f, 0.966f, 0.52f, 0.420f),  // Вертикальный скальный фасад верхнего уступа
                (-1.74f, 0.908f, 0.24f, 0.180f),  // Нижний ступенчатый каменный уступ
                (-2.12f, 0.805f, 0.00f, 0.000f),  // Чёткий нижний силуэт скалы целиком внутри кадра 1600x720 и 1600x900
            };
            const float cx = -0.5f, cz = -0.5f;
            var n = rim.Length;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (var r = 0; r < rings.Length; r++)
            {
                for (var i = 0; i <= n; i++)
                {
                    var p = rim[i % n];
                    var wx = cx + (p.x - cx) * rings[r].scale;
                    var wz = cz + (p.y - cz) * rings[r].scale;
                    if (p.y < -4.2f && rings[r].frontJut > 0f)
                    {
                        var terraceMask = Mathf.Clamp01((-4.2f - p.y) / 1.1f);
                        // Асимметричная волна выступов: мощный лево-центральный бастион, вогнутый центр, правый уступ
                        var bLeftCenter = 1.05f * Mathf.Exp(-Mathf.Pow((p.x - (-3.05f)) / 1.85f, 2f));
                        var bRight = 0.78f * Mathf.Exp(-Mathf.Pow((p.x - 2.85f) / 1.65f, 2f));
                        var bCenter = 0.26f;
                        var ledgeWave = Mathf.Clamp01(bCenter + bLeftCenter + bRight);
                        wz -= rings[r].frontJut * terraceMask * ledgeWave;
                    }
                    verts.Add(new Vector3(wx, rings[r].y, wz));
                    // Панорамная UV без тайлинга: ровно один раз слева (-7.45) направо (+6.45) вдоль фронтального фасада!
                    var u = Mathf.Clamp01(Mathf.InverseLerp(-7.45f, 6.45f, p.x));
                    uvs.Add(new Vector2(u, rings[r].v));
                }
            }

            var stride = n + 1;
            for (var r = 0; r < rings.Length - 1; r++)
            {
                for (var i = 0; i < n; i++)
                {
                    var a = r * stride + i;
                    var b = a + 1;
                    var c = (r + 1) * stride + i;
                    var d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(d);
                    tris.Add(a); tris.Add(d); tris.Add(c);
                }
            }

            var bottomCenter = verts.Count;
            verts.Add(new Vector3(cx, -2.22f, cz));
            uvs.Add(new Vector2(0.5f, 0f));
            var lastRingStart = (rings.Length - 1) * stride;
            for (var i = 0; i < n; i++)
            {
                tris.Add(bottomCenter);
                tris.Add(lastRingStart + i);
                tris.Add(lastRingStart + i + 1);
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateRouteMesh()
        {
            // Непрерывная сглаженная каменная кладка со швами вразбежку по точному Domain-маршруту (-5,-2) -> (0,-2) -> (0,2) -> (5,2).
            // Радиус 0.74u, 16 дуговых сегментов и 5-колоночное поперечное разбиение обеспечивают плавную кладку
            // на обоих поворотах без растянутых полос и заломов UV.
            var centerPts = new List<Vector2>();
            const float radius = EnemyRoad.Radius;
            const int arcSegs = 16;

            centerPts.Add(new Vector2(-5.00f, -2f));
            centerPts.Add(new Vector2(-radius, -2f));

            for (var i = 1; i <= arcSegs; i++)
            {
                var a = -Mathf.PI * 0.5f + (Mathf.PI * 0.5f) * (i / (float)arcSegs);
                centerPts.Add(new Vector2(-radius + Mathf.Cos(a) * radius, -2f + radius + Mathf.Sin(a) * radius));
            }

            centerPts.Add(new Vector2(0f, 2f - radius));

            for (var i = 1; i <= arcSegs; i++)
            {
                var a = Mathf.PI - (Mathf.PI * 0.5f) * (i / (float)arcSegs);
                centerPts.Add(new Vector2(radius + Mathf.Cos(a) * radius, 2f - radius + Mathf.Sin(a) * radius));
            }

            centerPts.Add(new Vector2(5.05f, 2f));

            return CreateFlagstoneStrip("SanctuaryRoute", centerPts);
        }

        private static Mesh CreateRoundedRouteMesh(string name, IReadOnlyList<GridCoordinate> waypoints)
        {
            const float radius = EnemyRoad.Radius;
            const int arcSegments = 16;
            var first = waypoints[0];
            var centers = new List<Vector2> { new Vector2(first.X, first.Y) };
            for (var i = 1; i < waypoints.Count - 1; i++)
            {
                var previous = waypoints[i - 1];
                var corner = waypoints[i];
                var next = waypoints[i + 1];
                var incoming = new Vector2(corner.X - previous.X, corner.Y - previous.Y).normalized;
                var outgoing = new Vector2(next.X - corner.X, next.Y - corner.Y).normalized;
                // Дуга по прямому углу остаётся внутри ширины игровой дороги.
                if (Mathf.Abs(Vector2.Dot(incoming, outgoing)) > .001f)
                    throw new InvalidOperationException("Rounded routes require right-angle corners.");
                var center = new Vector2(corner.X, corner.Y) + radius * (outgoing - incoming);
                for (var segment = 0; segment <= arcSegments; segment++)
                {
                    var angle = segment * (Mathf.PI * .5f / arcSegments);
                    centers.Add(center + radius * (incoming * Mathf.Sin(angle) - outgoing * Mathf.Cos(angle)));
                }
            }
            var last = waypoints[waypoints.Count - 1];
            centers.Add(new Vector2(last.X, last.Y));
            return CreateFlagstoneStrip(name, centers);
        }

        private static Mesh CreateFlagstoneStrip(string name, IReadOnlyList<Vector2> centerPts)
        {
            var mesh = new Mesh { name = name };
            // Сверху вниз (+half -> -half), чтобы обход (a, d, e) / (a, e, b) гарантированно давал нормаль +Y.
            var crossV = new[] { 1f, 0.88f, 0.50f, 0.12f, 0f };
            var cols = crossV.Length;

            var verts = new List<Vector3>(centerPts.Count * cols);
            var uvs = new List<Vector2>(centerPts.Count * cols);
            var tris = new List<int>((centerPts.Count - 1) * (cols - 1) * 6);

            var accDist = 0f;
            for (var i = 0; i < centerPts.Count; i++)
            {
                if (i > 0) accDist += Vector2.Distance(centerPts[i - 1], centerPts[i]);
                Vector2 tangent;
                if (i == 0) tangent = (centerPts[1] - centerPts[0]).normalized;
                else if (i == centerPts.Count - 1) tangent = (centerPts[i] - centerPts[i - 1]).normalized;
                else
                {
                    var t0 = (centerPts[i] - centerPts[i - 1]).normalized;
                    var t1 = (centerPts[i + 1] - centerPts[i]).normalized;
                    tangent = (t0 + t1).normalized;
                }
                // Перпендикуляр влево (+Z для участка вдоль +X)
                var leftN = new Vector2(-tangent.y, tangent.x);
                for (var c = 0; c < cols; c++)
                {
                    var v = crossV[c];
                    var offset = Mathf.Lerp(-RoadHalfWidth, RoadHalfWidth, v);
                    var p = centerPts[i] + leftN * offset;
                    var u = accDist * RoadTextureRepeatsPerUnit;
                    // На старте в проёме портала (-5,-2) срезаем кромку дороги строго по углу сланцевого порога,
                    // чтобы кладка и бордюр начинались ровно под порогом без зазоров и без выхода за ворота.
                    if (i == 0)
                    {
                        var slantDx = -(v - 0.5f) * 0.150f;
                        p.x += slantDx;
                        u += slantDx * RoadTextureRepeatsPerUnit;
                    }
                    verts.Add(new Vector3(p.x, RoadSurfaceY, p.y));
                    uvs.Add(new Vector2(u, v));
                }
            }

            for (var i = 0; i < centerPts.Count - 1; i++)
            {
                var row0 = i * cols;
                var row1 = (i + 1) * cols;
                for (var c = 0; c < cols - 1; c++)
                {
                    var a = row0 + c;
                    var b = row0 + c + 1;
                    var d = row1 + c;
                    var e = row1 + c + 1;
                    // В Unity +Y up: обход по часовой стрелке сверху даёт нормаль +Y
                    tris.Add(a); tris.Add(d); tris.Add(e);
                    tris.Add(a); tris.Add(e); tris.Add(b);
                }
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateWaterfallMesh()
        {
            var mesh = new Mesh { name = "SanctuaryWaterfall" };
            const int rows = 12;
            const float halfW = 0.46f;
            const float dropH = 4.60f;
            var verts = new List<Vector3>((rows + 1) * 2);
            var uvs = new List<Vector2>((rows + 1) * 2);
            var tris = new List<int>(rows * 6);

            for (var r = 0; r <= rows; r++)
            {
                var t = r / (float)rows;
                var y = -dropH * t;
                var zOut = -0.30f * Mathf.Sin(Mathf.Min(1f, t * 2.5f) * Mathf.PI * 0.5f) - 0.12f * t;
                var w = halfW * (1f + 0.14f * t);
                verts.Add(new Vector3(-w, y, zOut)); uvs.Add(new Vector2(0f, 1f - t));
                verts.Add(new Vector3(w, y, zOut)); uvs.Add(new Vector2(1f, 1f - t));
            }
            for (var r = 0; r < rows; r++)
            {
                var i = r * 2;
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 3);
                tris.Add(i); tris.Add(i + 3); tris.Add(i + 2);
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateUnitQuadMesh()
        {
            var mesh = new Mesh { name = "SanctuaryBackdropQuad" };
            mesh.SetVertices(new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
            });
            mesh.SetUVs(0, new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 0f),
            });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void SaveMeshAsset(string name, Mesh built)
        {
            var path = BattlefieldModelsFolder + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(built, path);
            }
            else
            {
                existing.Clear();
                existing.SetVertices(built.vertices);
                existing.SetNormals(built.normals);
                existing.SetUVs(0, built.uv);
                existing.SetTriangles(built.triangles, 0);
                existing.RecalculateBounds();
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(built);
            }
        }

        private static void BuildSpawnGatePrefab()
        {
            var root = new GameObject("P_Environment_SpawnGate_Ink");
            try
            {
                var toriiMat = LoadMat("MAT_Battle_Torii");
                var portalMat = LoadMat("MAT_Battle_PortalVeil");
                var quadMesh = LoadMesh("SanctuaryBackdropQuad");

                // Общий сланцевый порог с пьедесталами по краям проёма (без подхода слева и без накладных плит поверх дороги).
                // Центр сланцевого порога (u=0.6167) совмещён строго с (0,0) = (-5.00, -2.00) на оси дороги!
                var threshold = new GameObject("Spawn Threshold", typeof(MeshFilter), typeof(MeshRenderer));
                threshold.transform.SetParent(root.transform, false);
                threshold.transform.localPosition = new Vector3(-0.25f, RoadSurfaceY + 0.012f, 0f);
                threshold.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                threshold.transform.localScale = new Vector3(2.14f, 1.48f, 1f);
                threshold.GetComponent<MeshFilter>().sharedMesh = quadMesh;
                var thresholdMr = threshold.GetComponent<MeshRenderer>();
                thresholdMr.sharedMaterial = LoadMat("MAT_Battle_SpawnThreshold");
                thresholdMr.shadowCastingMode = ShadowCastingMode.Off;
                thresholdMr.receiveShadows = false;

                var billboard = Child("Billboard", root.transform);
                // Точный pivot (0.4933, 0.1533) = центр проёма на (-5.00, -2.00):
                // лёгкая посадка (-0.025, -0.082) центрирует круглые башмаки обеих стоек ровно на верхних гранях
                // обоих квадратных сланцевых пьедесталов порога по краям плит дороги.
                billboard.localPosition = new Vector3(-0.025f, RoadSurfaceY - 0.082f, 0f);

                // Истинное 2.5D-разделение по глубине вдоль оси ортографической камеры (+Z дальше, -Z ближе):
                // Back (-0.02) -> Enemy (-0.366) -> Portal Veil/Flare/Silhouette (-0.43/-0.44/-0.45, мягкая завеса в проёме) -> Front (-0.82)!
                // Все слои строго выше плоскости земли (0 подрезки землёй!), а ближняя стойка на -0.82 с ZWrite=On
                // и StencilWriteMask=0 чисто перекрывает выходящую Тень без голубого stencil-просвета.
                const float toriiHeight = 2.66f;
                var back = CreateSpriteChild("Torii Back", billboard, LoadSprite("SpawnToriiBack"), toriiMat, new Vector3(0f, 0f, -0.02f), toriiHeight);
                back.sortingOrder = 0;
                var veil = CreateSpriteChild("Portal Veil", billboard, LoadSprite("SpawnPortalVeil"), portalMat, new Vector3(0f, 0f, -0.43f), toriiHeight);
                veil.sortingOrder = 0;
                var flare = CreateSpriteChild("Portal Flare", billboard, LoadSprite("SpawnPortalFlare"), portalMat, new Vector3(0f, 0f, -0.44f), toriiHeight);
                flare.sortingOrder = 1;
                var silPose = Child("Portal Silhouette Pose", billboard);
                silPose.localPosition = new Vector3(0f, 0f, -0.45f);
                var silhouette = CreateSpriteChild("Portal Silhouette", silPose, LoadSprite("SpawnPortalSilhouette"), portalMat, Vector3.zero, toriiHeight);
                silhouette.sortingOrder = 2;
                silhouette.enabled = false;
                var front = CreateSpriteChild("Torii Front", billboard, LoadSprite("SpawnToriiFront"), toriiMat, new Vector3(0f, 0f, -0.82f), toriiHeight);
                front.sortingOrder = 0;

                var portalView = root.AddComponent<SpawnPortalView>();
                var so = new SerializedObject(portalView);
                so.FindProperty("billboard").objectReferenceValue = billboard;
                so.FindProperty("portalVeil").objectReferenceValue = veil;
                so.FindProperty("portalFlare").objectReferenceValue = flare;
                so.FindProperty("silhouetteTransform").objectReferenceValue = silPose;
                so.FindProperty("shadeSilhouette").objectReferenceValue = silhouette;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, SpawnGatePrefabPath);
                EnemyModelBuilder.NormalizeSerializedWhitespace(SpawnGatePrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildSealHeartPrefab()
        {
            var root = new GameObject("P_Environment_SealHeart_Ink");
            try
            {
                var shrineMat = LoadShrineMaterial();
                var glowMat = LoadMat("MAT_Battle_HeartGlow");
                var quadMesh = LoadMesh("SanctuaryBackdropQuad");

                // Горизонтальные 4-ступенчатые каменные ступени, прямо продолжающие дорогу от (4,2) в западный фасад подиума (5,2)
                // (строго внутри заблокированных клеток (4,2) и (5,2), без касания соседних строительных клеток).
                var stairs = new GameObject("Sanctuary Stairs", typeof(MeshFilter), typeof(MeshRenderer));
                stairs.transform.SetParent(root.transform, false);
                stairs.transform.localPosition = new Vector3(-0.68f, RoadSurfaceY + 0.012f, 0f);
                stairs.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                stairs.transform.localScale = new Vector3(1.16f, 0.96f, 1f);
                stairs.GetComponent<MeshFilter>().sharedMesh = quadMesh;
                var stairsMr = stairs.GetComponent<MeshRenderer>();
                stairsMr.sharedMaterial = LoadMat("MAT_Battle_SanctuaryStairs");
                stairsMr.shadowCastingMode = ShadowCastingMode.Off;
                stairsMr.receiveShadows = false;

                var billboard = Child("Billboard", root.transform);
                billboard.localPosition = new Vector3(0f, RoadSurfaceY, 0f);

                // Монументальный 3-ярусный восьмигранный сланцево-бронзовый подиум (daisW <= 1.34u <= 1.35u):
                // правый край Sanctuary Stairs заходит прямо под западный фасад основания.
                var dais = CreateSpriteChild("Dais", billboard, LoadSprite("SealHeartDais"), shrineMat, new Vector3(0.10f, -0.32f, -0.34f), 1.12f);
                var daisW = dais.sprite.bounds.size.x * dais.transform.localScale.x;
                if (daisW > 1.34f)
                {
                    dais.transform.localScale *= 1.34f / daisW;
                }

                var idleGlow = CreateSpriteChild("Idle Glow", billboard, LoadSprite("SealHeartGlow"), glowMat, new Vector3(0.10f, 0.72f, -0.18f), 1.72f);

                // Двухслойное наклонное золотое руническое кольцо (задняя дуга за кристаллом + передняя дуга перед его талией)
                // скрепляет подиум, колодец печати и кристалл в единый выразительный силуэт Концепта A.
                var ringPose = Child("Rune Ring Pose", billboard);
                ringPose.localPosition = new Vector3(0.10f, 0.78f, -0.24f);
                var ringNormal = CreateSpriteChild("Rune Ring", ringPose, LoadSprite("SealHeartRing"), glowMat, new Vector3(0f, 0f, 0.04f), 1.24f);
                var ringNormalFront = CreateSpriteChild("Rune Ring Front", ringPose, LoadSprite("SealHeartRingFront"), glowMat, new Vector3(0f, 0f, -0.06f), 1.24f);
                var ringDamaged = CreateSpriteChild("Rune Ring Damaged", ringPose, LoadSprite("SealHeartRingDamaged"), glowMat, new Vector3(0f, 0f, -0.07f), 1.24f);
                ringDamaged.enabled = false;

                // Высокий гранёный янтарно-нефритовый кристалл парит прямо над бирюзовым колодцем (пик ~1.61u -> зазор >> 15px до Start Wave).
                var crystalPose = Child("Crystal Pose", billboard);
                crystalPose.localPosition = new Vector3(0.10f, 0.87f, -0.24f);
                var crystalNormal = CreateSpriteChild("Crystal", crystalPose, LoadSprite("SealHeartCrystal"), shrineMat, Vector3.zero, 1.36f);
                var crystalDamaged = CreateSpriteChild("Crystal Damaged", crystalPose, LoadSprite("SealHeartCrystalDamaged"), glowMat, new Vector3(0f, 0f, -0.008f), 1.36f);
                crystalDamaged.enabled = false;

                var shockPose = Child("Shock Ring Pose", billboard);
                shockPose.localPosition = new Vector3(0.10f, 0.78f, -0.32f);
                var shockRenderer = CreateSpriteChild("Shock Ring", shockPose, LoadSprite("SealHeartShock"), glowMat, Vector3.zero, 1.06f);
                shockRenderer.enabled = false;

                var wispsPose = Child("Void Wisps Pose", billboard);
                wispsPose.localPosition = new Vector3(0.10f, 0.06f, -0.42f);
                var wispsRenderer = CreateSpriteChild("Void Wisps", wispsPose, LoadSprite("SealHeartWisps"), glowMat, Vector3.zero, 0.66f);
                wispsRenderer.enabled = false;

                var view = root.AddComponent<SealHeartView>();
                var so = new SerializedObject(view);
                so.FindProperty("billboard").objectReferenceValue = billboard;
                so.FindProperty("crystal").objectReferenceValue = crystalPose;
                so.FindProperty("crystalNormal").objectReferenceValue = crystalNormal;
                so.FindProperty("crystalDamaged").objectReferenceValue = crystalDamaged;
                so.FindProperty("runeRing").objectReferenceValue = ringPose;
                so.FindProperty("runeRingNormal").objectReferenceValue = ringNormal;
                so.FindProperty("runeRingNormalFront").objectReferenceValue = ringNormalFront;
                so.FindProperty("runeRingDamaged").objectReferenceValue = ringDamaged;
                so.FindProperty("idleGlow").objectReferenceValue = idleGlow;
                so.FindProperty("shockRing").objectReferenceValue = shockPose;
                so.FindProperty("shockRingRenderer").objectReferenceValue = shockRenderer;
                so.FindProperty("voidWisps").objectReferenceValue = wispsPose;
                so.FindProperty("voidWispsRenderer").objectReferenceValue = wispsRenderer;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, SealHeartPrefabPath);
                EnemyModelBuilder.NormalizeSerializedWhitespace(SealHeartPrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static SpriteRenderer CreateSpriteChild(string name, Transform parent, Sprite sprite, Material material,
            Vector3 localPos, float targetHeight)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = material;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            sr.shadowCastingMode = ShadowCastingMode.Off;
            sr.receiveShadows = false;
            var scale = targetHeight / sprite.bounds.size.y;
            go.transform.localScale = Vector3.one * scale;
            return sr;
        }

        private static GameObject CreateBackdropPlane(string name, Transform parent, Mesh quad, Material material,
            Vector3 position, Quaternion rotation, Vector3 scale)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = rotation;
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = quad;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private static GameObject CreateStaticMesh(string name, Transform parent, Mesh mesh, Material material, bool receiveShadows)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = receiveShadows;
            return go;
        }

        private static Material Shared(string name) => AssetDatabase.LoadAssetAtPath<Material>(
            ArtReferenceBuilder.MaterialFolder + name + ".mat") ?? throw new InvalidOperationException("Missing shared material " + name);
        private static Material LoadShrineMaterial() => AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/_Game/Art/Materials/InkAndLanterns/Shrine.mat") ?? throw new InvalidOperationException("Missing Shrine.mat");
        private static Texture2D LoadTex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(
            BattlefieldTexturesFolder + name + ".png") ?? throw new InvalidOperationException("Missing battlefield texture " + name);
        private static Sprite LoadSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(
            BattlefieldSpritesFolder + name + ".png") ?? throw new InvalidOperationException("Missing battlefield sprite " + name);
        private static Material LoadMat(string name) => AssetDatabase.LoadAssetAtPath<Material>(
            BattlefieldMaterialsFolder + name + ".mat") ?? throw new InvalidOperationException("Missing battlefield material " + name);
        private static Mesh LoadMesh(string name) => AssetDatabase.LoadAssetAtPath<Mesh>(
            BattlefieldModelsFolder + name + ".asset") ?? throw new InvalidOperationException("Missing battlefield mesh " + name);
        private static Transform Child(string name, Transform parent)
        { var child = new GameObject(name).transform; child.SetParent(parent, false); return child; }
        private static Transform Instance(GameObject prefab, Vector3 position, Transform parent)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(parent, false);
            instance.transform.position = position;
            return instance.transform;
        }
    }
}
