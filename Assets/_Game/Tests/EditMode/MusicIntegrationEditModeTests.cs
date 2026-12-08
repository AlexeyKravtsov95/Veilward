using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using Veilward.Editor;
using Veilward.Infrastructure;
using Veilward.Presentation;
using Object = UnityEngine.Object;

namespace Veilward.Tests.EditMode
{
    public sealed class MusicIntegrationEditModeTests
    {
        [Test]
        public void Ar1b01_MixerCatalogClipsAndSceneBindingsMatchContract()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(BattleSceneBuilder.AudioMixerPath);
            Assert.That(mixer, Is.Not.Null);
            Assert.That(mixer.FindMatchingGroups(string.Empty).Count(g => g.name == "Master"), Is.EqualTo(1));
            Assert.That(mixer.FindMatchingGroups("Master/Music").Length, Is.EqualTo(1));
            Assert.That(mixer.FindMatchingGroups("Master/SFX").Length, Is.EqualTo(1));
            Assert.That(mixer.GetFloat(VeilwardMusicCatalog.MasterVolumeParameter, out _), Is.True);
            Assert.That(mixer.GetFloat(VeilwardMusicCatalog.MusicVolumeParameter, out _), Is.True);
            Assert.That(mixer.GetFloat(VeilwardMusicCatalog.SfxVolumeParameter, out _), Is.True);

            var catalog = AssetDatabase.LoadAssetAtPath<VeilwardMusicCatalog>(BattleSceneBuilder.MusicCatalogPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.MusicGroup, Is.Not.Null);
            Assert.That(catalog.MusicGroup.audioMixer, Is.SameAs(mixer));
            Assert.That(catalog.MenuMusic, Is.Not.Null);
            Assert.That(catalog.BattleMusic, Is.Not.Null);

            AssertImportedMusic(catalog.MenuMusic, BattleSceneBuilder.MenuMusicPath);
            AssertImportedMusic(catalog.BattleMusic, BattleSceneBuilder.BattleMusicPath);

            Assert.That(BattleAssetValidator.ValidateSavedMainMenu(), Is.Empty);
            Assert.That(BattleAssetValidator.ValidateSavedBattle(), Is.Empty);
        }

        [Test]
        public void Ar1b01_MissingMusicCatalogReferenceIsRejectedWithoutSaving()
        {
            var previous = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            try
            {
                EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
                var player = Object.FindFirstObjectByType<VeilwardMusicPlayer>();
                Assert.That(player, Is.Not.Null);
                using var serialized = new SerializedObject(player);
                var prop = serialized.FindProperty("catalog");
                var original = prop.objectReferenceValue;
                Assert.That(original, Is.Not.Null);
                try
                {
                    prop.objectReferenceValue = null;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    var errors = BattleAssetValidator.ValidateSavedBattle();
                    Assert.That(errors.Any(e => e.Contains("catalog")), Is.True);
                }
                finally
                {
                    prop.objectReferenceValue = original;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(previous))
                    EditorSceneManager.OpenScene(previous);
            }
        }

        [Test]
        public void Ar1b05_AudioPreferencesSanitizeZeroMuteAndPersistOutsideCheckpoint()
        {
            var hadMaster = PlayerPrefs.HasKey(AudioPreferences.MasterKey);
            var hadMusic = PlayerPrefs.HasKey(AudioPreferences.MusicKey);
            var hadMute = PlayerPrefs.HasKey(AudioPreferences.MuteKey);
            var hadSfx = PlayerPrefs.HasKey(AudioPreferences.SfxKey);
            var hadMuteAll = PlayerPrefs.HasKey(AudioPreferences.MuteAllKey);
            var prevMaster = PlayerPrefs.GetFloat(AudioPreferences.MasterKey, AudioPreferences.DefaultMaster);
            var prevMusic = PlayerPrefs.GetFloat(AudioPreferences.MusicKey, AudioPreferences.DefaultMusic);
            var prevMute = PlayerPrefs.GetInt(AudioPreferences.MuteKey, 0);
            var prevSfx = PlayerPrefs.GetFloat(AudioPreferences.SfxKey, AudioPreferences.DefaultSfx);
            var prevMuteAll = PlayerPrefs.GetInt(AudioPreferences.MuteAllKey, 0);

            try
            {
                PlayerPrefs.DeleteKey(AudioPreferences.MasterKey);
                PlayerPrefs.DeleteKey(AudioPreferences.MusicKey);
                PlayerPrefs.DeleteKey(AudioPreferences.MuteKey);
                PlayerPrefs.DeleteKey(AudioPreferences.SfxKey);
                PlayerPrefs.DeleteKey(AudioPreferences.MuteAllKey);

                var defaults = AudioPreferences.Load();
                Assert.That(defaults.Sfx, Is.EqualTo(AudioPreferences.DefaultSfx));
                Assert.That(defaults.AllMuted, Is.False);
                Assert.That(defaults.Master, Is.EqualTo(AudioPreferences.DefaultMaster).Within(0.0001f));
                Assert.That(defaults.Music, Is.EqualTo(AudioPreferences.DefaultMusic).Within(0.0001f));
                Assert.That(defaults.Muted, Is.False);

                var sanitized = new AudioPreferences(float.NaN, float.PositiveInfinity, false, float.NaN);
                Assert.That(sanitized.Sfx, Is.EqualTo(AudioPreferences.DefaultSfx));
                Assert.That(sanitized.WithSfx(-2f).Sfx, Is.Zero);
                Assert.That(sanitized.WithSfx(3f).Sfx, Is.EqualTo(1f));
                Assert.That(sanitized.Master, Is.EqualTo(AudioPreferences.DefaultMaster).Within(0.0001f));
                Assert.That(sanitized.Music, Is.EqualTo(AudioPreferences.DefaultMusic).Within(0.0001f));

                var clamped = new AudioPreferences(-5f, 3.5f, true);
                Assert.That(clamped.Master, Is.EqualTo(0f));
                Assert.That(clamped.Music, Is.EqualTo(1f));
                Assert.That(clamped.Muted, Is.True);

                Assert.That(AudioPreferences.ToDecibels(0f), Is.EqualTo(AudioPreferences.MinimumDecibels));
                Assert.That(AudioPreferences.ToDecibels(-1f), Is.EqualTo(AudioPreferences.MinimumDecibels));
                Assert.That(AudioPreferences.ToDecibels(float.NaN), Is.EqualTo(AudioPreferences.MinimumDecibels));
                Assert.That(AudioPreferences.ToDecibels(1e-6f), Is.EqualTo(AudioPreferences.MinimumDecibels));
                Assert.That(float.IsFinite(AudioPreferences.ToDecibels(0f)), Is.True);
                Assert.That(AudioPreferences.ToDecibels(1f), Is.EqualTo(0f).Within(0.001f));
                Assert.That(AudioPreferences.ToDecibels(0.5f), Is.EqualTo(-6.0206f).Within(0.01f));

                var chosen = new AudioPreferences(1f, 0.43f, false, 0.31f).WithAllMuted(true);
                var muted = chosen.WithMuted(true);
                Assert.That(muted.Muted, Is.True);
                Assert.That(muted.Music, Is.EqualTo(0.43f).Within(0.0001f));
                muted.Save();

                var reloaded = AudioPreferences.Load();
                Assert.That(reloaded.AllMuted, Is.True);
                Assert.That(reloaded.WithAllMuted(false).Sfx, Is.EqualTo(0.31f));
                Assert.That(reloaded.Muted, Is.True);
                Assert.That(reloaded.Music, Is.EqualTo(0.43f).Within(0.0001f));

                var unmuted = reloaded.WithMuted(false);
                Assert.That(unmuted.Muted, Is.False);
                Assert.That(unmuted.Music, Is.EqualTo(0.43f).Within(0.0001f));

                // Verify checkpoint serialization schema has zero audio fields.
                var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>("Assets/_Game/Configs/EightWaveAbilityBossV2.asset");
                var sim = config.CreateSimulation();
                var json = WaveCheckpointJson.Serialize(new WaveCheckpointEnvelope
                {
                    schemaVersion = WaveCheckpointStore.CurrentSchemaVersion,
                    scenarioContentId = config.ScenarioContentId,
                    state = sim.ExportCheckpoint()
                });
                Assert.That(json, Does.Not.Contain("Music").IgnoreCase);
                Assert.That(json, Does.Not.Contain("Audio").IgnoreCase);
                Assert.That(json, Does.Not.Contain("Mute").IgnoreCase);
            }
            finally
            {
                RestorePref(AudioPreferences.MasterKey, hadMaster, prevMaster);
                RestorePref(AudioPreferences.MusicKey, hadMusic, prevMusic);
                RestorePrefInt(AudioPreferences.MuteKey, hadMute, prevMute);
                RestorePref(AudioPreferences.SfxKey, hadSfx, prevSfx);
                RestorePrefInt(AudioPreferences.MuteAllKey, hadMuteAll, prevMuteAll);
                PlayerPrefs.Save();
            }
        }

        [TestCase(1600, 900, 2, 0, 0)]
        [TestCase(1136, 640, 2, 0, 0)]
        [TestCase(2556, 1179, 3, 132, 63)]
        [TestCase(2048, 1536, 2, 0, 40)]
        public void Ar1b05_MusicSettingsFitAllSafeAreaProfilesAndKeepCleanLabels(int width, int height, int dpr, int side, int bottom)
        {
            var previous = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            try
            {
                var area = new Rect(side, bottom, width - 2 * side, height - bottom);
                var screen = new Vector2(width, height);

                EditorSceneManager.OpenScene("Assets/_Game/Scenes/MainMenu.unity");
                var (menuRoot, menuScale) = SimulateScreen(area, screen);
                var menuLogical = menuScale / dpr;
                VerifyNoOverlapInSafeArea(menuRoot, menuLogical, "Continue Button", "New Game Button", "Status Text", "Retry Load Button", "Music Button");
                VerifyNoOverlapInSafeArea(menuRoot, menuLogical, "Music Title", "Music Volume Label", "Music Volume Value", "Music Volume Slider", "Music Mute Button", "Music Close Button",
                    "Master Label", "Master Value", "Master Slider", "SFX Label", "SFX Value", "SFX Slider", "Mute All Button",
                    "Language Label", "English Button", "Russian Button");
                AssertNoTechnicalAudioStrings(menuRoot);

                EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
                var (battleRoot, battleScale) = SimulateScreen(area, screen);
                var battleLogical = battleScale / dpr;
                VerifyNoOverlapInSafeArea(battleRoot, battleLogical,
                    "Paused Label", "Resume Button", "Main Menu Button",
                    "Pause Music Label", "Pause Music Value", "Pause Music Slider", "Pause Mute Button",
                    "Pause Master Label", "Pause Master Value", "Pause Master Slider",
                    "Pause SFX Label", "Pause SFX Value", "Pause SFX Slider", "Pause Mute All Button",
                    "Pause Save Status", "Reactions Button", "Tutorial Action Button");
                AssertNoTechnicalAudioStrings(battleRoot);
            }
            finally
            {
                if (!string.IsNullOrEmpty(previous))
                    EditorSceneManager.OpenScene(previous);
            }
        }

        private static void AssertImportedMusic(AudioClip clip, string path)
        {
            Assert.That(AssetDatabase.GetAssetPath(clip), Is.EqualTo(path));
            Assert.That(clip.frequency, Is.EqualTo(48000), path);
            Assert.That(clip.channels, Is.EqualTo(2), path);
            Assert.That(clip.length, Is.InRange(60f, 120f), path);
            Assert.That(clip.loadType, Is.EqualTo(AudioClipLoadType.Streaming), path);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.forceToMono, Is.False, path);
            Assert.That(importer.defaultSampleSettings.compressionFormat, Is.EqualTo(AudioCompressionFormat.Vorbis), path);
            Assert.That(importer.defaultSampleSettings.quality, Is.EqualTo(BattleSceneBuilder.MusicVorbisQuality).Within(0.01f), path);
            Assert.That(importer.defaultSampleSettings.preloadAudioData, Is.False, path);
        }

        private static void AssertNoTechnicalAudioStrings(RectTransform root)
        {
            foreach (var label in root.GetComponentsInChildren<Text>(true))
            {
                var t = label.text ?? string.Empty;
                Assert.That(t, Does.Not.Contain(".wav").IgnoreCase, label.name);
                Assert.That(t, Does.Not.Contain("Assets/").IgnoreCase, label.name);
                Assert.That(t, Does.Not.Contain("MasterVolume"), label.name);
                Assert.That(t, Does.Not.Contain("MusicVolume"), label.name);
                Assert.That(t, Does.Not.Contain("dB"), label.name);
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
            typeof(BattleHudSafeArea).GetMethod("ApplySafeArea", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(canvas.GetComponent<BattleHudSafeArea>(), new object[] { area, screen, scale });
            return (root, scale);
        }

        private static void VerifyNoOverlapInSafeArea(RectTransform root, float logicalScale, params string[] names)
        {
            var targets = names.Select(n => root.GetComponentsInChildren<RectTransform>(true).Single(r => r.name == n)).ToArray();
            foreach (var target in targets)
                for (var cur = target; cur != root; cur = (RectTransform)cur.parent)
                    cur.gameObject.SetActive(true);

            LayoutRebuilder.ForceRebuildLayoutImmediate(root);
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4];
            var bounds = new Rect[targets.Length];
            for (var i = 0; i < targets.Length; i++)
            {
                var target = targets[i];
                target.GetWorldCorners(corners);
                var min = (Vector2)root.InverseTransformPoint(corners[0]);
                var max = (Vector2)root.InverseTransformPoint(corners[2]);
                bounds[i] = Rect.MinMaxRect(min.x, min.y, max.x, max.y);

                var safe = target;
                while (!safe.name.EndsWith(" Safe Area")) safe = (RectTransform)safe.parent;
                safe.GetWorldCorners(corners);
                var safeMin = (Vector2)root.InverseTransformPoint(corners[0]);
                var safeMax = (Vector2)root.InverseTransformPoint(corners[2]);
                Assert.That(min.x, Is.GreaterThanOrEqualTo(safeMin.x - 0.1f), target.name);
                Assert.That(min.y, Is.GreaterThanOrEqualTo(safeMin.y - 0.1f), target.name);
                Assert.That(max.x, Is.LessThanOrEqualTo(safeMax.x + 0.1f), target.name);
                Assert.That(max.y, Is.LessThanOrEqualTo(safeMax.y + 0.1f), target.name);

                if (target.TryGetComponent<Button>(out _) || target.TryGetComponent<Slider>(out _))
                {
                    Assert.That(bounds[i].width * logicalScale, Is.GreaterThanOrEqualTo(44f), target.name);
                    Assert.That(bounds[i].height * logicalScale, Is.GreaterThanOrEqualTo(44f), target.name);
                }

                for (var j = 0; j < i; j++)
                    Assert.That(bounds[i].Overlaps(bounds[j]), Is.False, $"{target.name} overlaps {targets[j].name}");
            }
        }

        private static void RestorePref(string key, bool existed, float value)
        {
            if (existed) PlayerPrefs.SetFloat(key, value);
            else PlayerPrefs.DeleteKey(key);
        }

        private static void RestorePrefInt(string key, bool existed, int value)
        {
            if (existed) PlayerPrefs.SetInt(key, value);
            else PlayerPrefs.DeleteKey(key);
        }
    }
}
