// Executed inside the running Unity Editor via `unity command script run`.
// Captures real GameView frames + actual Unity master audio output via UnityEngine.AudioRenderer,
// plus explicit imported Vorbis Streaming loop-seam captures (with Pause/Resume near Seam 2).
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;
using Object = UnityEngine.Object;

public sealed class RecordMusicEvidence : MonoBehaviour
{
    private const string CaptureRoot = "TestResults/audio-rework1b/capture";
    private const int FrameRate = 24;
    private const int VideoWidth = 1024;
    private const int VideoHeight = 576;

    private readonly List<object> _marks = new List<object>();
    private readonly List<string> _errors = new List<string>();
    private readonly Dictionary<string, object> _seamResults = new Dictionary<string, object>();

    private BinaryWriter _videoAudio;
    private BinaryWriter _activeSeamAudio;
    private MethodInfo _encodePng;
    private MethodInfo _prepareGameView;
    private WaveCheckpointStore _store;

    private bool _hadMaster, _hadMusic, _hadMute;
    private float _prevMaster, _prevMusic;
    private int _prevMute;
    private int _oldCaptureFramerate;
    private int _frames;
    private long _videoSamples;
    private float _videoPeak;
    private bool _rendererActive;
    private bool _recordingVideo;
    private bool _finished;
    private int _maxOwners;
    private int _maxSources;

    private BattleSceneController Battle => FindFirstObjectByType<BattleSceneController>();
    private VeilwardMusicPlayer MusicOwner => VeilwardMusicPlayer.Instance;

    public static string Begin()
    {
        if (!EditorApplication.isPlaying)
            throw new InvalidOperationException("Editor must be in Play Mode.");
        if (Directory.Exists(CaptureRoot))
            Directory.Delete(CaptureRoot, true);
        Directory.CreateDirectory(CaptureRoot + "/frames");
        Directory.CreateDirectory(CaptureRoot + "/screenshots");

        var host = new GameObject("AUDIO.REWORK.1b Evidence Recorder");
        DontDestroyOnLoad(host);
        var rec = host.AddComponent<RecordMusicEvidence>();
        rec._store = new WaveCheckpointStore(Path.GetFullPath(CaptureRoot + "/saves"));
        MainMenuController.CheckpointStoreFactory = () => rec._store;

        rec._hadMaster = PlayerPrefs.HasKey(AudioPreferences.MasterKey);
        rec._hadMusic = PlayerPrefs.HasKey(AudioPreferences.MusicKey);
        rec._hadMute = PlayerPrefs.HasKey(AudioPreferences.MuteKey);
        rec._prevMaster = PlayerPrefs.GetFloat(AudioPreferences.MasterKey, AudioPreferences.DefaultMaster);
        rec._prevMusic = PlayerPrefs.GetFloat(AudioPreferences.MusicKey, AudioPreferences.DefaultMusic);
        rec._prevMute = PlayerPrefs.GetInt(AudioPreferences.MuteKey, 0);
        new AudioPreferences(1f, 0.78f, false).Save();

        rec._oldCaptureFramerate = Time.captureFramerate;
        rec._videoAudio = new BinaryWriter(File.OpenWrite(CaptureRoot + "/video_mix.f32"));

        var pipeline = AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("Unity.Pipeline.Editor.Commands.Capture.CaptureCommands"))
            .First(t => t != null);
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
        rec._encodePng = pipeline.GetMethod("EncodeScreenToPng", flags);
        rec._prepareGameView = pipeline.GetMethod("PrepareGameView", flags);

        Application.logMessageReceived += rec.OnLog;
        rec.StartCoroutine(rec.RunAll());
        return CaptureRoot;
    }

    private IEnumerator RunAll()
    {
        // Destroy any stale persistent music player so MainMenu starts clean with fresh prefs.
        if (VeilwardMusicPlayer.Instance != null)
        {
            Destroy(VeilwardMusicPlayer.Instance.gameObject);
            yield return null;
        }

        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return WaitUntil(() => MusicOwner != null && MusicOwner.ActiveSource != null && MusicOwner.ActiveSource.isPlaying);

        Time.captureFramerate = FrameRate;
        _rendererActive = AudioRenderer.Start();
        Need(_rendererActive, "AudioRenderer.Start() failed.");
        _recordingVideo = true;
        StartCoroutine(CaptureLoop());

        // 1. MainMenu playing MenuMusic
        Mark("mainmenu-start");
        yield return Hold(3.2f);
        SaveScreenshot("01-mainmenu.png");

        // 2. MainMenu Music Settings: volume change, mute (audible silence), unmute, close
        Click("Music Button");
        Mark("mainmenu-music-open");
        yield return Hold(0.8f);
        Find<Slider>("Music Volume Slider").value = 0.42f;
        Mark("mainmenu-volume-42");
        yield return Hold(1.2f);
        SaveScreenshot("02-mainmenu-music-modal.png");

        Click("Music Mute Button");
        Mark("mainmenu-muted");
        yield return Hold(1.4f);

        Click("Music Mute Button");
        Mark("mainmenu-unmuted-42");
        yield return Hold(1.1f);

        Find<Slider>("Music Volume Slider").value = 0.80f;
        Mark("mainmenu-volume-80");
        yield return Hold(0.8f);

        Click("Music Close Button");
        Mark("mainmenu-music-close");
        yield return Hold(0.5f);

        // 3. Transition MainMenu -> Battle (New Game), crossfade to BattleMusic
        Click("New Game Button");
        Mark("transition-new-game");
        yield return WaitUntil(() => Battle != null && Battle.Simulation != null);
        Mark("battle-entered");
        yield return Hold(1.0f);

        // Confirm starting element FLAME, place 2 FLAME towers, run Wave 1 -> WaveComplete -> Next Wave
        var choice = Battle.GetComponent<ElementChoiceController>();
        Need(choice.SelectOption("flame"), "Select FLAME starting resonance.");
        Click("Confirm Element Button");
        Mark("battle-flame-chosen");
        yield return Hold(0.6f);

        var samplesBeforeBuild = MusicOwner.ActiveSource.timeSamples;
        Need(Battle.PlaceTower(new TowerDefinitionId("flame"), new GridCoordinate(-4, 0)).Success, "Place FLAME #1");
        Need(Battle.PlaceTower(new TowerDefinitionId("flame"), new GridCoordinate(-2, 0)).Success, "Place FLAME #2");
        Mark("battle-towers-built");
        yield return Hold(0.6f);

        Click("Start Wave Button");
        Mark("battle-wave1-start");
        yield return Hold(4.0f);
        SaveScreenshot("03-battle-combat.png");

        // Wait until Wave 1 finishes naturally (or step fast after enough real combat frames to keep video crisp)
        var sim = Battle.Simulation;
        yield return WaitUntil(() => sim.State.Phase != BattlePhase.Combat, 24f);
        Mark("battle-wave1-complete");
        yield return Hold(1.0f);
        Need(MusicOwner.ActiveSource.timeSamples > samplesBeforeBuild, "BattleMusic must continue without restarting across Wave 1.");

        if (sim.State.Phase == BattlePhase.WaveComplete)
        {
            Click("Next Wave Button");
            Mark("battle-wave2-prep");
            yield return Hold(1.4f);
        }

        // 4. Pause -> frozen audio + inline Music slider + Mute/Unmute + Resume
        var samplesBeforePause = MusicOwner.ActiveSource.timeSamples;
        Click("Pause Button");
        Mark("battle-paused");
        yield return Hold(1.3f);
        SaveScreenshot("04-battle-pause-music.png");

        Find<Slider>("Pause Music Slider").value = 0.55f;
        Mark("pause-volume-55");
        yield return Hold(0.6f);
        Click("Pause Mute Button");
        Mark("pause-muted");
        yield return Hold(0.6f);
        Click("Pause Mute Button");
        Mark("pause-unmuted-55");
        yield return Hold(0.5f);

        Click("Resume Button");
        Mark("battle-resumed");
        yield return Hold(2.2f);
        Need(MusicOwner.ActiveSource.timeSamples >= samplesBeforePause, "Resume must continue from preserved sample position.");

        // 5. Pause -> MainMenu (crossfade back to MenuMusic) -> Continue back to Battle
        Click("Pause Button");
        yield return Hold(0.3f);
        Click("Main Menu Button");
        Mark("return-to-mainmenu");
        yield return WaitUntil(() => FindFirstObjectByType<MainMenuController>() != null);
        yield return Hold(2.4f);

        Click("Continue Button");
        Mark("continue-to-battle");
        yield return WaitUntil(() => Battle != null && Battle.Simulation != null);
        yield return Hold(2.6f);

        // End continuous video recording; switch to dedicated real Unity AudioRenderer seam audit!
        _recordingVideo = false;
        _videoAudio.Flush();
        _videoAudio.Dispose();
        _videoAudio = null;

        yield return RunRealUnitySeamCapture(MusicTrack.Battle, "battle_seam.f32");
        yield return RunRealUnitySeamCapture(MusicTrack.Menu, "menu_seam.f32");

        Finish();
    }

    private IEnumerator RunRealUnitySeamCapture(MusicTrack track, string pcmFilename)
    {
        var owner = MusicOwner;
        owner.SetPreferences(new AudioPreferences(1f, 0.80f, false), save: false);
        owner.SetGameplayPaused(false);
        owner.SetResultDucking(false);
        owner.RequestTrack(track, restartIfSame: true);

        // Wait until crossfade completes in real unscaled time so ONLY the target clip is audible!
        var waitDeadline = Time.realtimeSinceStartup + 3.0f;
        while ((owner.SecondarySource != null && owner.SecondarySource.isPlaying) && Time.realtimeSinceStartup < waitDeadline)
        {
            yield return null;
        }
        yield return null;

        var src = owner.ActiveSource;
        var clip = src.clip;
        var path = CaptureRoot + "/" + pcmFilename;
        long totalFloats = 0;
        var seam1Wrapped = false;
        var seam2Wrapped = false;
        var seam1WrapFrom = 0;
        var seam1WrapTo = 0;
        var seam2WrapFrom = 0;
        var seam2WrapTo = 0;
        var pauseSamplesStart = 0L;
        var pauseSamplesEnd = 0L;

        // Play 100% NATURALLY (zero seek!) across TWO full loop boundaries of the imported Vorbis Streaming clip.
        // Record exact AudioRenderer PCM in a window around Seam 1 ([-2.0s .. +2.0s]) and Seam 2 ([-0.8s .. Pause(0.6s) .. Resume .. +2.0s]).
        var seam1WindowStart = clip.samples - Mathf.RoundToInt(2.0f * clip.frequency);
        var seam1WindowEnd = Mathf.RoundToInt(2.0f * clip.frequency);
        var seam2WindowStart = clip.samples - Mathf.RoundToInt(0.95f * clip.frequency);
        var seam2PauseTrigger = clip.samples - Mathf.RoundToInt(0.35f * clip.frequency);
        var seam2WindowEnd = Mathf.RoundToInt(2.0f * clip.frequency);

        using (var writer = new BinaryWriter(File.OpenWrite(path)))
        {
            var prevSamples = src.timeSamples;
            // Allow generous capture frames per phase so natural unseeked playback reaches both Seam 1 and Seam 2 cleanly.
            var maxFrames = Mathf.RoundToInt((clip.length * 4.0f) * FrameRate);

            // Phase 1: Natural continuous playback to Seam 1 and +2.0s into Cycle 2
            for (var f = 0; f < maxFrames; f++)
            {
                yield return null;
                var cur = src.timeSamples;
                if (!seam1Wrapped && cur < prevSamples && prevSamples > clip.samples / 2)
                {
                    seam1Wrapped = true;
                    seam1WrapFrom = prevSamples;
                    seam1WrapTo = cur;
                }

                var inSeam1Window = (!seam1Wrapped && cur >= seam1WindowStart) || (seam1Wrapped && cur <= seam1WindowEnd);
                _activeSeamAudio = inSeam1Window ? writer : null;
                prevSamples = cur;

                if (seam1Wrapped && cur > seam1WindowEnd)
                {
                    _activeSeamAudio = null;
                    break;
                }
            }

            // Phase 2: Continue naturally through Cycle 2 until ~0.95s before Seam 2, Pause ~0.35s before Seam 2, then Resume across Seam 2
            var didPauseNearSeam2 = false;
            var pauseFramesLeft = 0;
            for (var f = 0; f < maxFrames; f++)
            {
                yield return null;
                var cur = src.timeSamples;

                if (!didPauseNearSeam2 && !seam2Wrapped && cur >= seam2PauseTrigger)
                {
                    didPauseNearSeam2 = true;
                    _activeSeamAudio = writer;
                    pauseSamplesStart = writer.BaseStream.Position / sizeof(float);
                    owner.SetGameplayPaused(true);
                    pauseFramesLeft = Mathf.RoundToInt(0.60f * FrameRate);
                    prevSamples = cur;
                    continue;
                }

                if (pauseFramesLeft > 0)
                {
                    pauseFramesLeft--;
                    if (pauseFramesLeft == 0)
                    {
                        pauseSamplesEnd = writer.BaseStream.Position / sizeof(float);
                        owner.SetGameplayPaused(false);
                    }
                    continue;
                }

                if (!seam2Wrapped && cur < prevSamples && prevSamples > clip.samples / 2)
                {
                    seam2Wrapped = true;
                    seam2WrapFrom = prevSamples;
                    seam2WrapTo = cur;
                }

                var inSeam2Window = (!seam2Wrapped && cur >= seam2WindowStart) || (seam2Wrapped && cur <= seam2WindowEnd);
                _activeSeamAudio = inSeam2Window ? writer : null;
                prevSamples = cur;

                if (seam2Wrapped && cur > seam2WindowEnd)
                {
                    _activeSeamAudio = null;
                    break;
                }
            }

            _activeSeamAudio = null;
            writer.Flush();
            totalFloats = writer.BaseStream.Position / sizeof(float);
        }

        _seamResults[track.ToString()] = new
        {
            clipName = clip.name,
            clipLengthSec = clip.length,
            clipSamples = clip.samples,
            loadType = clip.loadType.ToString(),
            naturalNoSeek = true,
            seam1Wrapped,
            seam1WrapFrom,
            seam1WrapTo,
            seam2Wrapped,
            seam2WrapFrom,
            seam2WrapTo,
            pcmFile = pcmFilename,
            totalFloats,
            pauseFloatStart = pauseSamplesStart,
            pauseFloatEnd = pauseSamplesEnd
        };
    }

    private IEnumerator CaptureLoop()
    {
        while (_rendererActive)
        {
            yield return new WaitForEndOfFrame();
            if (!_rendererActive) yield break;

            var count = AudioRenderer.GetSampleCountForCaptureFrame();
            if (count > 0)
            {
                using var frame = new NativeArray<float>(count, Allocator.Temp);
                Need(AudioRenderer.Render(frame), "AudioRenderer.Render failed.");
                if (_recordingVideo && _videoAudio != null)
                {
                    for (var i = 0; i < frame.Length; i++)
                    {
                        var s = frame[i];
                        _videoAudio.Write(s);
                        var a = Mathf.Abs(s);
                        if (a > _videoPeak) _videoPeak = a;
                    }
                    _videoSamples += frame.Length;
                }
                else if (_activeSeamAudio != null)
                {
                    for (var i = 0; i < frame.Length; i++)
                    {
                        _activeSeamAudio.Write(frame[i]);
                    }
                }
            }

            if (_recordingVideo)
            {
                _prepareGameView.Invoke(null, null);
                var png = (byte[])_encodePng.Invoke(null, new object[] { VideoWidth, VideoHeight });
                File.WriteAllBytes($"{CaptureRoot}/frames/{_frames:D05}.png", png);
                _frames++;

                var owners = FindObjectsByType<VeilwardMusicPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
                var sources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
                if (owners > _maxOwners) _maxOwners = owners;
                if (sources > _maxSources) _maxSources = sources;
            }
        }
    }

    private void SaveScreenshot(string filename)
    {
        _prepareGameView.Invoke(null, null);
        var png = (byte[])_encodePng.Invoke(null, new object[] { VideoWidth, VideoHeight });
        File.WriteAllBytes(CaptureRoot + "/screenshots/" + filename, png);
    }

    private void Mark(string label)
    {
        var owner = MusicOwner;
        _marks.Add(new
        {
            label,
            frame = _frames,
            timeSec = Math.Round((double)_frames / FrameRate, 3),
            scene = SceneManager.GetActiveScene().name,
            track = owner != null ? owner.CurrentTrack.ToString() : "none",
            clip = owner != null && owner.ActiveSource != null && owner.ActiveSource.clip != null ? owner.ActiveSource.clip.name : "none",
            playing = owner != null && owner.ActiveSource != null && owner.ActiveSource.isPlaying,
            muted = owner != null && owner.Preferences.Muted,
            volume = owner != null ? owner.Preferences.Music : 0f,
            timeSamples = owner != null && owner.ActiveSource != null ? owner.ActiveSource.timeSamples : 0
        });
    }

    private void Finish()
    {
        if (_finished) return;
        _finished = true;
        AudioSettings.GetDSPBufferSize(out var dspBufLen, out var dspNumBufs);
        var rp = GraphicsSettings.currentRenderPipeline;
        File.WriteAllText(CaptureRoot + "/manifest.json", JsonConvert.SerializeObject(new
        {
            frameRate = FrameRate,
            width = VideoWidth,
            height = VideoHeight,
            frames = _frames,
            sampleRate = AudioSettings.outputSampleRate,
            speakerMode = AudioSettings.speakerMode.ToString(),
            dspBufferLength = dspBufLen,
            dspNumBuffers = dspNumBufs,
            qualityLevel = QualitySettings.names[QualitySettings.GetQualityLevel()],
            effectiveRenderPipeline = rp != null ? rp.name : "Built-in",
            videoSamples = _videoSamples,
            videoPeak = _videoPeak,
            maxMusicOwners = _maxOwners,
            maxAudioSources = _maxSources,
            marks = _marks,
            seams = _seamResults,
            errors = _errors
        }, Formatting.Indented));
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        Application.logMessageReceived -= OnLog;
        if (_rendererActive) AudioRenderer.Stop();
        _rendererActive = false;
        _videoAudio?.Dispose();
        MainMenuController.CheckpointStoreFactory = null;
        Time.captureFramerate = _oldCaptureFramerate;

        if (_hadMaster) PlayerPrefs.SetFloat(AudioPreferences.MasterKey, _prevMaster);
        else PlayerPrefs.DeleteKey(AudioPreferences.MasterKey);
        if (_hadMusic) PlayerPrefs.SetFloat(AudioPreferences.MusicKey, _prevMusic);
        else PlayerPrefs.DeleteKey(AudioPreferences.MusicKey);
        if (_hadMute) PlayerPrefs.SetInt(AudioPreferences.MuteKey, _prevMute);
        else PlayerPrefs.DeleteKey(AudioPreferences.MuteKey);
        PlayerPrefs.Save();
    }

    private void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            _errors.Add(message);
    }

    private static IEnumerator WaitUntil(Func<bool> ready, float maxSeconds = 12f)
    {
        var left = Mathf.RoundToInt(maxSeconds * FrameRate);
        while (!ready() && left-- > 0) yield return null;
        Need(ready(), "Timed out waiting for expected Unity PlayMode state.");
    }

    private static IEnumerator Hold(float seconds)
    {
        var count = Mathf.RoundToInt(seconds * FrameRate);
        for (var i = 0; i < count; i++) yield return null;
    }

    private static void Click(string name)
    {
        var btn = Find<Button>(name);
        Need(btn.IsInteractable(), "Button not interactable: " + name);
        btn.onClick.Invoke();
    }

    private static T Find<T>(string name) where T : Component =>
        FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(o => o.name == name);

    private static void Need(bool cond, string msg)
    {
        if (!cond) throw new InvalidOperationException(msg);
    }
}
