using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Veilward.Application;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;
using Veilward.Tests.Shared;
using Object = UnityEngine.Object;

namespace Veilward.Tests.PlayMode
{
    public sealed class MusicIntegrationPlayModeTests
    {
        private static readonly GridCoordinate FirstCell = new GridCoordinate(-4, 0);

        private string _directory;
        private WaveCheckpointStore _store;
        private bool _hadMaster, _hadMusic, _hadMute;
        private float _prevMaster, _prevMusic;
        private int _prevMute;

        [SetUp]
        public void SetUp()
        {
            _hadMaster = PlayerPrefs.HasKey(AudioPreferences.MasterKey);
            _hadMusic = PlayerPrefs.HasKey(AudioPreferences.MusicKey);
            _hadMute = PlayerPrefs.HasKey(AudioPreferences.MuteKey);
            _prevMaster = PlayerPrefs.GetFloat(AudioPreferences.MasterKey, AudioPreferences.DefaultMaster);
            _prevMusic = PlayerPrefs.GetFloat(AudioPreferences.MusicKey, AudioPreferences.DefaultMusic);
            _prevMute = PlayerPrefs.GetInt(AudioPreferences.MuteKey, 0);

            new AudioPreferences(1f, AudioPreferences.DefaultMusic, false).Save();

            _directory = Path.GetFullPath(Path.Combine("TestResults", "MusicTests", Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(_directory);
            _store = new WaveCheckpointStore(_directory);
            MainMenuController.CheckpointStoreFactory = () => _store;
            BattleSessionContext.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            MainMenuController.CheckpointStoreFactory = null;
            BattleSessionContext.Clear();

            if (VeilwardMusicPlayer.Instance != null)
            {
                Object.Destroy(VeilwardMusicPlayer.Instance.gameObject);
                yield return null;
            }

            if (_hadMaster) PlayerPrefs.SetFloat(AudioPreferences.MasterKey, _prevMaster);
            else PlayerPrefs.DeleteKey(AudioPreferences.MasterKey);
            if (_hadMusic) PlayerPrefs.SetFloat(AudioPreferences.MusicKey, _prevMusic);
            else PlayerPrefs.DeleteKey(AudioPreferences.MusicKey);
            if (_hadMute) PlayerPrefs.SetInt(AudioPreferences.MuteKey, _prevMute);
            else PlayerPrefs.DeleteKey(AudioPreferences.MuteKey);
            PlayerPrefs.Save();

            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        [UnityTest]
        public IEnumerator Ar1b03_SceneRoutingSingleOwnerCrossfadeAndWaveContinuity()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            yield return null;

            AssertSingleOwnerAndBoundedSources(MusicTrack.Menu);
            var owner = VeilwardMusicPlayer.Instance;
            Assert.That(owner.ActiveSource.clip, Is.SameAs(owner.Catalog.MenuMusic));
            Assert.That(owner.ActiveSource.isPlaying, Is.True);
            Assert.That(owner.ActiveSource.loop, Is.True);
            Assert.That(owner.ActiveSource.outputAudioMixerGroup, Is.SameAs(owner.Catalog.MusicGroup));

            Find<Button>("New Game Button").onClick.Invoke();
            yield return null;
            yield return null;

            AssertSingleOwnerAndBoundedSources(MusicTrack.Battle);
            Assert.That(VeilwardMusicPlayer.Instance, Is.SameAs(owner));
            Assert.That(owner.ActiveSource.clip, Is.SameAs(owner.Catalog.BattleMusic));
            Assert.That(owner.ActiveSource.isPlaying, Is.True);

            // Wait through crossfade completion and confirm outgoing source is cleanly stopped.
            var startUnscaled = Time.unscaledTime;
            while (Time.unscaledTime - startUnscaled < VeilwardMusicPlayer.CrossfadeSeconds + 0.15f)
            {
                yield return null;
            }
            Assert.That(owner.SecondarySource.isPlaying, Is.False);
            Assert.That(owner.SecondarySource.volume, Is.EqualTo(0f).Within(0.001f));
            Assert.That(owner.ActiveSource.volume, Is.EqualTo(1f).Within(0.01f));

            // Confirm starting element, build tower, run wave 1 -> WaveComplete -> Wave 2 without restarting music.
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var choice = battle.GetComponent<ElementChoiceController>();
            Assert.That(choice.SelectOption("flame"), Is.True);
            Find<Button>("Confirm Element Button").onClick.Invoke();
            yield return null;

            var beforeBuildSamples = owner.ActiveSource.timeSamples;
            Assert.That(battle.PlaceTower(new TowerDefinitionId("flame"), FirstCell).Success, Is.True);
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(owner.ActiveSource.clip, Is.SameAs(owner.Catalog.BattleMusic));
            Assert.That(owner.ActiveSource.timeSamples, Is.GreaterThan(beforeBuildSamples), "Building must not restart Combat music.");

            var beforeWaveSamples = owner.ActiveSource.timeSamples;
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            var sim = battle.Simulation;
            for (var tick = 0; tick < 5000 && sim.State.Phase == BattlePhase.Combat; tick++) sim.Step();
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
            Assert.That(owner.ActiveSource.clip, Is.SameAs(owner.Catalog.BattleMusic));
            Assert.That(owner.ActiveSource.timeSamples, Is.GreaterThan(beforeWaveSamples), "Wave completion must not restart Combat music.");

            Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.That(owner.ActiveSource.clip, Is.SameAs(owner.Catalog.BattleMusic));
            Assert.That(owner.ActiveSource.isPlaying, Is.True);

            // Return to MainMenu -> MenuMusic, then Continue -> BattleMusic, always <= 1 owner & <= 2 sources.
            Find<Button>("Pause Button").onClick.Invoke();
            yield return null;
            Find<Button>("Main Menu Button").onClick.Invoke();
            yield return null;
            yield return null;

            AssertSingleOwnerAndBoundedSources(MusicTrack.Menu);
            Assert.That(owner.ActiveSource.clip, Is.SameAs(owner.Catalog.MenuMusic));

            Find<Button>("Continue Button").onClick.Invoke();
            yield return null;
            yield return null;

            AssertSingleOwnerAndBoundedSources(MusicTrack.Battle);
            Assert.That(owner.ActiveSource.clip, Is.SameAs(owner.Catalog.BattleMusic));
        }

        [UnityTest]
        public IEnumerator Ar1b04_PauseBackgroundFocusLossTwoXAndResultDucking()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            yield return null;

            var owner = VeilwardMusicPlayer.Instance;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var pause = battle.GetComponent<BattlePauseController>();
            Assert.That(owner, Is.Not.Null);
            Assert.That(owner.ActiveSource.isPlaying, Is.True);

            // 1. Verify 2x Time.timeScale does not speed up or pitch-shift music.
            yield return new WaitForSecondsRealtime(0.15f);
            Time.timeScale = 2f;
            var t0 = Time.realtimeSinceStartup;
            var audio0 = owner.ActiveSource.time;
            yield return new WaitForSecondsRealtime(0.45f);
            var realElapsed = Time.realtimeSinceStartup - t0;
            var audioElapsed = owner.ActiveSource.time - audio0;
            Assert.That(owner.ActiveSource.pitch, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(audioElapsed / realElapsed, Is.InRange(0.75f, 1.25f),
                $"Music must progress at ~1x real time under Time.timeScale=2 (audio={audioElapsed:F3}s, real={realElapsed:F3}s).");
            Time.timeScale = 1f;

            // 2. Manual Pause freezes music sample position; background return does not auto-resume.
            pause.Pause();
            yield return null;
            Assert.That(owner.IsGameplayPaused, Is.True);
            Assert.That(owner.IsEffectivelyPaused, Is.True);
            Assert.That(owner.ActiveSource.isPlaying, Is.False);
            var pausedSamples = owner.ActiveSource.timeSamples;

            yield return new WaitForSecondsRealtime(0.20f);
            Assert.That(owner.ActiveSource.timeSamples, Is.EqualTo(pausedSamples), "Paused music must stay frozen.");

            pause.OnApplicationPause(true);
            owner.OnApplicationPause(true);
            yield return null;
            pause.OnApplicationPause(false);
            pause.OnApplicationFocus(true);
            owner.OnApplicationPause(false);
            owner.OnApplicationFocus(true);
            yield return null;
            Assert.That(pause.IsPaused, Is.True, "Background return must not clear latched pause.");
            Assert.That(owner.ActiveSource.isPlaying, Is.False, "Background return must not resume music while user-paused.");

            // Mute while paused -> Resume preserves Mute and resumes sample position.
            owner.SetPreferences(owner.Preferences.WithMuted(true), save: false);
            Assert.That(pause.Resume(), Is.True);
            yield return null;
            Assert.That(owner.ActiveSource.isPlaying, Is.True);
            Assert.That(owner.ActiveSource.mute, Is.True, "Resume must not clear user Mute.");
            owner.SetPreferences(owner.Preferences.WithMuted(false), save: false);
            Assert.That(owner.ActiveSource.mute, Is.False);
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(owner.ActiveSource.timeSamples, Is.GreaterThan(pausedSamples));

            // 3. Defeat/Victory terminal result smoothly ducks music; returning to MainMenu restores full level.
            var choice = battle.GetComponent<ElementChoiceController>();
            Assert.That(choice.SelectOption("flame"), Is.True);
            Find<Button>("Confirm Element Button").onClick.Invoke();
            var sim = battle.Simulation;
            var cp = sim.ExportCheckpoint();
            cp.phase = BattlePhase.Defeat;
            cp.baseHealth = 0;
            sim.RestoreCheckpoint(cp);
            yield return null;

            Assert.That(owner.IsResultDucked, Is.True);
            var waitStart = Time.unscaledTime;
            while (Time.unscaledTime - waitStart < VeilwardMusicPlayer.ResultDuckFadeSeconds + 0.25f)
            {
                yield return null;
            }
            Assert.That(owner.CurrentDuckGain, Is.EqualTo(VeilwardMusicPlayer.ResultDuckGain).Within(0.03f));
            Assert.That(owner.ActiveSource.isPlaying, Is.True);

            battle.ReturnToMenu();
            yield return null;
            yield return null;
            Assert.That(owner.IsResultDucked, Is.False);
            Assert.That(owner.CurrentDuckGain, Is.EqualTo(1f).Within(0.01f));
            Assert.That(owner.CurrentTrack, Is.EqualTo(MusicTrack.Menu));
        }

        [UnityTest]
        public IEnumerator Ar1b05_MainMenuAndPauseMusicControlsPersistAndBlockModalRaycasts()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            yield return null;

            var menuPanel = Object.FindFirstObjectByType<MusicSettingsPanel>();
            Assert.That(menuPanel, Is.Not.Null);
            Assert.That(menuPanel.IsOpen, Is.False);

            menuPanel.OpenButton.onClick.Invoke();
            yield return null;
            Assert.That(menuPanel.IsOpen, Is.True);

            // Raycast over New Game Button must be blocked by Music Settings Overlay.
            Canvas.ForceUpdateCanvases();
            var newGameRect = (RectTransform)Find<Button>("New Game Button").transform;
            var pt = RectTransformUtility.WorldToScreenPoint(null, newGameRect.TransformPoint(newGameRect.rect.center));
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = pt }, hits);
            Assert.That(hits.Select(h => h.gameObject.name), Does.Contain("Music Settings Overlay"));
            Assert.That(hits[0].gameObject.name, Is.Not.EqualTo("New Game Button"));

            menuPanel.VolumeSlider.value = 0.42f;
            yield return null;
            Assert.That(Find<Text>("Music Volume Value").text, Is.EqualTo("42%"));

            menuPanel.MuteButton.onClick.Invoke();
            yield return null;
            Assert.That(Find<Text>("Music Volume Value").text, Is.EqualTo("Muted"));
            Assert.That(VeilwardMusicPlayer.Instance.ActiveSource.mute, Is.True);

            menuPanel.MuteButton.onClick.Invoke();
            yield return null;
            Assert.That(Find<Text>("Music Volume Value").text, Is.EqualTo("42%"));
            Assert.That(VeilwardMusicPlayer.Instance.ActiveSource.mute, Is.False);

            menuPanel.CloseButton.onClick.Invoke();
            yield return null;
            Assert.That(menuPanel.IsOpen, Is.False);
            Assert.That(AudioPreferences.Load().Music, Is.EqualTo(0.42f).Within(0.005f));

            // Enter Battle, open Pause, verify synced 42%, change to 64%, close Pause and verify persistence.
            Find<Button>("New Game Button").onClick.Invoke();
            yield return null;
            yield return null;

            Find<Button>("Pause Button").onClick.Invoke();
            yield return null;
            var pausePanel = Object.FindFirstObjectByType<MusicSettingsPanel>();
            Assert.That(pausePanel, Is.Not.Null);
            Assert.That(pausePanel.VolumeSlider.value, Is.EqualTo(0.42f).Within(0.005f));
            Assert.That(Find<Text>("Pause Music Value").text, Is.EqualTo("42%"));

            pausePanel.VolumeSlider.value = 0.64f;
            yield return null;
            Assert.That(Find<Text>("Pause Music Value").text, Is.EqualTo("64%"));

            Find<Button>("Resume Button").onClick.Invoke();
            yield return null;
            Assert.That(AudioPreferences.Load().Music, Is.EqualTo(0.64f).Within(0.005f));

            // Ensure checkpoint file contains no audio settings.
            if (File.Exists(_store.PrimaryPath))
            {
                var cpText = File.ReadAllText(_store.PrimaryPath);
                Assert.That(cpText, Does.Not.Contain("Veilward.Audio"));
                Assert.That(cpText, Does.Not.Contain("MusicVolume"));
            }
        }

        [UnityTest]
        public IEnumerator Ar1b02_RealUnityAudioSourceWrapsImportedVorbisAcrossSeamsWithPauseNearSeam()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            yield return null;

            var owner = VeilwardMusicPlayer.Instance;
            Assert.That(owner, Is.Not.Null);
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var pause = battle.GetComponent<BattlePauseController>();

            // Test BOTH BattleMusic and MenuMusic real imported Vorbis Streaming clips across loop seams via AudioRenderer.
            foreach (var track in new[] { MusicTrack.Battle, MusicTrack.Menu })
            {
                owner.RequestTrack(track, restartIfSame: true);
                yield return null;
                var source = owner.ActiveSource;
                var clip = source.clip;
                Assert.That(clip, Is.Not.Null);
                Assert.That(clip.loadType, Is.EqualTo(AudioClipLoadType.Streaming));

                var prevCaptureRate = Time.captureFramerate;
                var rendererStarted = false;
                try
                {
                    Time.captureFramerate = 30;
                    rendererStarted = AudioRenderer.Start();
                    Assert.That(rendererStarted, Is.True, "AudioRenderer.Start() must succeed in Editor PlayMode.");

                    var channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;

                    // Seam 1: natural uninterrupted wrap from (length - 0.30s) across 0.0s into cycle 2.
                    source.time = clip.length - 0.30f;
                    var preSamples = source.timeSamples;
                    var seam1Samples = new List<float>(48000 * 2);
                    var wrapped1 = false;
                    for (var frame = 0; frame < 24; frame++)
                    {
                        yield return null;
                        CaptureFrameSamples(channels, seam1Samples);
                        if (source.timeSamples < preSamples) wrapped1 = true;
                    }
                    Assert.That(wrapped1, Is.True, $"{track}: AudioSource did not wrap across Seam 1.");
                    Assert.That(source.isPlaying, Is.True, $"{track}: AudioSource stopped after Seam 1.");
                    AssertAudioHealthy(seam1Samples, $"{track} Seam 1");

                    // Seam 2: Pause 0.12s before seam, verify digital silence while paused, then Resume right across Seam 2.
                    source.time = clip.length - 0.12f;
                    yield return null;
                    var dummy = new List<float>();
                    CaptureFrameSamples(channels, dummy);

                    pause.Pause();
                    yield return null;
                    var pausedBuf = new List<float>();
                    for (var frame = 0; frame < 4; frame++)
                    {
                        yield return null;
                        CaptureFrameSamples(channels, pausedBuf);
                    }
                    var pausedPeak = pausedBuf.Count > 0 ? pausedBuf.Max(Mathf.Abs) : 0f;
                    Assert.That(pausedPeak, Is.LessThan(0.005f), $"{track}: Pause near seam must silence Unity audio output.");

                    var beforeResumeSamples = source.timeSamples;
                    Assert.That(pause.Resume(), Is.True);
                    var seam2Samples = new List<float>(48000 * 2);
                    var wrapped2 = false;
                    for (var frame = 0; frame < 20; frame++)
                    {
                        yield return null;
                        CaptureFrameSamples(channels, seam2Samples);
                        if (source.timeSamples < beforeResumeSamples) wrapped2 = true;
                    }
                    Assert.That(wrapped2, Is.True, $"{track}: AudioSource did not wrap across Seam 2 after Pause/Resume.");
                    Assert.That(source.isPlaying, Is.True, $"{track}: AudioSource stopped after Seam 2.");
                    AssertAudioHealthy(seam2Samples, $"{track} Seam 2 (after Pause/Resume)");
                }
                finally
                {
                    if (rendererStarted) AudioRenderer.Stop();
                    Time.captureFramerate = prevCaptureRate;
                }
            }
        }

        [UnityTest]
        public IEnumerator Ar1b06_ActiveMusicPreservesDeterministicFlameVictoryTrace()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            yield return null;

            Assert.That(VeilwardMusicPlayer.Instance, Is.Not.Null);
            Assert.That(VeilwardMusicPlayer.Instance.ActiveSource.isPlaying, Is.True);

            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var field = typeof(BattleSceneController).GetField("scenario",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var config = (BattleScenarioConfig)field.GetValue(battle);
            var run1 = new AbilityBossTrace.Run(config.CreateSimulation(), BossMissionScript.Load("flame"));
            var run2 = new AbilityBossTrace.Run(config.CreateSimulation(), BossMissionScript.Load("flame"));
            run1.Play();
            run2.Play();

            Assert.That(run1.sim.State.Phase, Is.EqualTo(BattlePhase.Victory));
            Assert.That(run2.sim.State.Phase, Is.EqualTo(BattlePhase.Victory));
            Assert.That(run1.sim.State.Tick, Is.EqualTo(run2.sim.State.Tick));
            Assert.That(run1.sim.State.Gold, Is.EqualTo(run2.sim.State.Gold));
            Assert.That(run1.sim.State.Kills, Is.EqualTo(run2.sim.State.Kills));
            Assert.That(run1.sim.State.BaseHealth, Is.EqualTo(run2.sim.State.BaseHealth));
            Assert.That(VeilwardMusicPlayer.Instance.ActiveSource.isPlaying, Is.True);
        }

        private static void CaptureFrameSamples(int channels, List<float> sink)
        {
            var count = AudioRenderer.GetSampleCountForCaptureFrame();
            if (count <= 0) return;
            using var buffer = new NativeArray<float>(count * channels, Allocator.Temp);
            if (AudioRenderer.Render(buffer))
            {
                for (var i = 0; i < buffer.Length; i++) sink.Add(buffer[i]);
            }
        }

        private static void AssertAudioHealthy(List<float> samples, string label)
        {
            Assert.That(samples.Count, Is.GreaterThan(1000), $"{label}: expected rendered audio samples.");
            var peak = 0f;
            var sumSq = 0.0;
            for (var i = 0; i < samples.Count; i++)
            {
                var v = samples[i];
                Assert.That(float.IsFinite(v), Is.True, $"{label}: non-finite sample at {i}.");
                var av = Mathf.Abs(v);
                if (av > peak) peak = av;
                sumSq += (double)v * v;
            }

            var rms = Math.Sqrt(sumSq / samples.Count);
            var rmsDb = 20.0 * Math.Log10(Math.Max(1e-12, rms));
            Assert.That(peak, Is.LessThan(0.995f), $"{label}: digital clipping detected (peak={peak:F4}).");
            Assert.That(rmsDb, Is.GreaterThan(-45.0), $"{label}: unexpectedly silent audio (rms={rmsDb:F2} dBFS).");
        }

        private static void AssertSingleOwnerAndBoundedSources(MusicTrack expectedTrack)
        {
            var owners = Object.FindObjectsByType<VeilwardMusicPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.That(owners.Length, Is.EqualTo(1), "Must maintain strictly one VeilwardMusicPlayer owner.");
            Assert.That(owners[0].CurrentTrack, Is.EqualTo(expectedTrack));
            Assert.That(owners[0].SourceCount, Is.LessThanOrEqualTo(VeilwardMusicPlayer.MaxMusicSources));
            var allSources = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.That(allSources.Length, Is.LessThanOrEqualTo(VeilwardMusicPlayer.MaxMusicSources),
                "No zombie or duplicate AudioSources may exist.");
        }

        private static T Find<T>(string name) where T : Component =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(v => v.name == name);
    }
}
