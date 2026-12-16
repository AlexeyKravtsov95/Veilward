using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Veilward.Presentation;
using Object = UnityEngine.Object;

namespace Veilward.Editor
{
    public static partial class BattleSceneBuilder
    {
        private static readonly Color Ink = new Color32(16, 20, 33, 255);
        private static readonly Color PaperText = new Color32(57, 37, 43, 255);
        private static readonly Color PaperMuted = new Color32(103, 65, 57, 255);
        private static readonly Color Gilt = new Color32(231, 194, 121, 255);
        private static readonly Color Stone = new Color32(245, 233, 209, 255);
        private static readonly Color Muted = new Color32(203, 191, 175, 255);
        private static readonly Color Coral = new Color32(244, 151, 131, 255);
        private static readonly Vector2 Center = new Vector2(.5f, .5f);
        private static readonly Vector2 Left = new Vector2(0, .5f);
        private static readonly Vector2 Right = new Vector2(1, .5f);
        private static readonly Vector2 Top = new Vector2(.5f, 1);
        private static readonly Vector2 Bottom = new Vector2(.5f, 0);
        private static readonly Vector2 TopLeft = Vector2.up;
        private static readonly Vector2 TopRight = Vector2.one;
        private static readonly Vector2 BottomRight = Vector2.right;

        private const string UiArtPath = "Assets/_Game/Art/UI/InkAndLanterns/";
        private const string CampaignMapUiPath = UiArtPath + "CampaignMap/";
        internal const string WindGardenConfigPath = "Assets/_Game/Configs/WindGarden.asset";
        internal const string MistTerracesConfigPath = "Assets/_Game/Configs/MistTerraces.asset";
        internal const string MoonlitRuinsConfigPath = "Assets/_Game/Configs/MoonlitRuins.asset";
        internal const string StormPassConfigPath = "Assets/_Game/Configs/StormPass.asset";
        internal const string SunkenArchiveConfigPath = "Assets/_Game/Configs/SunkenArchive.asset";
        internal const string CrimsonGateConfigPath = "Assets/_Game/Configs/CrimsonGate.asset";
        internal const string LastSealConfigPath = "Assets/_Game/Configs/LastSeal.asset";
        private const string ObservatoryConfigPath = "Assets/_Game/Configs/Observatory.asset";
        private const string BridgeConfigPath = "Assets/_Game/Configs/BridgeBetweenIslandsV2.asset";
        private const string Primary = "CoralButton";
        private const string Secondary = "PaperButton";
        private const string Option = "DarkButton";
        private const float ElementIconSlotWidth = 40f;
        private const float ElementIconSlotHeight = 36f;
        private const float ElementLabelWidth = 80f;
        private const float ElementLabelHeight = 20f;
        // Левый слот иконки сохраняет текст «Продолжить» по центру кнопки.
        private const float MainMenuIconSlotInset = 21f;
        private const float MainMenuIconSlotSize = 38f;
        private const float MainMenuLabelHorizontalInset = 62f;
        private const float MainMenuLabelVerticalInset = 4f;
        private const float MainMenuFlameIconSize = 33f;
        private static readonly Vector2 MainMenuFlameOpticalOffset = new Vector2(0.41f, -0.62f);
        private const float CheckpointStripHeight = 64;
        private const float CheckpointRetryWidth = 100;
        private const int CheckpointStripInset = 14;
        private static Dictionary<string, Sprite> _inkSprites;

        [MenuItem("VEILWARD/Rebuild Bridge Mission")]
        public static void RebuildBridgeMission()
            => RebuildCampaignMission(BattleEnvironmentBuilder.SaveBridgeEnvironment, LoadBridgeConfig);

        [MenuItem("VEILWARD/Rebuild Observatory Mission")]
        public static void RebuildObservatoryMission()
            => RebuildCampaignMission(BattleEnvironmentBuilder.SaveObservatoryEnvironment, LoadObservatoryConfig);

        [MenuItem("VEILWARD/Rebuild Wind Garden Mission")]
        public static void RebuildWindGardenMission()
            => RebuildCampaignMission(BattleEnvironmentBuilder.SaveWindGardenEnvironment, LoadWindGardenConfig);

        [MenuItem("VEILWARD/Rebuild Mist Terraces Mission")]
        public static void RebuildMistTerracesMission()
            => RebuildCampaignMission(BattleEnvironmentBuilder.SaveMistTerracesEnvironment, LoadMistTerracesConfig);

        [MenuItem("VEILWARD/Rebuild Moonlit Ruins Mission")]
        public static void RebuildMoonlitRuinsMission()
            => RebuildCampaignMission(BattleEnvironmentBuilder.SaveMoonlitRuinsEnvironment, LoadMoonlitRuinsConfig);

        [MenuItem("VEILWARD/Rebuild Storm Pass Mission")]
        public static void RebuildStormPassMission()
            => RebuildCampaignMission(BattleEnvironmentBuilder.SaveStormPassEnvironment, LoadStormPassConfig);

        [MenuItem("VEILWARD/Rebuild Sunken Archive Mission")]
        public static void RebuildSunkenArchiveMission()
            => RebuildCampaignMission(BattleEnvironmentBuilder.SaveSunkenArchiveEnvironment, LoadSunkenArchiveConfig);

        [MenuItem("VEILWARD/Rebuild Crimson Gate Mission")]
        public static void RebuildCrimsonGateMission()
            => RebuildCampaignMission(BattleEnvironmentBuilder.SaveCrimsonGateEnvironment, LoadCrimsonGateConfig);

        [MenuItem("VEILWARD/Rebuild Last Seal Mission")]
        public static void RebuildLastSealMission()
            => RebuildCampaignMission(BattleEnvironmentBuilder.SaveLastSealEnvironment, LoadLastSealConfig);

        private static void RebuildCampaignMission(System.Action<BattleScenarioConfig, Camera> build,
            System.Func<BattleScenarioConfig> loadConfig)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.OpenScene(BattleScenePath);
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            build(loadConfig(), Camera.main);
            BindMissionEnvironments(battle);
            var hud = Object.FindFirstObjectByType<BattlePlayerHud>();
            using (var serialized = new SerializedObject(hud))
            {
                var menuButton = (Button)serialized.FindProperty("resultMenu").objectReferenceValue;
                Bind(hud, ("resultRetry", AddResultRetry(menuButton)), ("resultNextMission", AddResultNextMission(menuButton)));
            }
            EditorSceneManager.SaveScene(scene);


        }

        private static BattleScenarioConfig LoadBridgeConfig() =>
            AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(BridgeConfigPath)
            ?? throw new InvalidOperationException("Missing bridge scenario.");

        private static BattleScenarioConfig LoadObservatoryConfig() =>
            AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(ObservatoryConfigPath)
            ?? throw new InvalidOperationException("Missing Observatory scenario.");

        private static BattleScenarioConfig LoadWindGardenConfig() =>
            AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(WindGardenConfigPath)
            ?? throw new InvalidOperationException("Missing Wind Garden scenario.");

        private static BattleScenarioConfig LoadMistTerracesConfig() =>
            AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(MistTerracesConfigPath)
            ?? throw new InvalidOperationException("Missing Mist Terraces scenario.");

        private static BattleScenarioConfig LoadMoonlitRuinsConfig() =>
            AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(MoonlitRuinsConfigPath)
            ?? throw new InvalidOperationException("Missing Moonlit Ruins scenario.");

        private static BattleScenarioConfig LoadStormPassConfig() =>
            AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(StormPassConfigPath)
            ?? throw new InvalidOperationException("Missing Storm Pass scenario.");

        private static BattleScenarioConfig LoadSunkenArchiveConfig() =>
            AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(SunkenArchiveConfigPath)
            ?? throw new InvalidOperationException("Missing Sunken Archive scenario.");

        private static BattleScenarioConfig LoadCrimsonGateConfig() =>
            AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(CrimsonGateConfigPath)
            ?? throw new InvalidOperationException("Missing Crimson Gate scenario.");

        private static BattleScenarioConfig LoadLastSealConfig() =>
            AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(LastSealConfigPath)
            ?? throw new InvalidOperationException("Missing The Last Seal scenario.");

        private static void BindMissionEnvironments(BattleSceneController battle)
        {
            var sanctuary = battle.gameObject.scene.GetRootGameObjects()
                .Single(root => root.name == BattleEnvironmentBuilder.RootName);
            var bridge = AssetDatabase.LoadAssetAtPath<GameObject>(BattleEnvironmentBuilder.BridgePrefabPath)
                ?? throw new InvalidOperationException("Rebuild Bridge Mission to create the bridge environment.");
            var observatory = AssetDatabase.LoadAssetAtPath<GameObject>(BattleEnvironmentBuilder.ObservatoryPrefabPath)
                ?? throw new InvalidOperationException("Rebuild Observatory Mission to create its environment.");
            var windGarden = AssetDatabase.LoadAssetAtPath<GameObject>(BattleEnvironmentBuilder.WindGardenPrefabPath)
                ?? throw new InvalidOperationException("Rebuild Wind Garden Mission to create its environment.");
            var mistTerraces = AssetDatabase.LoadAssetAtPath<GameObject>(BattleEnvironmentBuilder.MistTerracesPrefabPath)
                ?? throw new InvalidOperationException("Rebuild Mist Terraces Mission to create its environment.");
            var moonlitRuins = AssetDatabase.LoadAssetAtPath<GameObject>(BattleEnvironmentBuilder.MoonlitRuinsPrefabPath)
                ?? throw new InvalidOperationException("Rebuild Moonlit Ruins Mission to create its environment.");
            var stormPass = AssetDatabase.LoadAssetAtPath<GameObject>(BattleEnvironmentBuilder.StormPassPrefabPath)
                ?? throw new InvalidOperationException("Rebuild Storm Pass Mission to create its environment.");
            var sunkenArchive = AssetDatabase.LoadAssetAtPath<GameObject>(BattleEnvironmentBuilder.SunkenArchivePrefabPath)
                ?? throw new InvalidOperationException("Rebuild Sunken Archive Mission to create its environment.");
            var crimsonGate = AssetDatabase.LoadAssetAtPath<GameObject>(BattleEnvironmentBuilder.CrimsonGatePrefabPath)
                ?? throw new InvalidOperationException("Rebuild Crimson Gate Mission to create its environment.");
            var lastSeal = AssetDatabase.LoadAssetAtPath<GameObject>(BattleEnvironmentBuilder.LastSealPrefabPath)
                ?? throw new InvalidOperationException("Rebuild Last Seal Mission to create its environment.");
            Bind(battle, ("bridgeScenario", LoadBridgeConfig()), ("sanctuaryEnvironment", sanctuary), ("bridgeEnvironment", bridge),
                ("observatoryScenario", LoadObservatoryConfig()), ("observatoryEnvironment", observatory),
                ("windGardenScenario", LoadWindGardenConfig()), ("windGardenEnvironment", windGarden),
                ("mistTerracesScenario", LoadMistTerracesConfig()), ("mistTerracesEnvironment", mistTerraces),
                ("moonlitRuinsScenario", LoadMoonlitRuinsConfig()), ("moonlitRuinsEnvironment", moonlitRuins),
                ("stormPassScenario", LoadStormPassConfig()), ("stormPassEnvironment", stormPass),
                ("sunkenArchiveScenario", LoadSunkenArchiveConfig()), ("sunkenArchiveEnvironment", sunkenArchive),
                ("crimsonGateScenario", LoadCrimsonGateConfig()), ("crimsonGateEnvironment", crimsonGate),
                ("lastSealScenario", LoadLastSealConfig()), ("lastSealEnvironment", lastSeal));
        }

        [MenuItem("VEILWARD/Rebuild Player UI")]
        public static void RebuildPlayerUi()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            _inkSprites = null;
            var scene = EditorSceneManager.OpenScene(BattleScenePath);
            var battle = scene.GetRootGameObjects().Select(root => root.GetComponent<BattleSceneController>())
                .Single(component => component != null);
            var previous = scene.GetRootGameObjects().Single(root => root.GetComponent<BattlePlayerHud>() != null);
            var battleCamera = scene.GetRootGameObjects().Select(root => root.GetComponent<Camera>()).FirstOrDefault(c => c != null);
            if (battleCamera != null && battleCamera.GetComponent<AudioListener>() == null)
                battleCamera.gameObject.AddComponent<AudioListener>();
            foreach (var oldMusic in scene.GetRootGameObjects().Where(root => root.GetComponent<VeilwardMusicPlayer>() != null).ToArray())
                Object.DestroyImmediate(oldMusic);
            CreateMusicOwner(MusicTrack.Battle);
            var hud = CreateHud();
            BindPlayerUi(battle, hud);
            Object.DestroyImmediate(previous);
            ValidateRequiredReferences();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            BuildMainMenu();
        }

        [MenuItem("VEILWARD/Rebuild Campaign Menu")]
        private static void RebuildCampaignMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                BuildMainMenu();
        }

        public static void BuildMainMenu()
        {
            var scene = EditorSceneManager.OpenScene(MainMenuScenePath);
            var roots = scene.GetRootGameObjects();
            var camera = roots.Select(root => root.GetComponent<Camera>()).FirstOrDefault(component => component != null);
            if (camera == null)
            {
                camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
                camera.tag = "MainCamera";
                camera.transform.position = new Vector3(0, 1, -10);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Ink;
            }
            else if (camera.GetComponent<AudioListener>() == null)
            {
                camera.gameObject.AddComponent<AudioListener>();
            }

            var canvas = UiCanvas("Main Menu Canvas");
            var menuPage = SafeRoot(canvas, "Menu Page");
            CampaignBackdrop("Shrine Illustration", menuPage, "CampaignMenu.jpg", crop: true);
            var safe = SafeRoot(menuPage, "Menu Safe Area");
            var actions = Rect("Title and Actions", safe, Left, 28, 0, 330, 348);
            Decoration("Fox Crest", actions, Top, 0, -2, 55, 48, "FoxCrest");
            BindLocalizedLabel(DisplayLabel("Title", actions, Top, 0, -44, 330, 70, "", 60, Stone), "campaign.title");
            BindLocalizedLabel(Label("Subtitle", actions, Top, 0, -106, 320, 22, "", 14, Gilt, TextAnchor.MiddleCenter, true), "campaign.subtitle");

            var continueButton = LocalizedAction("Continue Button", actions, "campaign.continue", Top, 0, -140, 294, Primary, fontSize: 28);
            MainMenuButtonIcon(continueButton, VeilwardGlyph.Flame, Gilt, MainMenuFlameIconSize, MainMenuFlameOpticalOffset);
            continueButton.interactable = false;
            var campaignButton = LocalizedAction("Campaign Button", actions, "campaign.title_map", Top, 0, -207, 294, Secondary, fontSize: 28);
            var campaignSlot = CreateMainMenuIconSlot(campaignButton);
            Decoration("Symbol", campaignSlot, Center, 0, 1.49f, 34, 34, "Gate");
            ApplyMainMenuLabelInsets(campaignButton);
            var menuStars = StarTotal("Campaign Stars", actions, Top, 0, -267, 265);

            var checkpoint = Decoration("Checkpoint strip", actions, Top, 0, -296, 294, CheckpointStripHeight, "InkStrip").rectTransform;
            var status = Label("Status Text", checkpoint, Center, 0, 0, 0, 0, "", 14, Stone, TextAnchor.MiddleCenter);
            var retry = LocalizedAction("Retry Load Button", checkpoint, "action.retry", Right, -CheckpointStripInset, 0, CheckpointRetryWidth, Option);
            ConfigureMainMenuCheckpointLayout(checkpoint, status, retry);

            var mapPage = SafeRoot(canvas, "Campaign Map Page");
            var sky = Image("Campaign Sky Backdrop", mapPage, Center, 0, 0, 0, 0, Color.white, false);
            sky.sprite = CampaignMapSprite("MapSkyBackdrop");
            Stretch(sky.rectTransform);
            var mapSafe = SafeRoot(mapPage, "Campaign Safe Area");
            var mapView = BuildCampaignMap(mapSafe, menuPage, mapPage, campaignButton, menuStars, out var illustrationSafe);
            var musicSafe = AddMainMenuMusicUi(canvas, safe, actions);
            var guide = BuildTowerGuide(canvas, safe, out var guideSafe);
            ApplySafeRoots(canvas, safe, mapSafe, illustrationSafe, musicSafe, guideSafe);

            if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null) CreateEventSystem();
            var menu = roots.Select(root => root.GetComponent<MainMenuController>()).FirstOrDefault(component => component != null);
            if (menu == null) menu = new GameObject("Main Menu Controller").AddComponent<MainMenuController>();
            Bind(menu, ("continueButton", continueButton), ("statusText", status), ("retryButton", retry), ("campaignMap", mapView),
                ("guide", guide), ("settings", canvas.GetComponent<MusicSettingsPanel>()));
            InitializeCampaignMissions(menu);
            foreach (var root in roots)
            {
                if (root.GetComponent<Canvas>() != null || root.GetComponent<VeilwardMusicPlayer>() != null)
                    Object.DestroyImmediate(root);
            }
            CreateMusicOwner(MusicTrack.Menu);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static TowerGuide BuildTowerGuide(RectTransform canvas, RectTransform menuSafe,
            out RectTransform safe)
        {
            var open = LocalizedAction("Towers Button", menuSafe, "guide.menu", BottomRight, -14, 14, 124, Secondary, 60, 18);
            var overlay = Modal(canvas, "Tower Guide", out safe);
            overlay.GetComponent<Image>().color = new Color32(7, 17, 36, 192);
            CreateHorizontalBar(safe, "Guide Header", true, 60, new Color32(9, 17, 38, 220), new Color32(204, 169, 108, 155));
            var back = LocalizedAction("Guide Back", safe, "campaign.map_back", TopLeft, 6, 0, 100, Secondary, 60, 17);
            var title = DisplayLabel("Guide Title", safe, TopLeft, 116, -8, 202, 46, "", 24, Stone, TextAnchor.MiddleLeft);
            BindLocalizedLabel(title, "guide.title");
            var note = Label("Guide Note", safe, Top, 0, 0, 0, 46, "", 14, Muted, TextAnchor.MiddleRight);
            note.rectTransform.anchorMin = TopLeft;
            note.rectTransform.anchorMax = TopRight;
            note.rectTransform.offsetMin = new Vector2(322, -54);
            note.rectTransform.offsetMax = new Vector2(-12, -8);
            BindLocalizedLabel(note, "guide.note");

            var guide = canvas.gameObject.AddComponent<TowerGuide>();
            Bind(guide, ("overlay", overlay.gameObject), ("safe", safe), ("menu", menuSafe.gameObject.AddComponent<CanvasGroup>()),
                ("openButton", open), ("backButton", back), ("displayFont", title.font));
            using var data = new SerializedObject(guide);
            var portraits = data.FindProperty("portraits");
            var schools = new TowerGuideCatalog(AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(ConfigPath)).Schools;
            portraits.arraySize = schools.Count;
            for (int i = 0; i < schools.Count; i++)
            {
                var id = schools[i].Value;
                var entry = portraits.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("school").stringValue = id;
                var levels = entry.FindPropertyRelative("levels");
                levels.arraySize = Veilward.Domain.TowerArchetypeDefinition.RequiredLevelCount;
                for (int j = 0; j < levels.arraySize; j++)
                {
                    var file = InkBattleArtBuilder.Prefabs + char.ToUpperInvariant(id[0]) + id.Substring(1) + (j + 1) + ".prefab";
                    levels.GetArrayElementAtIndex(j).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(file)
                        ?? throw new InvalidOperationException(file);
                }
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            return guide;
        }

        private static void InitializeCampaignMissions(MainMenuController menu)
        {
            using var data = new SerializedObject(menu);
            var list = data.FindProperty("missions");
            // Верхний ряд слева направо (1–5), нижний ряд справа налево (6–10) в координатах Campaign Map Frame.
            var initial = new[]
            {
                (AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(ConfigPath), "mission.sanctuary", new Vector2(.144f, .608f)),
                (LoadBridgeConfig(), "mission.bridge", new Vector2(.316f, .608f)),
                (LoadObservatoryConfig(), "mission.observatory", new Vector2(.480f, .608f)),
                (LoadWindGardenConfig(), "mission.wind_garden", new Vector2(.646f, .608f)),
                (LoadMistTerracesConfig(), "mission.mist_terraces", new Vector2(.821f, .608f)),
                (LoadMoonlitRuinsConfig(), "mission.moonlit_ruins", new Vector2(.821f, .138f)),
                (LoadStormPassConfig(), "mission.storm_pass", new Vector2(.646f, .138f)),
                (LoadSunkenArchiveConfig(), "mission.sunken_archive", new Vector2(.480f, .138f)),
                (LoadCrimsonGateConfig(), "mission.crimson_gate", new Vector2(.316f, .138f)),
                (LoadLastSealConfig(), "mission.last_seal", new Vector2(.144f, .138f))
            };
            var existing = list.arraySize;
            if (existing >= initial.Length) return;
            list.arraySize = initial.Length;
            for (var index = existing; index < initial.Length; index++)
            {
                var (config, title, position) = initial[index];
                var entry = list.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("scenario").objectReferenceValue = config;
                entry.FindPropertyRelative("titleKey").stringValue = title;
                entry.FindPropertyRelative("mapPosition").vector2Value = position;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static CampaignMapView BuildCampaignMap(RectTransform safe, RectTransform menuPage, RectTransform mapPage,
            Button campaignButton, Text menuStars, out RectTransform illustrationSafe)
        {
            const float topBarHeight = 46f;
            const float bottomBarHeight = 62f;
            var barFill = new Color32(9, 17, 38, 236);
            var barLine = new Color32(204, 169, 108, 155);

            var stage = SafeRoot(safe, "Campaign Map Stage");
            stage.offsetMin = new Vector2(0, bottomBarHeight);
            stage.offsetMax = new Vector2(0, -topBarHeight);

            var mapFrame = Rect("Campaign Map Frame", stage, Center, 0, 0, 0, 0);
            Stretch(mapFrame);
            var islands = CampaignBackdrop("Floating Islands Illustration", mapFrame, "CampaignIslands.jpg", crop: false);
            var frameFitter = mapFrame.gameObject.AddComponent<AspectRatioFitter>();
            frameFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            frameFitter.aspectRatio = islands.sprite.rect.width / islands.sprite.rect.height;

            var route = SafeRoot(mapFrame, "Island Route").gameObject.AddComponent<CampaignRoute>();
            route.color = Gilt;
            route.raycastTarget = false;
            var node = BuildCampaignNode(mapFrame);

            var topBar = CreateHorizontalBar(safe, "Campaign Top Bar", isTop: true, topBarHeight, barFill, barLine);
            var back = CreateHeaderBackButton(safe, topBarHeight);
            var title = DisplayLabel("Campaign Title", topBar, Center, 0, 1, 240, 42, "", 31, Stone);
            BindLocalizedLabel(title, "campaign.title_map");
            var mapStars = MapStarCounter(topBar);

            var bottomBar = CreateHorizontalBar(safe, "Campaign Bottom Bar", isTop: false, bottomBarHeight, barFill, barLine);
            var details = Rect("Mission Details", bottomBar, Left, 12, 0, 290, 50);
            var name = DisplayLabel("Selected Mission Title", details, TopLeft, 0, -2, 290, 28, "", 23, Stone, TextAnchor.MiddleLeft);
            var metaRow = Rect("Selected Mission Meta", details, Vector2.zero, 0, 4, 290, 18);
            var metaLayout = metaRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            metaLayout.spacing = 12;
            metaLayout.childAlignment = TextAnchor.MiddleLeft;
            metaLayout.childControlWidth = true;
            metaLayout.childControlHeight = true;
            metaLayout.childForceExpandWidth = false;
            metaLayout.childForceExpandHeight = true;
            var missionNumber = DisplayLabel("Selected Mission Number", metaRow, Left, 0, 0, 0, 18, "", 15, Muted, TextAnchor.MiddleLeft);
            missionNumber.horizontalOverflow = HorizontalWrapMode.Overflow;
            var best = Label("Selected Mission Record", metaRow, Left, 0, 0, 0, 18, "", 13, Muted, TextAnchor.MiddleLeft, bold: true);
            best.horizontalOverflow = HorizontalWrapMode.Overflow;

            var illustration = CampaignPillButton("Campaign Illustration Button", bottomBar, "", Right, -150, 0, 188, 60,
                "MapPillOutline", fontSize: 19, useDisplayFont: true);
            illustration.interactable = false;
            var start = CampaignPillButton("Start Mission Button", bottomBar, "", Right, -12, 0, 128, 60,
                "MapPillPrimary", fontSize: 22, useDisplayFont: true);
            BindLocalizedLabel(start.GetComponentInChildren<Text>(true), "campaign.start");

            var errorBacking = Decoration("Mission Start Error", safe, Bottom, 0, bottomBarHeight + 8, 420, 40, "InkStrip");
            var error = Label("Mission Start Error Text", errorBacking.transform, Center, 0, 0, 396, 38, "", 14, Stone, TextAnchor.MiddleCenter);
            errorBacking.gameObject.SetActive(false);

            var illustrationPanel = Modal(mapPage, "Campaign Illustration", out illustrationSafe);
            var close = LocalizedAction("Close Campaign Illustration", illustrationSafe, "campaign.back",
                TopLeft, 18, -14, 108, Secondary, 60, 20);
            var illustrationTitle = DisplayLabel("Illustration Title", illustrationSafe, Top, 0, -8, 320, 60, "", 35, Stone);
            BindLocalizedLabel(illustrationTitle, "campaign.illustration.lantern_shrine");
            var artwork = Image("Lantern Shrine Artwork", illustrationSafe, Center, 0, 0, 0, 0, Color.white, false);
            artwork.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtPath + "MenuBackdrop.jpg")
                ?? throw new InvalidOperationException("Missing Lantern Shrine illustration.");
            artwork.preserveAspect = true;
            Stretch(artwork.rectTransform, new Vector2(18, 14), new Vector2(-18, -78));

            var displayFont = AssetDatabase.LoadAssetAtPath<Font>(UiArtPath + "CormorantGaramond-BoldItalic.ttf")
                ?? throw new InvalidOperationException("Missing UI display font.");
            var bodyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var view = safe.GetComponentInParent<Canvas>().gameObject.AddComponent<CampaignMapView>();
            Bind(view, ("menu", menuPage.gameObject), ("map", mapPage.gameObject), ("campaignButton", campaignButton),
                ("backButton", back), ("startButton", start), ("nodeTemplate", node), ("route", route),
                ("menuStars", menuStars), ("mapStars", mapStars), ("missionTitle", name), ("missionNumber", missionNumber),
                ("missionRecord", best), ("startError", error), ("startErrorPanel", errorBacking.gameObject),
                ("mapContent", safe.gameObject), ("illustrationButton", illustration),
                ("illustrationButtonLabel", illustration.GetComponentInChildren<Text>(true)),
                ("illustrationDisplayFont", displayFont), ("illustrationProgressFont", bodyFont),
                ("illustrationPanel", illustrationPanel.gameObject), ("closeIllustrationButton", close));
            mapPage.gameObject.SetActive(false);
            return view;
        }

        private static RectTransform CreateHorizontalBar(RectTransform parent, string name, bool isTop, float height,
            Color fillColor, Color lineColor)
        {
            var bar = CreateUiObject(name, parent).GetComponent<RectTransform>();
            bar.anchorMin = isTop ? new Vector2(0, 1) : Vector2.zero;
            bar.anchorMax = isTop ? Vector2.one : new Vector2(1, 0);
            bar.pivot = isTop ? Top : Bottom;
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(0, height);

            var fill = Image(name + " Fill", bar, Center, 0, 0, 0, 0, fillColor, false);
            Stretch(fill.rectTransform,
                isTop ? new Vector2(-240, 0) : new Vector2(-240, -120),
                isTop ? new Vector2(240, 120) : new Vector2(240, 0));

            var line = Image(name + " Hairline", bar, Center, 0, 0, 0, 0, lineColor, false);
            line.rectTransform.anchorMin = isTop ? Vector2.zero : new Vector2(0, 1);
            line.rectTransform.anchorMax = isTop ? new Vector2(1, 0) : Vector2.one;
            line.rectTransform.offsetMin = isTop ? new Vector2(-240, 0) : new Vector2(-240, -1.2f);
            line.rectTransform.offsetMax = isTop ? new Vector2(240, 1.2f) : new Vector2(240, 0);
            return bar;
        }

        private static Button CreateHeaderBackButton(RectTransform safe, float topBarHeight)
        {
            // Ненулевая альфа (1/255) не даёт CanvasRenderer отбросить raycast после повторного включения карты.
            var invisibleHit = new Color(1f, 1f, 1f, 1f / 255f);
            var hit = Image("Campaign Back Button", safe, TopLeft, 6, -2, 116, 60, invisibleHit, true);
            var button = hit.gameObject.AddComponent<VeilwardUiButton>();
            var label = DisplayLabel("Label", hit.transform, TopLeft, 8, 2, 104, topBarHeight, "", 20, Stone, TextAnchor.MiddleLeft);
            BindLocalizedLabel(label, "campaign.map_back");
            button.targetGraphic = hit;
            var colors = button.colors;
            colors.normalColor = invisibleHit;
            colors.highlightedColor = new Color(1f, .94f, .80f, .08f);
            colors.pressedColor = new Color(1f, .94f, .80f, .16f);
            colors.selectedColor = invisibleHit;
            colors.disabledColor = invisibleHit;
            colors.fadeDuration = .10f;
            button.colors = colors;
            Bind(button, ("face", label.rectTransform));
            return button;
        }

        private static Text MapStarCounter(RectTransform topBar)
        {
            var container = Rect("Map Stars Plate", topBar, Right, -12, 0, 118, 34);
            var layout = container.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6;
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            var icon = Label("Map Stars Icon", container, Center, 0, 0, 20, 30, "★", 19, Gilt, TextAnchor.MiddleCenter);
            icon.horizontalOverflow = HorizontalWrapMode.Overflow;
            var total = Label("Map Stars", container, Center, 0, 0, 88, 30, "", 18, Stone, TextAnchor.MiddleRight, bold: true);
            total.horizontalOverflow = HorizontalWrapMode.Overflow;
            return total;
        }

        private static Button CampaignPillButton(string name, Transform parent, string title, Vector2 anchor, float x, float y,
            float w, float h, string spriteName, int fontSize, bool useDisplayFont)
        {
            var image = Image(name, parent, anchor, x, y, w, h, Color.white, true);
            image.sprite = CampaignMapSprite(spriteName, new Vector4(48f, 0f, 48f, 0f), pixelsPerUnit: 200f);
            image.type = UnityEngine.UI.Image.Type.Sliced;
            var button = image.gameObject.AddComponent<VeilwardUiButton>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, .95f, .86f);
            colors.pressedColor = new Color(.78f, .74f, .70f);
            colors.selectedColor = new Color(1f, .90f, .76f);
            colors.disabledColor = new Color(.65f, .68f, .75f, .72f);
            colors.fadeDuration = .12f;
            button.colors = colors;
            var text = useDisplayFont
                ? DisplayLabel("Label", image.transform, Center, 0, 1, w, h, title, fontSize, Stone)
                : Label("Label", image.transform, Center, 0, 0, w, h, title, fontSize, Stone, TextAnchor.MiddleCenter, true);
            Stretch(text.rectTransform, new Vector2(14, 10), new Vector2(-14, -10));
            Bind(button, ("face", text.rectTransform));
            return button;
        }

        private static CampaignMapNode BuildCampaignNode(RectTransform parent)
        {
            var invisibleHit = new Color(1f, 1f, 1f, 1f / 255f);
            var target = Image("Mission Node Template", parent, Center, 0, 0, 60, 60, invisibleHit, true);
            var node = target.gameObject.AddComponent<CampaignMapNode>();
            var button = target.gameObject.AddComponent<Button>();

            var halo = Image("Selected Ring", target.transform, Center, 0, 0, 45, 45, Color.white, false);
            halo.sprite = CampaignMapSprite("MapNodeHalo");
            halo.preserveAspect = true;

            var disc = Image("Medallion", target.transform, Center, 0, 0, 34, 34, Color.white, false);
            disc.sprite = CampaignMapSprite("MapNodeFill");
            disc.preserveAspect = true;

            var border = Image("Medallion Border", target.transform, Center, 0, 0, 34, 34, Gilt, false);
            border.sprite = CampaignMapSprite("MapNodeBorder");
            border.preserveAspect = true;

            button.targetGraphic = target;
            var colors = button.colors;
            colors.normalColor = invisibleHit;
            colors.highlightedColor = invisibleHit;
            colors.pressedColor = invisibleHit;
            colors.selectedColor = invisibleHit;
            colors.disabledColor = invisibleHit;
            button.colors = colors;

            var number = Label("Mission Number", target.transform, Center, 0, 0, 32, 32, "", 17, Stone,
                TextAnchor.MiddleCenter, bold: true);
            number.horizontalOverflow = HorizontalWrapMode.Overflow;
            number.verticalOverflow = VerticalWrapMode.Overflow;
            number.gameObject.AddComponent<OpticalTextCentering>();
            var locked = Image("Mission Lock", target.transform, Center, 21, 0, 14, 14, Color.white, false);
            locked.sprite = CampaignMapSprite("MapLockSmall");
            locked.preserveAspect = true;

            var filledStar = CampaignMapSprite("MapStarFilled");
            var emptyStar = CampaignMapSprite("MapStarEmpty");
            var starsRoot = Rect("Mission Stars", target.transform, Center, 0, -23.5f, 40, 13);
            var starImages = new Image[3];
            for (var i = 0; i < 3; i++)
            {
                var star = Image($"Star {i + 1}", starsRoot, Center, (i - 1) * 13f, 0, 12, 12, Color.white, false);
                star.sprite = emptyStar;
                star.preserveAspect = true;
                starImages[i] = star;
            }

            Bind(node, ("button", button), ("medallion", disc), ("borderRing", border),
                ("selectedRing", halo.gameObject), ("lockIcon", locked.gameObject), ("number", number),
                ("starsRoot", starsRoot.gameObject), ("filledStarSprite", filledStar), ("emptyStarSprite", emptyStar));
            using (var serialized = new SerializedObject(node))
            {
                var array = serialized.FindProperty("starIcons");
                array.arraySize = starImages.Length;
                for (var i = 0; i < starImages.Length; i++)
                    array.GetArrayElementAtIndex(i).objectReferenceValue = starImages[i];
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            target.gameObject.SetActive(false);
            return node;
        }

        private static Sprite CampaignMapSprite(string name, Vector4 border = default, float pixelsPerUnit = 100f)
        {
            var path = CampaignMapUiPath + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path)
                ?? throw new InvalidOperationException("Missing campaign map UI sprite: " + path);
            if (importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single ||
                importer.npotScale != TextureImporterNPOTScale.None ||
                importer.mipmapEnabled ||
                !importer.alphaIsTransparency ||
                importer.spriteBorder != border ||
                Mathf.Abs(importer.spritePixelsPerUnit - pixelsPerUnit) > 0.01f)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.spriteBorder = border;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path)
                ?? throw new InvalidOperationException("Unable to load campaign map UI sprite: " + path);
        }

        private static Text StarTotal(string name, Transform parent, Vector2 anchor, float x, float y, float width)
        {
            var strip = Decoration(name + " Plate", parent, anchor, x, y, width, 33, "InkStrip");
            Label(name + " Icon", strip.transform, Left, 13, 0, 23, 30, "★", 22, Gilt, TextAnchor.MiddleCenter);
            return Label(name, strip.transform, Left, 38, 0, width - 49, 30, "", 15, Stone, bold: true);
        }

        private static Image CampaignBackdrop(string name, Transform parent, string file, bool crop)
        {
            var path = UiArtPath + file;
            var importer = (TextureImporter)AssetImporter.GetAtPath(path)
                ?? throw new InvalidOperationException("Missing campaign illustration: " + path);
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            var image = Image(name, parent, Center, 0, 0, 0, 0, Color.white, false);
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Stretch(image.rectTransform);
            if (!crop) return image;
            var fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = image.sprite.rect.width / image.sprite.rect.height;
            return image;
        }

        [MenuItem("VEILWARD/Rebuild Sanctuary Temple")]
        public static void RebuildSanctuaryTemple()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var battle = EditorSceneManager.OpenScene(BattleScenePath);
            var sanctuary = GameObject.Find(BattleEnvironmentBuilder.RootName);
            BattleEnvironmentBuilder.AddSanctuaryTemple(sanctuary.GetComponentInChildren<SealHeartView>().transform);
            EditorSceneManager.SaveScene(battle);
        }

        private static Button AddResultRetry(Button menuButton)
        {
            var result = menuButton.transform.parent;
            SetRect((RectTransform)menuButton.transform, BottomRight, new Vector2(-14, 11), new Vector2(156, 60));
            var existing = result.Find("Retry Battle Button");
            return existing != null ? existing.GetComponent<Button>() :
                LocalizedAction("Retry Battle Button", result, "action.retry", new Vector2(0, 0), 14, 11, 156, Primary, fontSize: 20);
        }

        private static Button AddResultNextMission(Button menuButton)
        {
            var result = menuButton.transform.parent;
            var existing = result.Find("Next Mission Button");
            var button = existing != null ? existing.GetComponent<Button>() :
                LocalizedAction("Next Mission Button", result, "action.next_mission", Bottom, 0, 77, 332, Primary, fontSize: 19);
            button.gameObject.SetActive(false);
            return button;
        }

        private static void ConfigureMainMenuCheckpointLayout(RectTransform strip, Text status, Button retry)
        {
            strip.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, CheckpointStripHeight);
            status.rectTransform.SetParent(strip, false);
            retry.transform.SetParent(strip, false);
            status.alignment = TextAnchor.MiddleCenter;
            SetRect((RectTransform)retry.transform, Right, new Vector2(-CheckpointStripInset, 0), new Vector2(CheckpointRetryWidth, 60));
            var retryLabel = retry.GetComponentInChildren<Text>(true);
            Stretch(retryLabel.rectTransform, new Vector2(5, 4), new Vector2(-5, -4));
            retry.gameObject.SetActive(false);

            var layout = strip.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(CheckpointStripInset, CheckpointStripInset, 2, 2);
            layout.spacing = 8;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            var statusSlot = status.gameObject.AddComponent<LayoutElement>();
            statusSlot.minWidth = 0;
            statusSlot.preferredWidth = 0;
            statusSlot.flexibleWidth = 1;

            var retrySlot = retry.gameObject.AddComponent<LayoutElement>();
            retrySlot.minWidth = retrySlot.preferredWidth = CheckpointRetryWidth;
            retrySlot.flexibleWidth = 0;
            LayoutRebuilder.ForceRebuildLayoutImmediate(strip);
        }

        private static HudReferences CreateHud()
        {
            var canvas = UiCanvas("HUD");
            var safe = SafeRoot(canvas, "Battle Safe Area");
            var stats = Card("Stats Panel", safe, TopLeft, 10, -10, 285, 46, "InkStrip");
            var heart = Metric(stats, "Heart", 17, 62, VeilwardGlyph.Heart);
            var gold = Metric(stats, "Gold", 91, 82, VeilwardGlyph.Gold);
            var wave = Metric(stats, "Wave", 178, 102, VeilwardGlyph.Wave);
            var phasePlate = Card("Phase Plate", safe, TopLeft, 304, -12, 128, 40, "PaperButton");
            var stage = DisplayLabel("Battle Phase", phasePlate, Center, 0, 0, 115, 35, "", 20, PaperText);
            var start = LocalizedAction("Start Wave Button", safe, "action.start_wave", TopRight, -78, -8, 137, Primary);
            var next = LocalizedAction("Next Wave Button", safe, "action.next_wave", TopRight, -78, -8, 137, Primary);
            next.gameObject.SetActive(false);
            var pause = Action("Pause Button", safe, "", TopRight, -10, -8, 60, Secondary);
            Icon("Pause Mark", pause.transform, Center, 0, 0, 44, VeilwardGlyph.Pause, PaperText);
            var speed = CreateBattleSpeedButton(safe);

            var boss = Card("Boss Panel", safe, TopLeft, 10, -60, 246, 52, "InkStrip");
            Decoration("Warden Mask", boss, Left, 6, 0, 44, 44, "Warden");
            var bossNotice = Label("Boss Notice", boss, TopLeft, 52, -9, 184, 34, "", 12, Stone, TextAnchor.UpperLeft, true);
            var bossHealth = Label("Boss Health", boss, TopLeft, 52, -22, 152, 16, "", 12, Stone, bold: true);
            var bossBar = ArtImage("Boss HP Bar", boss, Vector2.zero, 52, 9, 136, 7, "HealthTrack", false).rectTransform;
            var bossFill = Image("Boss HP Fill", bossBar, Center, 0, 0, 0, 0, Coral, false);
            Stretch(bossFill.rectTransform);
            boss.gameObject.SetActive(false);

            // Лис оставляет поле доступным, включая область под текстом.
            var foxBanner = Card("Opening Fox Panel", safe, TopLeft, 10, -60, 356, 58, "InkStrip");
            Decoration("Opening Fox Portrait", foxBanner, Left, 8, 0, 42, 40, "FoxCrest");
            var foxMessage = Label("Opening Fox Text", foxBanner, TopLeft, 56, -7, 248, 44,
                "", 14, Stone, TextAnchor.MiddleLeft);
            foxMessage.horizontalOverflow = HorizontalWrapMode.Wrap;
            foxMessage.verticalOverflow = VerticalWrapMode.Overflow;
            BindLocalizedLabel(Label("Opening Fox Close", foxBanner, TopRight, -8, -4, 18, 18, "", 14, Gilt,
                TextAnchor.MiddleCenter, bold: true), "common.dismiss_symbol");
            var foxHit = Image("Opening Fox Dismiss", foxBanner, Right, 0, 0, 60, 60, new Color32(0, 0, 0, 1), true);
            var foxDismiss = foxHit.gameObject.AddComponent<Button>();
            foxDismiss.targetGraphic = foxHit;
            foxDismiss.transition = Selectable.Transition.None;
            foxBanner.gameObject.SetActive(false);

            var build = Card("Placement Panel", safe, BottomRight, -10, 8, 730, 84, "InkStrip");
            var catalog = Rect("Tower Catalog", build, Left, 12, 0, 370, 62);
            var layout = catalog.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(60, 62);
            layout.spacing = new Vector2(2, 0);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 6;
            var template = Action("Catalog Button Template", catalog, "", Center, 0, 0, 60, Option, 62, 11);
            Icon("Symbol", template.transform, Center, 0, 0, 26, VeilwardGlyph.Flame, Gilt);
            Icon("Lock Badge", template.transform, Center, 0, 0, 12, VeilwardGlyph.Lock, Gilt).gameObject.SetActive(false);
            LayoutCatalogCard(template);
            AddCardSelection(template);
            template.gameObject.SetActive(false);
            Image("Catalog Divider", build, Left, 387, 0, 1, 53, new Color32(164, 120, 93, 150), false);
            var buildStats = Label("Build Stats", build, Left, 395, 0, 160, 74, "", 12, Stone);
            var confirm = LocalizedAction("Confirm Button", build, "action.build", Right, -94, 0, 78, Primary, fontSize: 13);
            var cancel = LocalizedAction("Cancel Button", build, "action.cancel", Right, -10, 0, 78, Secondary, fontSize: 13);
            build.gameObject.SetActive(false);

            var tower = Card("Tower Panel", safe, BottomRight, -10, 10, 353, 179);
            var towerStats = Label("Tower Stats", tower, TopLeft, 16, -15, 318, 91, "", 14, Stone, TextAnchor.UpperLeft);
            var closeTower = LocalizedAction("Close Tower Button", tower, "action.close", Vector2.zero, 10, 9, 73, Secondary, fontSize: 14);
            var upgrade = Action("Upgrade Button", tower, "", BottomRight, -10, 9, 126, Primary, fontSize: 14);
            var sell = Action("Sell Button", tower, "", BottomRight, -141, 9, 119, Secondary, fontSize: 14);
            tower.gameObject.SetActive(false);

            var inspector = Card("Enemy Inspector Panel", safe, Vector2.zero, 10, 10, 310, 241);
            var inspectorText = Label("Enemy Inspector Details", inspector, TopLeft, 13, -13, 284, 158, "", 14, Stone, TextAnchor.UpperLeft);
            var closeInspector = LocalizedAction("Close Inspector Button", inspector, "action.close", BottomRight, -10, 9, 100, Secondary);
            inspector.gameObject.SetActive(false);

            var abilityBegin = Action("Ability Button", safe, "", BottomRight, -10, 8, 104, "JadeButton", 84, 11);
            var hit = abilityBegin.image;
            hit.sprite = null;
            hit.color = Color.clear;
            hit.canvasRenderer.cullTransparentMesh = false;
            var seal = Decoration("Seal Medallion", abilityBegin.transform, Top, 0, -1, 56, 56, "Seal");
            Decoration("Seal Caption Paper", abilityBegin.transform, Bottom, 0, -2, 104, 44, "PaperButton");
            var sealLabel = abilityBegin.GetComponentInChildren<Text>();
            sealLabel.transform.SetAsLastSibling();
            sealLabel.color = PaperText;
            SetRect(sealLabel.rectTransform, Bottom, new Vector2(0, 4), new Vector2(98, 30));
            Bind(abilityBegin, ("stateGraphic", seal));
            var abilityFeedback = Card("Ability Feedback", safe, BottomRight, -10, 94, 240, 40, "InkStrip");
            var feedback = Label("Ability Feedback Text", abilityFeedback, Center, 0, 0, 217, 39, "", 14, Stone, TextAnchor.MiddleCenter);
            abilityFeedback.gameObject.SetActive(false);
            var ability = Card("Ability Panel", safe, BottomRight, -10, 10, 264, 132);
            var abilityStatus = Label("Ability Status", ability, TopLeft, 16, -13, 231, 44, "", 14, Stone, TextAnchor.UpperLeft);
            var abilityConfirm = LocalizedAction("Confirm Ability Button", ability, "ability.cast", Vector2.zero, 10, 8, 116, Primary);
            var abilityCancel = LocalizedAction("Cancel Ability Button", ability, "action.cancel", BottomRight, -10, 8, 116, Secondary);
            ability.gameObject.SetActive(false);

            var sellOverlay = Modal(canvas, "Sell Confirmation Panel", out var sellSafe);
            var sellCard = Dialogue("Sell Dialog", sellSafe, 346, 173);
            var sellLabel = Label("Sell Confirmation Label", sellCard, Top, 0, -18, 293, 72, "", 19, PaperText, TextAnchor.MiddleCenter, true);
            var confirmSell = LocalizedAction("Confirm Sell Button", sellCard, "action.sell_tower", BottomRight, -15, 12, 150, Primary);
            var cancelSell = LocalizedAction("Cancel Sell Button", sellCard, "action.keep_tower", Vector2.zero, 15, 12, 150, Secondary);

            var choiceOverlay = Modal(canvas, "Element Choice Overlay", out var choiceSafe);
            var choice = Dialogue("Element Choice Card", choiceSafe, 446, 242, -11);
            var choiceTitle = DisplayLabel("Choice Title", choice, Top, 0, -14, 372, 35, "", 31, PaperText);
            var choiceHelp = Label("Choice Help", choice, Top, 0, -51, 382, 29, "", 15, PaperMuted, TextAnchor.MiddleCenter);
            var choiceRow = Rect("Element Options", choice, Top, 0, -84, 412, 76);
            var choicesLayout = choiceRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            choicesLayout.spacing = 8;
            choicesLayout.childControlWidth = choicesLayout.childControlHeight = true;
            choicesLayout.childForceExpandWidth = true;
            var ids = new[] { "flame", "tide", "gale", "stone" };
            var glyphs = new[] { VeilwardGlyph.Flame, VeilwardGlyph.Tide, VeilwardGlyph.Gale, VeilwardGlyph.Stone };
            var options = new Button[ids.Length];
            for (var i = 0; i < ids.Length; i++)
            {
                options[i] = Action(ids[i], choiceRow, "", Center, 0, 0, 96, Option, 76, 14);
                Icon("Symbol", options[i].transform, Center, 0, 0, 34, glyphs[i], Gilt);
                LayoutElementCard(options[i]);
                AddCardSelection(options[i]);
            }
            var choiceMenu = LocalizedAction("Choice Menu Button", choice, "action.main_menu", Vector2.zero, 15, 12, 124, Secondary);
            var cancelChoice = LocalizedAction("Cancel Element Button", choice, "action.clear", Bottom, 0, 12, 96, Secondary);
            var confirmChoice = LocalizedAction("Confirm Element Button", choice, "action.unlock", BottomRight, -15, 12, 124, Primary);

            var resultOverlay = Modal(canvas, "Battle Result Overlay", out var resultSafe);
            var result = Dialogue("Battle Result", resultSafe, 360, 258, -14);
            Icon("Result Seal", result, Top, 0, -8, 50, VeilwardGlyph.Seal, Gilt);
            var resultTitle = DisplayLabel("Result Title", result, Top, 0, -57, 326, 43, "", 42, PaperText);
            var resultDetails = Label("Result Details", result, Top, 0, -101, 326, 58, "", 16, PaperText, TextAnchor.MiddleCenter);
            var resultSave = Label("Result Save Status", result, Top, 0, -160, 326, 21, "", 14, PaperMuted, TextAnchor.MiddleCenter);
            var resultMenu = LocalizedAction("Result Menu Button", result, "action.main_menu", Bottom, 0, 11, 181, Primary);
            ButtonDecoration(resultMenu, "Gate", 28, 15);
            var resultRetry = AddResultRetry(resultMenu);
            var resultNextMission = AddResultNextMission(resultMenu);

            var warningSafe = SafeRoot(canvas, "Save Warning Safe Area");
            var warning = Card("Save Warning", warningSafe, TopRight, -82, -78, 270, 72);
            var saveStatus = Label("Save Warning Text", warning, Left, 14, 0, 147, 61, "", 13, Coral);
            var retrySave = LocalizedAction("Retry Save Button", warning, "action.retry_save", Right, -8, 0, 96, Secondary, fontSize: 14);
            warning.gameObject.SetActive(false);

            var diagnostics = Card("Battle Diagnostics", safe, TopLeft, 10, -78, 300, 259);
            var diagnosticStats = Label("Stats", diagnostics, TopLeft, 12, -8, 276, 152, "", 14, Stone, TextAnchor.UpperLeft);
            var reaction = Label("Reaction Summary", diagnostics, TopLeft, 12, -164, 276, 44, "", 14, Gilt, TextAnchor.UpperLeft);
            var saveDiagnostics = Label("Save Status", diagnostics, TopLeft, 12, -212, 276, 39, "", 14, Muted, TextAnchor.UpperLeft);
            diagnostics.gameObject.SetActive(false);

            var pauseOverlay = Modal(canvas, "Pause Overlay", out var pauseSafe);
            var pauseCard = Dialogue("Pause Dialog", pauseSafe, 556, 360);
            BindLocalizedLabel(DisplayLabel("Paused Label", pauseCard, Top, 0, -14, 270, 52, "", 49, PaperText), "pause.title");
            var resume = LocalizedAction("Resume Button", pauseCard, "action.resume", TopLeft, 16, -74, 186, Primary, fontSize: 20);
            ButtonIcon(resume, VeilwardGlyph.Flame, Gilt, 30, 14);
            var menu = LocalizedAction("Main Menu Button", pauseCard, "action.main_menu", TopRight, -16, -74, 186, Secondary, fontSize: 20);
            ButtonDecoration(menu, "Gate", 28, 12);
            AddPauseMusicControls(pauseCard);
            var pauseSave = Label("Pause Save Status", pauseCard, Bottom, 0, 14, 376, 28, "", 13, PaperMuted, TextAnchor.MiddleCenter);

            ApplySafeRoots(canvas, safe, sellSafe, choiceSafe, resultSafe, warningSafe, pauseSafe);
            var playerHud = canvas.gameObject.AddComponent<BattlePlayerHud>();
            Bind(playerHud, ("heart", heart), ("gold", gold), ("wave", wave), ("phase", stage),
                ("result", resultOverlay.gameObject), ("resultTitle", resultTitle), ("resultDetails", resultDetails),
                ("resultSave", resultSave), ("saveWarning", warning.gameObject), ("saveStatus", saveStatus),
                ("pauseSave", pauseSave), ("diagnostics", diagnostics.gameObject), ("startWave", start), ("nextWave", next),
                ("retrySave", retrySave), ("resultMenu", resultMenu), ("resultRetry", resultRetry),
                ("resultNextMission", resultNextMission), ("choiceMenu", choiceMenu),
                ("speedButton", speed), ("speedLabel", speed.GetComponentInChildren<Text>()));
            BuildTutorialUi(playerHud, pauseCard);

            return new HudReferences
            {
                PlayerHud = playerHud,
                BossPanel = boss.gameObject, BossNotice = bossNotice, BossHealth = bossHealth, BossFill = bossFill,
                OpeningFoxPanel = foxBanner.gameObject, OpeningFoxText = foxMessage, OpeningFoxDismiss = foxDismiss,
                AbilityBegin = abilityBegin, AbilityConfirm = abilityConfirm, AbilityCancel = abilityCancel,
                AbilityPanel = ability.gameObject, AbilityStatus = abilityStatus, AbilityFeedback = feedback,
                ChoicePanel = choiceOverlay.gameObject, ChoiceSafeArea = choiceSafe, ChoiceTitle = choiceTitle,
                ProgressionSummary = choiceHelp, ChoiceOptions = options, ConfirmChoice = confirmChoice,
                CancelChoice = cancelChoice, RetrySave = retrySave, MainMenuButton = menu,
                InspectorPanel = inspector.gameObject, InspectorText = inspectorText, CloseInspectorButton = closeInspector,
                ReactionSummaryText = reaction, StatsText = diagnosticStats, SaveStatusText = saveDiagnostics,
                CatalogRoot = catalog, CatalogButtonTemplate = template, BuildStatsText = buildStats,
                SellConfirmationText = sellLabel, ConfirmationPanel = build.gameObject, ConfirmButton = confirm, CancelButton = cancel,
                StartWaveButton = start, NextWaveButton = next, PauseButton = pause, PauseOverlay = pauseOverlay.gameObject, ResumeButton = resume,
                TowerPanel = tower.gameObject, TowerStatsText = towerStats, UpgradeButton = upgrade, SellButton = sell, CloseTowerButton = closeTower,
                SellConfirmationPanel = sellOverlay.gameObject, ConfirmSellButton = confirmSell, CancelSellButton = cancelSell
            };
        }

        private static void BuildTutorialUi(BattlePlayerHud hud, RectTransform pauseCard)
        {
            var reactions = LocalizedAction("Reactions Button", pauseCard, "tutorial.reactions",
                TopLeft, 16, -242, 123, Secondary, fontSize: 17);
            var tutorial = Action("Tutorial Action Button", pauseCard, "", TopRight, -16, -242, 123, Secondary, fontSize: 17);

            var help = Dialogue("Reactions Dialog", (RectTransform)pauseCard.parent, 428, 288);
            BindLocalizedLabel(DisplayLabel("Reactions Title", help, Top, 0, -15, 350, 42,
                "", 34, PaperText), "tutorial.reactions");
            BindLocalizedLabel(Label("Steam Guide", help, TopLeft, 22, -64, 384, 55,
                "", 16, PaperText, TextAnchor.UpperLeft), "tutorial.steam");
            BindLocalizedLabel(Label("Storm Guide", help, TopLeft, 22, -122, 384, 55,
                "", 16, PaperText, TextAnchor.UpperLeft), "tutorial.storm");
            BindLocalizedLabel(Label("Reaction Rules", help, TopLeft, 22, -180, 384, 39,
                "", 14, PaperMuted, TextAnchor.UpperLeft), "tutorial.reaction_rules");
            var close = LocalizedAction("Close Reactions Button", help, "tutorial.close", Bottom, 0, 8, 186, Primary,
                fontSize: 17);
            help.gameObject.SetActive(false);
            tutorial.gameObject.SetActive(false);
            Bind(hud, ("pauseDialog", pauseCard.gameObject), ("reactionsDialog", help.gameObject),
                ("tutorialButton", tutorial), ("reactionsButton", reactions), ("closeReactionsButton", close));
        }

        private static Button CreateBattleSpeedButton(Transform safe)
        {
            var button = Action("Battle Speed Button", safe, "", TopRight, -10, -76, 64, Secondary);
            button.GetComponentInChildren<Text>().fontSize = 26;
            return button;
        }

        private static void AddBossBadges(BossHudController boss, EnemyInspectorController inspector, RectTransform panel)
        {
            var first = Image("Boss Badge 1", panel, TopLeft, 191, -15, 24, 24, Color.white, false);
            var second = Image("Boss Badge 2", panel, TopLeft, 217, -15, 24, 24, Color.white, false);
            var hit = Image("Inspect Warden", panel, TopLeft, 0, 0, panel.rect.width, 60, Color.clear, true);
            var button = hit.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            button.interactable = false;
            Bind(boss, ("inspector", inspector), ("inspectButton", button));
            BindStatusBadges(boss, first, second);
        }

        private static void BindStatusBadges(Component view, Image first, Image second)
        {
            first.enabled = second.enabled = false;
            using var data = new SerializedObject(view);
            var pair = data.FindProperty("badges");
            pair.FindPropertyRelative("firstSlot").objectReferenceValue = first;
            pair.FindPropertyRelative("secondSlot").objectReferenceValue = second;
            foreach (var name in new[] { "Burn", "Wet", "Gust", "Crack", "Fracture", "Steam", "Storm" })
                pair.FindPropertyRelative(name.ToLowerInvariant()).objectReferenceValue = SpriteFor(name + "Badge");
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Text Metric(Transform parent, string name, float x, float width, VeilwardGlyph glyph)
        {
            Icon(name + " Icon", parent, Left, x, 0, 33, glyph, Color.white);
            return Label(name + " Value", parent, Left, x + 36, 0, width - 31, 34, "", 22, Stone, bold: true);
        }

        private static RectTransform UiCanvas(string name)
        {
            var obj = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            obj.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = obj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referenceResolution = new Vector2(740, 400);
            return (RectTransform)obj.transform;
        }

        private static RectTransform SafeRoot(Transform parent, string name)
        {
            var root = Rect(name, parent, Center, 0, 0, 0, 0);
            Stretch(root);
            return root;
        }

        private static void ApplySafeRoots(RectTransform canvas, params RectTransform[] roots)
        {
            var area = canvas.gameObject.AddComponent<BattleHudSafeArea>();
            var serialized = new SerializedObject(area);
            var property = serialized.FindProperty("safeRoots");
            property.arraySize = roots.Length;
            for (var i = 0; i < roots.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = roots[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RectTransform Modal(Transform canvas, string name, out RectTransform safe)
        {
            var dim = Image(name, canvas, Center, 0, 0, 0, 0, new Color32(12, 16, 27, 194), true).rectTransform;
            Stretch(dim);
            safe = SafeRoot(dim, name + " Safe Area");
            dim.gameObject.SetActive(false);
            return dim;
        }

        private static RectTransform Card(string name, Transform parent, Vector2 anchor, float x, float y,
            float w, float h, string face = "InkCard") =>
            ArtImage(name, parent, anchor, x, y, w, h, face, true).rectTransform;

        private static RectTransform Dialogue(string name, Transform parent, float w, float h, float y = 0)
        {
            var card = Card(name, parent, Center, 0, y, w, h, "PaperCard");
            Decoration("Blossom Branch", card, TopLeft, -17, 12, 68, 68, "Blossom")
                .rectTransform.localEulerAngles = new Vector3(0, 0, 15);
            return card;
        }

        private static Button LocalizedAction(string name, Transform parent, string key, Vector2 anchor, float x, float y,
            float w, string face, float h = 60, int fontSize = 16)
        {
            var button = Action(name, parent, "", anchor, x, y, w, face, h, fontSize);
            BindLocalizedLabel(button.GetComponentInChildren<Text>(true), key);
            return button;
        }

        private static void BindLocalizedLabel(Text label, string key)
        {
            var binding = label.gameObject.AddComponent<LocalizedUiLabel>();
            using var serialized = new SerializedObject(binding);
            serialized.FindProperty("key").stringValue = key;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            label.text = string.Empty;
        }

        private static Button Action(string name, Transform parent, string title, Vector2 anchor, float x, float y,
            float w, string face, float h = 60, int fontSize = 16)
        {
            var image = ArtImage(name, parent, anchor, x, y, w, h, face, true);
            var button = image.gameObject.AddComponent<VeilwardUiButton>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, .94f, .83f);
            colors.pressedColor = new Color(.75f, .71f, .67f);
            colors.selectedColor = new Color(1f, .86f, .68f);
            colors.disabledColor = face == Secondary ? new Color(.74f, .7f, .68f) : new Color(.48f, .52f, .58f);
            colors.fadeDuration = .12f;
            button.colors = colors;
            var textColor = face == Secondary ? PaperText : Stone;
            var text = fontSize >= 20
                ? DisplayLabel("Label", image.transform, Center, 0, 0, w, h, title, fontSize, textColor)
                : Label("Label", image.transform, Center, 0, 0, w, h, title, fontSize, textColor, TextAnchor.MiddleCenter, true);
            Stretch(text.rectTransform, new Vector2(9, 4), new Vector2(-9, -4));
            Bind(button, ("face", text.rectTransform));
            return button;
        }

        private static void MainMenuButtonIcon(Button button, VeilwardGlyph glyph, Color color, float size, Vector2 opticalOffset)
        {
            var slot = CreateMainMenuIconSlot(button);
            Icon("Symbol", slot, Center, opticalOffset.x, opticalOffset.y, size, glyph, color);
            ApplyMainMenuLabelInsets(button);
        }

        private static RectTransform CreateMainMenuIconSlot(Button button) =>
            Rect("Icon Slot", button.transform, Left, MainMenuIconSlotInset, 0, MainMenuIconSlotSize, MainMenuIconSlotSize);

        private static void ApplyMainMenuLabelInsets(Button button)
        {
            var label = button.GetComponentInChildren<Text>();
            Stretch(label.rectTransform,
                new Vector2(MainMenuLabelHorizontalInset, MainMenuLabelVerticalInset),
                new Vector2(-MainMenuLabelHorizontalInset, -MainMenuLabelVerticalInset));
        }

        private static void ButtonDecoration(Button button, string artwork, float size, float inset)
        {
            Decoration("Symbol", button.transform, Left, inset, 0, size, size, artwork);
            var label = button.GetComponentInChildren<Text>();
            Stretch(label.rectTransform, new Vector2(size + inset + 4, 4), new Vector2(-9, -4));
        }

        private static void ButtonIcon(Button button, VeilwardGlyph glyph, Color color, float size, float inset)
        {
            Icon("Symbol", button.transform, Left, inset, 0, size, glyph, color);
            var label = button.GetComponentInChildren<Text>();
            Stretch(label.rectTransform, new Vector2(size + inset + 4, 2), new Vector2(-8, -2));
        }

        private static void LayoutCatalogCard(Button button)
        {
            var label = button.GetComponentInChildren<Text>(true);
            var glyph = (RectTransform)button.transform.Find("Symbol");
            var lockBadge = (RectTransform)button.transform.Find("Lock Badge");
            SetRect(glyph, Center, new Vector2(0, 6), new Vector2(26, 26));
            SetRect(label.rectTransform, Center, new Vector2(0, -16), new Vector2(48, 14));
            SetRect(lockBadge, Center, new Vector2(19.5f, 17), new Vector2(12, 12));
            Bind(button, ("face", null));
        }

        private static void LayoutElementCard(Button button)
        {
            var label = button.GetComponentInChildren<Text>(true);
            var glyph = button.GetComponentInChildren<VeilwardUiGlyph>(true).rectTransform;
            var content = Rect("Element Content", button.transform, Center, 0, 0,
                ElementLabelWidth, ElementIconSlotHeight + ElementLabelHeight);
            var slot = Rect("Icon Slot", content, Center, 0, ElementLabelHeight * .5f,
                ElementIconSlotWidth, ElementIconSlotHeight);
            glyph.SetParent(slot, false);
            SetRect(glyph, Center, Vector2.zero, new Vector2(34, 34));
            label.rectTransform.SetParent(content, false);
            SetRect(label.rectTransform, Center, new Vector2(0, -ElementIconSlotHeight * .5f),
                new Vector2(ElementLabelWidth, ElementLabelHeight));
            Bind(button, ("face", null));
        }

        private static void AddCardSelection(Button button)
        {
            var selection = button.gameObject.AddComponent<Outline>();
            selection.effectColor = Gilt;
            selection.effectDistance = new Vector2(1.5f, -1.5f);
            selection.enabled = false;
        }

        private static VeilwardUiGlyph Icon(string name, Transform parent, Vector2 anchor, float x, float y, float size,
            VeilwardGlyph kind, Color color)
        {
            var rect = Rect(name, parent, anchor, x, y, size, size);
            rect.gameObject.AddComponent<CanvasRenderer>();
            var icon = rect.gameObject.AddComponent<VeilwardUiGlyph>();
            icon.Glyph = kind;
            icon.color = color;
            icon.raycastTarget = false;
            using var data = new SerializedObject(icon);
            var array = data.FindProperty("artwork");
            var kinds = (VeilwardGlyph[])Enum.GetValues(typeof(VeilwardGlyph));
            array.arraySize = kinds.Length;
            foreach (var glyph in kinds)
                array.GetArrayElementAtIndex((int)glyph).objectReferenceValue = SpriteFor(glyph.ToString());
            data.ApplyModifiedPropertiesWithoutUndo();
            return icon;
        }

        private static Sprite SpriteFor(string name)
        {
            _inkSprites ??= AssetDatabase.LoadAllAssetsAtPath(UiArtPath + "InkUi.png").OfType<Sprite>()
                .ToDictionary(sprite => sprite.name);
            return _inkSprites.TryGetValue(name, out var sprite)
                ? sprite : throw new InvalidOperationException("Missing UI artwork: " + name);
        }

        private static Image Decoration(string name, Transform parent, Vector2 anchor, float x, float y, float w, float h,
            string artwork) => ArtImage(name, parent, anchor, x, y, w, h, artwork, false);

        private static Image ArtImage(string name, Transform parent, Vector2 anchor, float x, float y, float w, float h,
            string artwork, bool hit)
        {
            var image = Image(name, parent, anchor, x, y, w, h, Color.white, hit);
            image.sprite = SpriteFor(artwork);
            if (image.sprite.border != Vector4.zero) image.type = UnityEngine.UI.Image.Type.Sliced;
            else image.preserveAspect = true;
            return image;
        }

        private static Image Image(string name, Transform parent, Vector2 anchor, float x, float y, float w, float h, Color color, bool hit)
        {
            var image = Rect(name, parent, anchor, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = hit;
            return image;
        }

        private static Text Label(string name, Transform parent, Vector2 anchor, float x, float y, float w, float h,
            string label, int size, Color color, TextAnchor alignment = TextAnchor.MiddleLeft, bool bold = false)
        {
            var text = CreateText(name, parent, size, alignment);
            SetRect(text.rectTransform, anchor, new Vector2(x, y), new Vector2(w, h));
            text.text = label;
            text.color = color;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.raycastTarget = false;
            return text;
        }

        private static Text DisplayLabel(string name, Transform parent, Vector2 anchor, float x, float y, float w,
            float h, string label, int size, Color color, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var text = Label(name, parent, anchor, x, y, w, h, label, size, color, alignment);
            text.font = AssetDatabase.LoadAssetAtPath<Font>(UiArtPath + "CormorantGaramond-BoldItalic.ttf")
                ?? throw new InvalidOperationException("Missing UI display font.");
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, float x, float y, float w, float h)
        {
            var rect = CreateUiObject(name, parent).GetComponent<RectTransform>();
            SetRect(rect, anchor, new Vector2(x, y), new Vector2(w, h));
            return rect;
        }

        private static void Stretch(RectTransform rect, Vector2 min = default, Vector2 max = default)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = min;
            rect.offsetMax = max;
        }

        private static void Bind(Component component, params (string field, Object value)[] fields)
        {
            using var data = new SerializedObject(component);
            foreach (var (field, value) in fields) data.FindProperty(field).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
