using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Veilward.Presentation;
using Veilward.Infrastructure;

namespace Veilward.Editor
{
    public static class BattleAssetValidator
    {
        private const string BattleScenePath = "Assets/_Game/Scenes/Battle.unity";
        private const string MainMenuScenePath = "Assets/_Game/Scenes/MainMenu.unity";
        private const string ConfigPath = "Assets/_Game/Configs/EightWaveAbilityBossV3.asset";
        private const string ObservatoryConfigPath = "Assets/_Game/Configs/Observatory.asset";
        private const string EnemyPrefabPath = "Assets/_Game/Prefabs/Shade.prefab";
        private const string TowerPrefabPath = "Assets/_Game/Prefabs/TestTower.prefab";

        public static IReadOnlyList<string> ValidateSavedBattle()
        {
            var errors = new List<string>();
            var scene = SceneManager.GetSceneByPath(BattleScenePath);
            var openedByValidator = !scene.IsValid() || !scene.isLoaded;
            try
            {
                if (openedByValidator)
                {
                    scene = EditorSceneManager.OpenScene(BattleScenePath, OpenSceneMode.Additive);
                }

                ValidateScene(scene, errors);
            }
            finally
            {
                if (openedByValidator && scene.IsValid() && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }

            return errors;
        }

        public static IReadOnlyList<string> ValidateSavedMainMenu()
        {
            var errors = new List<string>();
            var scene = SceneManager.GetSceneByPath(MainMenuScenePath);
            var openedByValidator = !scene.IsValid() || !scene.isLoaded;
            try
            {
                if (openedByValidator)
                {
                    scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Additive);
                }

                var roots = scene.GetRootGameObjects();
                foreach (var root in roots)
                {
                    ValidateMissingScripts(root, $"Main Menu {root.name}", errors);
                }

                var menus = FindComponents<MainMenuController>(roots);
                if (menus.Count != 1)
                {
                    errors.Add($"Main Menu must contain exactly one MainMenuController; found {menus.Count}.");
                }
                else
                {
                    RequireReferences(menus[0], new[] { "continueButton", "statusText", "retryButton", "campaignMap", "guide", "settings" }, errors);
                    var guides = FindComponents<TowerGuide>(roots);
                    if (guides.Count != 1) errors.Add("Main Menu requires exactly one tower guide.");
                    else RequireReferences(guides[0], new[] { "overlay", "safe", "menu", "openButton", "backButton", "displayFont" }, errors);
                    using var data = new SerializedObject(menus[0]);
                    var missions = data.FindProperty("missions");
                    if (missions.arraySize != CampaignCatalog.MissionCount)
                        errors.Add("Main Menu requires all missions from the campaign catalog.");
                    var positions = new HashSet<Vector2>();
                    for (var index = 0; index < missions.arraySize; index++)
                    {
                        var mission = missions.GetArrayElementAtIndex(index);
                        var scenario = mission.FindPropertyRelative("scenario").objectReferenceValue;
                        if (scenario is not BattleScenarioConfig config ||
                            CampaignCatalog.MissionIndex(config.ScenarioContentId) != index)
                            errors.Add($"Campaign mission {index + 1} does not match the catalog order.");
                        if (index == 0) RequireProductionContent(scenario, errors);
                        if (index < 3)
                        {
                            var expected = index switch { 0 => ConfigPath, 1 => "Assets/_Game/Configs/BridgeBetweenIslandsV2.asset", _ => ObservatoryConfigPath };
                            RequireAssetPath(scenario, expected, $"Campaign mission {index + 1}", errors);
                        }
                        var position = mission.FindPropertyRelative("mapPosition").vector2Value;
                        if (position.x is < .06f or > .94f || position.y is < .09f or > .75f || !positions.Add(position))
                            errors.Add($"Campaign mission {index + 1} needs a unique map position in the playable area.");
                        if (string.IsNullOrWhiteSpace(mission.FindPropertyRelative("titleKey").stringValue))
                            errors.Add($"Campaign mission {index + 1} needs a localized title.");
                    }

                    var maps = FindComponents<CampaignMapView>(roots);
                    if (maps.Count != 1) errors.Add("Main Menu requires exactly one campaign map.");
                    else
                    {
                        var mapRefs = RequireReferences(maps[0], new[] { "menu", "map", "campaignButton", "backButton", "startButton",
                            "nodeTemplate", "route", "menuStars", "mapStars", "missionTitle", "missionNumber", "missionRecord",
                            "startError", "startErrorPanel", "mapContent", "illustrationButton", "illustrationButtonLabel",
                            "illustrationDisplayFont", "illustrationProgressFont", "illustrationPanel", "closeIllustrationButton" }, errors);
                        if (mapRefs["nodeTemplate"] is CampaignMapNode template)
                        {
                            var nodeRefs = RequireReferences(template, new[] { "button", "medallion", "borderRing", "selectedRing",
                                "lockIcon", "number", "starsRoot", "filledStarSprite", "emptyStarSprite" }, errors);
                            if (nodeRefs["number"] is UnityEngine.UI.Text numberText)
                            {
                                if (numberText.fontStyle == FontStyle.Italic || numberText.fontStyle == FontStyle.BoldAndItalic)
                                    errors.Add("CampaignMapNode number must use an upright font style.");
                                if (numberText.font != null && numberText.font.name.IndexOf("Italic", StringComparison.OrdinalIgnoreCase) >= 0)
                                    errors.Add("CampaignMapNode number must use upright lining numerals.");
                                if (numberText.GetComponent<OpticalTextCentering>() == null)
                                    errors.Add("CampaignMapNode number requires OpticalTextCentering.");
                            }
                            using var nodeData = new SerializedObject(template);
                            var starIcons = nodeData.FindProperty("starIcons");
                            if (starIcons == null || starIcons.arraySize != 3)
                                errors.Add("CampaignMapNode requires three star icon slots.");
                            else
                                for (var i = 0; i < starIcons.arraySize; i++)
                                    if (starIcons.GetArrayElementAtIndex(i).objectReferenceValue == null)
                                        errors.Add($"CampaignMapNode starIcons[{i}] is missing.");
                        }
                    }
                }

                var canvases = FindComponents<Canvas>(roots);
                var raycasters = FindComponents<UnityEngine.UI.GraphicRaycaster>(roots);
                var eventSystems = FindComponents<UnityEngine.EventSystems.EventSystem>(roots);
                if (canvases.Count != 1 || raycasters.Count != 1 || eventSystems.Count != 1)
                {
                    errors.Add("Main Menu requires exactly one Canvas, GraphicRaycaster and EventSystem.");
                }

                if (canvases.Count == 1)
                {
                    var scaler = canvases[0].GetComponent<UnityEngine.UI.CanvasScaler>();
                    if (scaler == null || scaler.referenceResolution != new Vector2(740, 400) ||
                        scaler.screenMatchMode != UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand)
                        errors.Add("Main Menu requires the adaptive 740x400 reference.");
                    if (canvases[0].GetComponent<BattleHudSafeArea>() == null)
                        errors.Add("Main Menu requires a safe area.");
                }

                ValidateSceneAudio(roots, "Main Menu", MusicTrack.Menu, requireModalPanel: true, errors);
            }
            finally
            {
                if (openedByValidator && scene.IsValid() && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }

            return errors;
        }

        private static void ValidateScene(Scene scene, List<string> errors)
        {
            var roots = scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                ValidateMissingScripts(root, $"Scene {root.name}", errors);
            }

            var controllers = FindComponents<BattleSceneController>(roots);
            if (controllers.Count != 1)
            {
                errors.Add($"Battle must contain exactly one BattleSceneController; found {controllers.Count}.");
            }

            var placements = FindComponents<BattlePlacementController>(roots);
            if (placements.Count != 1)
            {
                errors.Add($"Battle must contain exactly one BattlePlacementController; found {placements.Count}.");
            }

            var pauses = FindComponents<BattlePauseController>(roots);
            if (pauses.Count != 1)
            {
                errors.Add($"Battle must contain exactly one BattlePauseController; found {pauses.Count}.");
            }

            if (controllers.Count == 1)
            {
                ValidateBattleController(controllers[0], errors);
            }

            if (placements.Count == 1)
            {
                RequireReferences(
                    placements[0],
                    new[]
                    {
                        "catalogRoot", "catalogButtonTemplate", "buildStatsText", "sellConfirmationText", "enemyInspector",
                        "battle", "worldCamera", "selectionHighlight", "towerPreview",
                        "confirmationPanel", "confirmButton", "cancelButton", "startWaveButton", "nextWaveButton", "rangePreview",
                        "towerPanel", "towerStatsText", "upgradeButton", "sellButton", "closeTowerButton", "sellConfirmationPanel", "confirmSellButton", "cancelSellButton"
                    },
                    errors);
            }

            if (pauses.Count == 1)
            {
                RequireReferences(
                    pauses[0],
                    new[] { "battle", "placement", "pauseOverlay", "pauseButton", "resumeButton" },
                    errors);
            }

            var inspectors = FindComponents<EnemyInspectorController>(roots);
            if (inspectors.Count != 1) errors.Add("Battle requires exactly one EnemyInspectorController.");
            else
            {
                var refs = RequireReferences(inspectors[0], new[] { "battle", "placement", "worldCamera", "panel", "detailsText", "closeButton" }, errors);
                if (refs["panel"] is GameObject panel && (panel.GetComponent<UnityEngine.UI.Image>() == null || !panel.GetComponent<UnityEngine.UI.Image>().raycastTarget))
                    errors.Add("Enemy inspector panel must block raycasts.");
                if (refs["closeButton"] is UnityEngine.UI.Button close && close.GetComponent<RectTransform>().rect.height < 60)
                    errors.Add("Enemy inspector closeButton must preserve its 60-unit target.");
                if (refs["detailsText"] is UnityEngine.UI.Text details && (details.fontSize < 14 || details.rectTransform.rect.height < 135))
                    errors.Add("Enemy inspector detailsText layout is too small.");
            }

            var safeAreas = FindComponents<BattleHudSafeArea>(roots);
            if (safeAreas.Count != 1) errors.Add("Battle requires exactly one BattleHudSafeArea.");
            else
            {
                var controls = new SerializedObject(safeAreas[0]).FindProperty("safeRoots");
                if (controls.arraySize != 6) errors.Add("HUD requires six safe-area roots.");
                for (var i = 0; i < controls.arraySize; i++)
                    if (controls.GetArrayElementAtIndex(i).objectReferenceValue == null) errors.Add("Missing HUD safe-area reference.");
            }
            var playerHuds = FindComponents<BattlePlayerHud>(roots);
            if (playerHuds.Count != 1) errors.Add("Battle requires exactly one BattlePlayerHud.");
            else
            {
                var refs = RequireReferences(playerHuds[0], new[] { "battle", "placement", "pause", "ability", "choice",
                    "inspector", "checkpoints", "heart", "gold", "wave", "phase", "result", "resultTitle", "resultDetails",
                    "resultSave", "resultMenu", "choiceMenu", "startWave", "nextWave", "saveWarning", "saveStatus", "retrySave",
                    "pauseSave", "diagnostics", "speedButton", "speedLabel", "pauseDialog", "reactionsDialog",
                    "tutorialButton", "reactionsButton", "closeReactionsButton" }, errors);
                if (refs["diagnostics"] is GameObject diagnostics && diagnostics.activeSelf)
                    errors.Add("Battle diagnostics must start hidden.");
                if (refs["result"] is GameObject result &&
                    (result.GetComponent<UnityEngine.UI.Image>() == null || !result.GetComponent<UnityEngine.UI.Image>().raycastTarget))
                    errors.Add("Battle result must block raycasts.");
            }
            var choices = FindComponents<ElementChoiceController>(roots);
            if (choices.Count != 1) errors.Add("Battle requires exactly one ElementChoiceController.");
            else
            {
                var refs = RequireReferences(choices[0], new[] { "battle", "placement", "panel", "safeAreaRoot", "titleText", "summaryText", "confirmButton", "cancelButton" }, errors);
                var options = new SerializedObject(choices[0]).FindProperty("optionButtons");
                if (options.arraySize != 4) errors.Add("Choice requires four canonical buttons.");
                for (var i = 0; i < options.arraySize; i++)
                    if (options.GetArrayElementAtIndex(i).objectReferenceValue == null) errors.Add("Missing choice option reference.");
                if (refs["panel"] is GameObject choicePanel && (choicePanel.GetComponent<UnityEngine.UI.Image>() == null || !choicePanel.GetComponent<UnityEngine.UI.Image>().raycastTarget))
                    errors.Add("Choice overlay must block raycasts.");
            }
            var bosses = FindComponents<BossHudController>(roots);
            if (bosses.Count != 1) errors.Add("Battle requires exactly one BossHudController.");
            else
            {
                RequireReferences(bosses[0], new[] { "battle", "placement", "panel", "noticeText", "healthText", "healthFill",
                    "inspector", "inspectButton" }, errors);
                ValidateStatusBadges(bosses[0], errors);
            }
            var abilities = FindComponents<AbilityController>(roots);
            if (abilities.Count != 1) errors.Add("Battle requires exactly one AbilityController.");
            else
            {
                var refs = RequireReferences(abilities[0], new[] { "battle", "placement", "beginButton", "confirmButton", "cancelButton", "panel", "statusText", "feedbackText", "preview" }, errors);
                if (refs["panel"] is GameObject abilityPanel && (abilityPanel.GetComponent<UnityEngine.UI.Image>() == null || !abilityPanel.GetComponent<UnityEngine.UI.Image>().raycastTarget))
                    errors.Add("Ability panel must block raycasts.");
                if (refs["preview"] is AbilityPreviewView preview)
                {
                    RequireReferences(preview, new[] { "centerOverlayMaterial" }, errors);
                    if (preview.GetComponent<LineRenderer>() == null || preview.GetComponent<LineRenderer>().sharedMaterial == null)
                        errors.Add("Ability preview requires a material and line renderer.");
                }
            }
            var checkpoints = FindComponents<BattleCheckpointController>(roots);
            if (checkpoints.Count != 1)
            {
                errors.Add($"Battle must contain exactly one BattleCheckpointController; found {checkpoints.Count}.");
            }
            else
            {
                RequireReferences(checkpoints[0], new[] { "saveStatusText", "retrySaveButton", "battle" }, errors);
            }

            foreach (var root in roots)
            {
                ValidateRenderers(root.GetComponentsInChildren<Renderer>(true), root.name, errors);
            }

            ValidatePrefabAsset(EnemyPrefabPath, errors);
            ValidatePrefabAsset(InkBattleArtBuilder.Prefabs + "Shade.prefab", errors);
            ValidatePrefabAsset(TowerPrefabPath, errors);
            ValidateSceneAudio(roots, "Battle", MusicTrack.Battle, requireModalPanel: false, errors);
        }

        private static void ValidateSceneAudio(
            IEnumerable<GameObject> roots,
            string sceneLabel,
            MusicTrack expectedTrack,
            bool requireModalPanel,
            List<string> errors)
        {
            var listeners = FindComponents<AudioListener>(roots);
            if (listeners.Count != 1)
                errors.Add($"{sceneLabel} must contain exactly one AudioListener; found {listeners.Count}.");

            var players = FindComponents<VeilwardMusicPlayer>(roots);
            if (players.Count != 1)
            {
                errors.Add($"{sceneLabel} must contain exactly one VeilwardMusicPlayer; found {players.Count}.");
            }
            else
            {
                var refs = RequireReferences(players[0], new[] { "catalog" }, errors);
                RequireAssetPath(refs["catalog"], BattleSceneBuilder.MusicCatalogPath, $"{sceneLabel} music catalog", errors);
                using var serialized = new SerializedObject(players[0]);
                if (serialized.FindProperty("sceneTrack").enumValueIndex != (int)expectedTrack)
                    errors.Add($"{sceneLabel} VeilwardMusicPlayer must target track {expectedTrack}.");
                ValidateMusicCatalog(refs["catalog"] as VeilwardMusicCatalog, errors);
            }

            var panels = FindComponents<MusicSettingsPanel>(roots);
            if (panels.Count != 1)
            {
                errors.Add($"{sceneLabel} must contain exactly one MusicSettingsPanel; found {panels.Count}.");
            }
            else
            {
                var required = new List<string>
                {
                    "volumeSlider", "volumeValueText", "muteButton", "muteButtonLabel",
                    "masterSlider", "masterValue", "sfxSlider", "sfxValue", "muteAllButton", "muteAllLabel"
                };
                if (requireModalPanel) required.AddRange(new[] { "overlay", "underlyingActions", "openButton", "closeButton" });
                var refs = RequireReferences(panels[0], required.ToArray(), errors);
                if (requireModalPanel && refs["overlay"] is GameObject modal)
                {
                    if (modal.activeSelf) errors.Add($"{sceneLabel} Music Settings Overlay must start hidden.");
                    var img = modal.GetComponent<UnityEngine.UI.Image>();
                    if (img == null || !img.raycastTarget) errors.Add($"{sceneLabel} Music Settings Overlay must block raycasts.");
                }
            }
        }

        private static void ValidateMusicCatalog(VeilwardMusicCatalog catalog, List<string> errors)
        {
            if (catalog == null) return;
            if (catalog.MusicGroup == null || catalog.MusicGroup.audioMixer == null)
            {
                errors.Add("VeilwardMusicCatalog is missing Master/Music AudioMixerGroup.");
            }
            else
            {
                RequireAssetPath(catalog.MusicGroup.audioMixer, BattleSceneBuilder.AudioMixerPath, "Music AudioMixer", errors);
            }

            ValidateImportedMusicClip(catalog.MenuMusic, BattleSceneBuilder.MenuMusicPath, "menuMusic", errors);
            ValidateImportedMusicClip(catalog.BattleMusic, BattleSceneBuilder.BattleMusicPath, "battleMusic", errors);
            if (catalog.SfxGroup == null || catalog.SfxGroup.name != "SFX" ||
                catalog.MusicGroup == null || catalog.SfxGroup.audioMixer != catalog.MusicGroup.audioMixer)
                errors.Add("VeilwardMusicCatalog is missing its Master/SFX group.");

            foreach (SoundCue cue in System.Enum.GetValues(typeof(SoundCue)))
            {
                var shot = cue <= SoundCue.StormShot;
                ValidateImportedEffect(catalog.ClipFor(cue, false), BattleSceneBuilder.SfxPath(cue, shot ? "1" : ""), errors);
                if (shot) ValidateImportedEffect(catalog.ClipFor(cue, true), BattleSceneBuilder.SfxPath(cue, "2"), errors);
            }

        }

        private static void ValidateImportedEffect(AudioClip clip, string expectedPath, List<string> errors)
        {
            RequireAssetPath(clip, expectedPath, "SFX clip", errors);
            var importer = AssetImporter.GetAtPath(expectedPath) as AudioImporter;
            if (importer == null) return;
            var settings = importer.defaultSampleSettings;
            if (!settings.preloadAudioData || settings.loadType != AudioClipLoadType.DecompressOnLoad ||
                settings.compressionFormat != AudioCompressionFormat.ADPCM ||
                settings.sampleRateSetting != AudioSampleRateSetting.OverrideSampleRate ||
                settings.sampleRateOverride != 32000 || !importer.forceToMono)
                errors.Add($"Unexpected SFX import settings for {expectedPath}.");
        }

        private static void ValidateImportedMusicClip(AudioClip clip, string expectedPath, string label, List<string> errors)
        {
            if (clip == null)
            {
                errors.Add($"VeilwardMusicCatalog is missing {label}.");
                return;
            }

            RequireAssetPath(clip, expectedPath, label, errors);
            if (clip.channels != 2 || clip.frequency != 48000)
                errors.Add($"{label} must be 48000 Hz stereo; actual {clip.frequency} Hz, {clip.channels} ch.");
            if (clip.length < 60f || clip.length > 120f)
                errors.Add($"{label} duration must be within 60..120s; actual {clip.length:F2}s.");
            if (clip.loadType != AudioClipLoadType.Streaming)
                errors.Add($"{label} must use Streaming load type; actual {clip.loadType}.");
            if (AssetImporter.GetAtPath(expectedPath) is AudioImporter importer)
            {
                var settings = importer.defaultSampleSettings;
                if (importer.forceToMono) errors.Add($"{label} must remain stereo (forceToMono = false).");
                if (settings.compressionFormat != AudioCompressionFormat.Vorbis)
                    errors.Add($"{label} must use Vorbis compression; actual {settings.compressionFormat}.");
                if (settings.preloadAudioData)
                    errors.Add($"{label} Streaming clip should not set preloadAudioData = true.");
            }
        }

        private static void ValidateBattleController(BattleSceneController controller, List<string> errors)
        {
            var references = RequireReferences(
                controller,
                new[]
                {
                    "scenario", "enemyPrefab", "towerPrefab", "hudText", "worldCamera", "attackBeamMaterial",
                    "pauseController", "placementController", "checkpointController", "enemyInspector", "elementChoice", "abilityController", "bossHud", "sealHeart", "mainMenuButton", "reactionSummaryText", "reactionEffectMaterial",
                    "observatoryScenario", "observatoryEnvironment", "windGardenScenario", "windGardenEnvironment",
                    "mistTerracesScenario", "mistTerracesEnvironment",
                    "moonlitRuinsScenario", "moonlitRuinsEnvironment", "stormPassScenario", "stormPassEnvironment",
                    "sunkenArchiveScenario", "sunkenArchiveEnvironment", "crimsonGateScenario", "crimsonGateEnvironment",
                    "lastSealScenario", "lastSealEnvironment",
                    "inkSwarmPrefab", "inkFlyerPrefab"
                },
                errors);
            RequireAssetPath(references["scenario"], ConfigPath, "scenario", errors);
            RequireProductionContent(references["scenario"], errors);
            RequireAssetPath(references["enemyPrefab"], EnemyPrefabPath, "enemyPrefab", errors);
            RequireAssetPath(references["towerPrefab"], TowerPrefabPath, "towerPrefab", errors);

            if (references["scenario"] is BattleScenarioConfig config)
            {
                try
                {
                    var serialized = new SerializedObject(config);
                    RequireAssetPath(serialized.FindProperty("sharedScenario").objectReferenceValue,
                        "Assets/_Game/Configs/TestWave.asset", "sharedScenario", errors);
                    if (serialized.FindProperty("towerArchetypes").arraySize != 0 ||
                        serialized.FindProperty("reactions").arraySize != 0)
                        errors.Add("EightWave must use the shared tower/reaction catalog without local copies.");
                    var simulation = config.CreateSessionSimulation(config.NewGameContentId);
                    if (simulation == null)
                    {
                        errors.Add("Battle scenario returned a null simulation.");
                    }
                }
                catch (Exception exception)
                {
                    errors.Add($"Battle scenario cannot create a simulation: {exception.GetType().Name}: {exception.Message}");
                }
            }

            RequireAssetPath(references["observatoryScenario"], ObservatoryConfigPath, "Observatory scenario", errors);
            RequireAssetPath(references["observatoryEnvironment"], BattleEnvironmentBuilder.ObservatoryPrefabPath,
                "Observatory environment", errors);
            ValidateCampaignEnvironment(references["windGardenScenario"], references["windGardenEnvironment"],
                BattleSceneBuilder.WindGardenConfigPath, BattleEnvironmentBuilder.WindGardenPrefabPath,
                WaveCheckpointCompatibility.WindGardenContentId, "Wind Garden", errors);
            ValidateCampaignEnvironment(references["mistTerracesScenario"], references["mistTerracesEnvironment"],
                BattleSceneBuilder.MistTerracesConfigPath, BattleEnvironmentBuilder.MistTerracesPrefabPath,
                WaveCheckpointCompatibility.MistTerracesContentId, "Mist Terraces", errors);
            ValidateCampaignEnvironment(references["moonlitRuinsScenario"], references["moonlitRuinsEnvironment"],
                BattleSceneBuilder.MoonlitRuinsConfigPath, BattleEnvironmentBuilder.MoonlitRuinsPrefabPath,
                WaveCheckpointCompatibility.MoonlitRuinsContentId, "Moonlit Ruins", errors);
            ValidateCampaignEnvironment(references["stormPassScenario"], references["stormPassEnvironment"],
                BattleSceneBuilder.StormPassConfigPath, BattleEnvironmentBuilder.StormPassPrefabPath,
                WaveCheckpointCompatibility.StormPassContentId, "Storm Pass", errors);
            ValidateCampaignEnvironment(references["sunkenArchiveScenario"], references["sunkenArchiveEnvironment"],
                BattleSceneBuilder.SunkenArchiveConfigPath, BattleEnvironmentBuilder.SunkenArchivePrefabPath,
                WaveCheckpointCompatibility.SunkenArchiveContentId, "Sunken Archive", errors);
            ValidateCampaignEnvironment(references["crimsonGateScenario"], references["crimsonGateEnvironment"],
                BattleSceneBuilder.CrimsonGateConfigPath, BattleEnvironmentBuilder.CrimsonGatePrefabPath,
                WaveCheckpointCompatibility.CrimsonGateContentId, "Crimson Gate", errors);

            ValidateCampaignEnvironment(references["lastSealScenario"], references["lastSealEnvironment"],
                BattleSceneBuilder.LastSealConfigPath, BattleEnvironmentBuilder.LastSealPrefabPath,
                WaveCheckpointCompatibility.LastSealContentId, "The Last Seal", errors);

            RequireAssetPath(references["inkSwarmPrefab"], InkBattleArtBuilder.Prefabs + "Swarm.prefab", "Swarm prefab", errors);
            ValidatePrefabAsset(InkBattleArtBuilder.Prefabs + "Swarm.prefab", errors);
            RequireAssetPath(references["inkFlyerPrefab"], InkBattleArtBuilder.Prefabs + "Flyer.prefab", "Flyer prefab", errors);
            ValidatePrefabAsset(InkBattleArtBuilder.Prefabs + "Flyer.prefab", errors);
            if (references["observatoryScenario"] is BattleScenarioConfig observatory)
            {
                try
                {
                    if (observatory.ScenarioContentId != WaveCheckpointCompatibility.ObservatoryContentId)
                        errors.Add("Observatory scenario requires its versioned content ID.");
                    observatory.CreateSessionSimulation(observatory.NewGameContentId);
                    observatory.CreateSessionSimulation(WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId);
                    observatory.CreateSessionSimulation(WaveCheckpointCompatibility.ObservatorySwarmContentId);
                    observatory.CreateSessionSimulation(WaveCheckpointCompatibility.ObservatorySwarmV2ContentId);
                }
                catch (Exception exception) when (exception is ArgumentException || exception is InvalidOperationException)
                {
                    errors.Add($"Observatory scenario cannot create a simulation: {exception.Message}");
                }
            }

            ValidateMaterial(references["attackBeamMaterial"] as Material, "attackBeamMaterial", errors);
            ValidateMaterial(references["reactionEffectMaterial"] as Material, "reactionEffectMaterial", errors);
            var flameData = new SerializedObject(controller);
            ValidateMaterial(flameData.FindProperty("flameProjectileMaterial").objectReferenceValue as Material, "flameProjectileMaterial", errors);
            ValidateMaterial(flameData.FindProperty("flameProjectileCoreMaterial").objectReferenceValue as Material, "flameProjectileCoreMaterial", errors);
            if (references["worldCamera"] is Camera battleCam && battleCam.GetComponent<BattleCameraFraming>() == null)
                errors.Add("Battle camera requires BattleCameraFraming for adaptive aspect ratio framing.");
            if (references["sealHeart"] is SealHeartView heartView)
            {
                RequireReferences(heartView, new[]
                {
                    "billboard", "crystal", "crystalNormal", "crystalDamaged",
                    "runeRing", "runeRingNormal", "runeRingDamaged", "idleGlow",
                    "shockRing", "shockRingRenderer", "voidWisps", "voidWispsRenderer"
                }, errors);
            }
        }

        private static Dictionary<string, UnityEngine.Object> RequireReferences(
            Component component,
            IEnumerable<string> propertyNames,
            List<string> errors)
        {
            var references = new Dictionary<string, UnityEngine.Object>(StringComparer.Ordinal);
            var serialized = new SerializedObject(component);
            foreach (var propertyName in propertyNames)
            {
                var property = serialized.FindProperty(propertyName);
                var value = property == null ? null : property.objectReferenceValue;
                references[propertyName] = value;
                if (value == null)
                {
                    errors.Add($"{component.GetType().Name} is missing required reference: {propertyName}.");
                }
            }

            return references;
        }

        private static void RequireProductionContent(UnityEngine.Object asset, List<string> errors)
        {
            if (asset is BattleScenarioConfig config &&
                config.ScenarioContentId != Veilward.Infrastructure.WaveCheckpointCompatibility.ProductionAbilityBossContentId)
                errors.Add("Production content must be eight-wave-ability-boss-v3.");
        }

        private static void ValidateCampaignEnvironment(UnityEngine.Object scenarioAsset, UnityEngine.Object environmentAsset,
            string scenarioPath, string prefabPath, string contentId, string name, List<string> errors)
        {
            RequireAssetPath(scenarioAsset, scenarioPath, name + " scenario", errors);
            RequireAssetPath(environmentAsset, prefabPath, name + " environment", errors);
            ValidatePrefabAsset(prefabPath, errors);
            if (scenarioAsset is not BattleScenarioConfig scenario) return;
            try
            {
                if (scenario.ScenarioContentId != contentId)
                    errors.Add(name + " scenario requires its versioned content ID.");
                scenario.CreateSimulation();
            }
            catch (Exception exception) when (exception is ArgumentException || exception is InvalidOperationException)
            {
                errors.Add($"{name} scenario cannot create a simulation: {exception.Message}");
            }
        }

        private static void RequireAssetPath(
            UnityEngine.Object reference,
            string expectedPath,
            string label,
            List<string> errors)
        {
            if (reference == null)
            {
                return;
            }

            var actualPath = AssetDatabase.GetAssetPath(reference);
            if (!string.Equals(actualPath, expectedPath, StringComparison.Ordinal))
            {
                errors.Add($"{label} must reference {expectedPath}; actual: {actualPath}.");
            }
        }

        private static void ValidatePrefabAsset(string path, List<string> errors)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                errors.Add($"Required prefab asset is missing: {path}.");
                return;
            }

            if (path.EndsWith("/Shade.prefab", StringComparison.Ordinal))
            {
                var status = prefab.GetComponent<EnemyStatusView>();
                if (status == null) errors.Add("Enemy prefab requires EnemyStatusView.");
                else
                {
                    var refs = RequireReferences(status, new[] { "badgeRoot" }, errors);
                    ValidateStatusBadges(status, errors);
                    if (refs["badgeRoot"] is RectTransform root &&
                        (root.GetComponentsInChildren<UnityEngine.UI.Graphic>(true).Length != EnemyStatusView.CueCapacity ||
                         root.GetComponent<UnityEngine.UI.GraphicRaycaster>() != null))
                        errors.Add("EnemyStatusView requires exactly two decorative badge graphics.");
                }
            }
            ValidateMissingScripts(prefab, path, errors);
            ValidateRenderers(prefab.GetComponentsInChildren<Renderer>(true), path, errors);
        }

        private static void ValidateStatusBadges(Component owner, List<string> errors)
        {
            var refs = RequireReferences(owner, new[] { "badges.firstSlot", "badges.secondSlot",
                "badges.burn", "badges.wet", "badges.gust", "badges.crack", "badges.steam", "badges.storm" }, errors);
            if (refs["badges.firstSlot"] == refs["badges.secondSlot"] ||
                refs["badges.firstSlot"] is UnityEngine.UI.Image first && first.raycastTarget ||
                refs["badges.secondSlot"] is UnityEngine.UI.Image second && second.raycastTarget)
                errors.Add("Status badge slots must refer to two distinct decorative images.");
        }

        private static void ValidateMissingScripts(GameObject root, string label, List<string> errors)
        {
            foreach (var gameObject in root.GetComponentsInChildren<Transform>(true))
            {
                var missingCount = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(gameObject.gameObject);
                if (missingCount > 0)
                {
                    errors.Add($"{label}/{gameObject.name} contains {missingCount} missing script component(s).");
                }
            }
        }

        private static void ValidateRenderers(IEnumerable<Renderer> renderers, string label, List<string> errors)
        {
            foreach (var renderer in renderers)
            {
                var materials = renderer.sharedMaterials;
                if (materials == null || materials.Length == 0)
                {
                    errors.Add($"{label}/{renderer.name} has no materials.");
                    continue;
                }

                foreach (var material in materials)
                {
                    ValidateMaterial(material, $"{label}/{renderer.name}", errors);
                }
            }
        }

        private static void ValidateMaterial(Material material, string label, List<string> errors)
        {
            if (material == null)
            {
                errors.Add($"{label} contains a missing material.");
                return;
            }

            if (material.shader == null)
            {
                errors.Add($"{label} uses material {material.name} with a missing shader.");
            }
        }

        private static List<T> FindComponents<T>(IEnumerable<GameObject> roots) where T : Component
        {
            var components = new List<T>();
            foreach (var root in roots)
            {
                components.AddRange(root.GetComponentsInChildren<T>(true));
            }

            return components;
        }
    }
}
