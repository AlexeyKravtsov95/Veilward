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
        internal const string SfxFolder = "Assets/_Game/Audio/Sfx";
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
            changed |= SetObjectReferenceIfChanged(serialized, "sfxGroup", FindSingleMixerGroup(mixer, "Master/SFX"));

            var cues = (SoundCue[])Enum.GetValues(typeof(SoundCue));
            var alternateCount = (int)SoundCue.StormShot + 1;
            var effects = serialized.FindProperty("effects");
            var alternates = serialized.FindProperty("alternateShots");
            changed |= SizeArray(effects, cues.Length);
            changed |= SizeArray(alternates, alternateCount);
            foreach (var cue in cues)
            {
                var index = (int)cue;
                var hasAlternate = index < alternateCount;
                changed |= SetClip(effects.GetArrayElementAtIndex(index), SfxPath(cue, hasAlternate ? "1" : ""));
                if (hasAlternate)
                    changed |= SetClip(alternates.GetArrayElementAtIndex(index), SfxPath(cue, "2"));
            }
            if (changed)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);
            }

            return catalog;
        }

        internal static string SfxPath(SoundCue cue, string suffix) => $"{SfxFolder}/{cue}{suffix}.wav";

        private static bool SizeArray(SerializedProperty clips, int count)
        {
            if (clips.arraySize == count) return false;
            clips.arraySize = count;
            return true;
        }

        private static bool SetClip(SerializedProperty reference, string path)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path)
                ?? throw new InvalidOperationException("Missing SFX clip: " + path);
            if (reference.objectReferenceValue == clip) return false;
            reference.objectReferenceValue = clip;
            return true;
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
            var openButton = LocalizedAction("Music Button", safe, "settings.title", TopRight, -14, -14, 124, Secondary, 60, 18);

            var overlay = Modal(canvas, "Music Settings Overlay", out var musicSafe);
            var card = Dialogue("Music Settings Dialog", musicSafe, 556, 320);
            BindLocalizedLabel(DisplayLabel("Music Title", card, Top, 0, -14, 280, 48, "", 42, PaperText), "settings.title");
            var muteAll = Action("Mute All Button", card, "", Vector2.zero, 20, 16, 164, Secondary, 60, 17);
            var muteMusic = Action("Music Mute Button", card, "", Bottom, 0, 16, 164, Secondary, 60, 17);
            var closeButton = LocalizedAction("Music Close Button", card, "action.close", BottomRight, -20, 16, 164, Primary, 60, 18);

            var panel = canvas.gameObject.AddComponent<MusicSettingsPanel>();
            Bind(panel, ("overlay", overlay.gameObject), ("underlyingActions", underlyingGroup),
                ("openButton", openButton), ("closeButton", closeButton));
            BindAudioControls(panel, card, "", -78, muteMusic, muteAll);
            AddLanguageControls(panel, card);
            return musicSafe;
        }

        private static void AddLanguageControls(MusicSettingsPanel panel, RectTransform card)
        {
            BindLocalizedLabel(Label("Language Label", card, TopLeft, 20, -172, 164, 60, "", 16, PaperText, bold: true),
                "settings.language");
            var english = LocalizedAction("English Button", card, "settings.language.en",
                TopLeft, 196, -172, 164, Secondary, fontSize: 17);
            var russian = LocalizedAction("Russian Button", card, "settings.language.ru",
                TopLeft, 372, -172, 164, Secondary, fontSize: 17);
            Bind(panel, ("englishButton", english), ("russianButton", russian));
        }

        private static void AddPauseMusicControls(RectTransform pauseCard)
        {
            var muteAll = Action("Pause Mute All Button", pauseCard, "", TopLeft, 150, -242, 123, Secondary, 60, 16);
            var muteMusic = Action("Pause Mute Button", pauseCard, "", TopRight, -150, -242, 123, Secondary, 60, 16);
            var panel = pauseCard.gameObject.AddComponent<MusicSettingsPanel>();
            BindAudioControls(panel, pauseCard, "Pause ", -148, muteMusic, muteAll);
        }

        private static void BindAudioControls(MusicSettingsPanel panel, RectTransform card, string prefix, float y,
            Button muteMusic, Button muteAll)
        {
            var (master, masterValue) = AddLevel(card, prefix + "Master", "audio.master", 20, y);
            var (music, musicValue) = AddLevel(card, prefix == "" ? "Music Volume" : "Pause Music", "music.title", 196, y);
            var (sfx, sfxValue) = AddLevel(card, prefix + "SFX", "audio.sfx", 372, y);
            Bind(panel,
                ("masterSlider", master), ("masterValue", masterValue),
                ("volumeSlider", music), ("volumeValueText", musicValue),
                ("sfxSlider", sfx), ("sfxValue", sfxValue),
                ("muteButton", muteMusic), ("muteButtonLabel", muteMusic.GetComponentInChildren<Text>()),
                ("muteAllButton", muteAll), ("muteAllLabel", muteAll.GetComponentInChildren<Text>()));
        }

        private static (Slider, Text) AddLevel(RectTransform card, string name, string key, float x, float y)
        {
            BindLocalizedLabel(Label(name + " Label", card, TopLeft, x, y, 100, 26, "", 15, PaperText, bold: true), key);
            var value = Label(name + " Value", card, TopLeft, x + 104, y, 60, 26, "", 15, PaperMuted,
                TextAnchor.MiddleRight, bold: true);
            return (CreateMusicSlider(name + " Slider", card, TopLeft, x, y - 28, 164), value);
        }

        private static Slider CreateMusicSlider(string name, Transform parent, Vector2 anchor, float x, float y, float width)
        {
            // Full 60-unit tall touch hit target (>= 44 logical pt across all screen profiles).
            var hitImage = Image(name, parent, anchor, x, y, width, 60, Color.clear, true);
            hitImage.canvasRenderer.cullTransparentMesh = false;
            var root = hitImage.rectTransform;

            Image("Track", root, Center, 0, 0, width - 20, 10, new Color32(103, 65, 57, 96), false);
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
