using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using Veilward.Presentation;

namespace Veilward.Editor
{
    public static partial class BattleSceneBuilder
    {
        public const string AudioMixerPath = "Assets/_Game/Audio/Veilward.mixer";
        public const string MusicCatalogPath = "Assets/_Game/Audio/VeilwardMusicCatalog.asset";
        public const string MenuMusicPath = "Assets/_Game/Audio/Music/MenuMusic.wav";
        public const string BattleMusicPath = "Assets/_Game/Audio/Music/BattleMusic.wav";
        public const float MusicVorbisQuality = 0.78f;

        [MenuItem("VEILWARD/Audio/Reimport Music Catalog")]
        public static VeilwardMusicCatalog ReimportMusicCatalog()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(AudioMixerPath)
                ?? throw new InvalidOperationException("Missing AudioMixer: " + AudioMixerPath);
            var musicGroup = FindSingleMixerGroup(mixer, "Master/Music");
            var menuClip = ImportMusicClip(MenuMusicPath);
            var battleClip = ImportMusicClip(BattleMusicPath);

            var catalog = AssetDatabase.LoadAssetAtPath<VeilwardMusicCatalog>(MusicCatalogPath);
            var created = false;
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<VeilwardMusicCatalog>();
                AssetDatabase.CreateAsset(catalog, MusicCatalogPath);
                created = true;
            }

            using var serialized = new SerializedObject(catalog);
            var changed = created;
            changed |= SetObjectReferenceIfChanged(serialized, "musicGroup", musicGroup);
            changed |= SetObjectReferenceIfChanged(serialized, "menuMusic", menuClip);
            changed |= SetObjectReferenceIfChanged(serialized, "battleMusic", battleClip);
            if (changed)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);
            }

            return catalog;
        }

        private static AudioMixerGroup FindSingleMixerGroup(AudioMixer mixer, string path)
        {
            var groups = mixer.FindMatchingGroups(path);
            if (groups == null || groups.Length != 1)
            {
                throw new InvalidOperationException("Expected exactly one AudioMixerGroup at " + path);
            }

            return groups[0];
        }

        private static AudioClip ImportMusicClip(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is AudioImporter importer))
            {
                throw new InvalidOperationException("Missing music WAV asset: " + path);
            }

            var desired = importer.defaultSampleSettings;
            desired.loadType = AudioClipLoadType.Streaming;
            desired.compressionFormat = AudioCompressionFormat.Vorbis;
            desired.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            desired.quality = MusicVorbisQuality;
            desired.preloadAudioData = false;

            var needsReimport = importer.forceToMono || !SampleSettingsEqual(importer.defaultSampleSettings, desired);
            using var serialized = new SerializedObject(importer);
            var normalize = serialized.FindProperty("m_Normalize");
            if (normalize != null && normalize.boolValue)
            {
                normalize.boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                needsReimport = true;
            }

            if (needsReimport)
            {
                importer.forceToMono = false;
                importer.defaultSampleSettings = desired;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<AudioClip>(path)
                ?? throw new InvalidOperationException("Failed to load AudioClip after import: " + path);
        }

        private static bool SampleSettingsEqual(AudioImporterSampleSettings a, AudioImporterSampleSettings b) =>
            a.loadType == b.loadType &&
            a.compressionFormat == b.compressionFormat &&
            a.sampleRateSetting == b.sampleRateSetting &&
            Mathf.Abs(a.quality - b.quality) < 0.0001f &&
            a.preloadAudioData == b.preloadAudioData;

        private static bool SetObjectReferenceIfChanged(SerializedObject obj, string propertyName, UnityEngine.Object value)
        {
            var prop = obj.FindProperty(propertyName);
            if (prop.objectReferenceValue == value) return false;
            prop.objectReferenceValue = value;
            return true;
        }

        private static VeilwardMusicPlayer CreateMusicOwner(MusicTrack track)
        {
            var catalog = ReimportMusicCatalog();
            var host = new GameObject("Music Owner");
            var player = host.AddComponent<VeilwardMusicPlayer>();
            using var serialized = new SerializedObject(player);
            serialized.FindProperty("catalog").objectReferenceValue = catalog;
            serialized.FindProperty("sceneTrack").enumValueIndex = (int)track;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return player;
        }

        private static RectTransform AddMainMenuMusicUi(RectTransform canvas, RectTransform safe, RectTransform underlyingActionsRect)
        {
            var underlyingGroup = underlyingActionsRect.gameObject.AddComponent<CanvasGroup>();
            var openButton = Action("Music Button", safe, MusicUiStrings.MusicButtonLabel, TopRight, -14, -14, 124, Secondary, 60, 18);

            var overlay = Modal(canvas, "Music Settings Overlay", out var musicSafe);
            var card = Dialogue("Music Settings Dialog", musicSafe, 376, 250);
            DisplayLabel("Music Title", card, Top, 0, -14, 280, 48, MusicUiStrings.MusicTitle, 42, PaperText);
            Label("Music Volume Label", card, TopLeft, 24, -74, 160, 26, MusicUiStrings.VolumeLabel, 15, PaperText, bold: true);
            var valueText = Label("Music Volume Value", card, TopRight, -24, -74, 120, 26, "70%", 15, PaperMuted, TextAnchor.MiddleRight, bold: true);
            var slider = CreateMusicSlider("Music Volume Slider", card, Top, 0, -102, 328);
            var muteButton = Action("Music Mute Button", card, MusicUiStrings.MuteLabel, Vector2.zero, 24, 16, 156, Secondary, 60, 18);
            var closeButton = Action("Music Close Button", card, MusicUiStrings.CloseLabel, BottomRight, -24, 16, 156, Primary, 60, 18);

            var panel = canvas.gameObject.AddComponent<MusicSettingsPanel>();
            Bind(panel,
                ("overlay", overlay.gameObject),
                ("underlyingActions", underlyingGroup),
                ("openButton", openButton),
                ("closeButton", closeButton),
                ("volumeSlider", slider),
                ("volumeValueText", valueText),
                ("muteButton", muteButton),
                ("muteButtonLabel", muteButton.GetComponentInChildren<Text>()));

            return musicSafe;
        }

        private static void AddPauseMusicControls(RectTransform pauseCard)
        {
            Label("Pause Music Label", pauseCard, TopLeft, 20, -148, 180, 26, MusicUiStrings.MusicTitle, 15, PaperText, bold: true);
            var valueText = Label("Pause Music Value", pauseCard, TopRight, -20, -148, 120, 26, "70%", 15, PaperMuted, TextAnchor.MiddleRight, bold: true);
            var slider = CreateMusicSlider("Pause Music Slider", pauseCard, TopLeft, 18, -176, 254);
            var muteButton = Action("Pause Mute Button", pauseCard, MusicUiStrings.MuteLabel, TopRight, -16, -176, 116, Secondary, 60, 16);

            var panel = pauseCard.gameObject.AddComponent<MusicSettingsPanel>();
            Bind(panel,
                ("volumeSlider", slider),
                ("volumeValueText", valueText),
                ("muteButton", muteButton),
                ("muteButtonLabel", muteButton.GetComponentInChildren<Text>()));
        }

        private static Slider CreateMusicSlider(string name, Transform parent, Vector2 anchor, float x, float y, float width)
        {
            // Full 60-unit tall touch hit target (>= 44 logical pt across all screen profiles).
            var hitImage = Image(name, parent, anchor, x, y, width, 60, Color.clear, true);
            hitImage.canvasRenderer.cullTransparentMesh = false;
            var root = hitImage.rectTransform;

            var trackImg = Image("Track", root, Center, 0, 0, width - 20, 10, new Color32(103, 65, 57, 96), false);
            var fillArea = Rect("Fill Area", root, Center, 0, 0, width - 20, 10);
            var fill = Image("Fill", fillArea, Center, 0, 0, 0, 0, new Color32(198, 128, 58, 255), false);
            Stretch(fill.rectTransform);

            var handleArea = Rect("Handle Slide Area", root, Center, 0, 0, width - 28, 28);
            var handle = Image("Handle", handleArea, Center, 0, 0, 22, 28, new Color32(168, 56, 56, 255), true);
            handle.sprite = SpriteFor("Gold");
            handle.preserveAspect = true;
            handle.color = Color.white;
            handle.rectTransform.sizeDelta = new Vector2(28, 28);

            var slider = root.gameObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;
            slider.targetGraphic = handle;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.SetValueWithoutNotify(AudioPreferences.DefaultMusic);
            return slider;
        }
    }
}
