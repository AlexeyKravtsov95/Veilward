// Invoked by the resident Editor Pipeline. Captures GameView and the engine's master output per frame.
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
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;

public sealed class RecordGameplayAudio : MonoBehaviour
{
    private const string Root = "TestResults/audio49/capture";
    private const string Prefix = "Veilward.Audio.v1.";
    private const int FrameRate = 24;
    private const int Width = 1024;
    private const int Height = 576;
    private static readonly string[] Levels = { "Master", "Music", "Sfx" };
    private static readonly string[] Mutes = { "Mute", "MuteAll" };
    private readonly List<object> _marks = new List<object>();
    private readonly HashSet<string> _observedClips = new HashSet<string>();
    private readonly Dictionary<string, int> _maximumVoices = new Dictionary<string, int>();
    private readonly Dictionary<string, object> _budgetAtPeak = new Dictionary<string, object>();
    private readonly List<string> _errors = new List<string>();
    private BinaryWriter _audio;
    private MethodInfo _capture;
    private MethodInfo _prepare;
    private WaveCheckpointStore _store;
    private bool[] _had;
    private float[] _before;
    private int[] _mutes;
    private int _oldRate;
    private int _frames;
    private long _samples;
    private float _peak;
    private bool _started;
    private bool _finished;
    private string _stage = "menu-loop";
    private string _root;
    private bool _comparison;
    private BattleSimulation _observedSimulation;
    private int _observedHealth;
    private readonly List<object> _heartLosses = new List<object>();
    private const string Baseline = "TestResults/audio49/before";

    private BattleSceneController Battle => FindFirstObjectByType<BattleSceneController>();
    private VeilwardMusicPlayer Owner => VeilwardMusicPlayer.Instance;

    public static string Begin() => StartRecorder(false);
    public static string Before() => StartRecorder(true);

    public static string ComparisonBefore() => StartRecorder(false, "before");
    public static string ComparisonAfter() => StartRecorder(false, "after");
    public static string ComparisonTimbres() => StartRecorder(false, "timbres");

    private static string StartRecorder(bool beforeUi, string comparison = null)
    {
        var root = beforeUi ? Baseline : comparison == null ? Root : "TestResults/audio49/mix-" + comparison;
        if (!EditorApplication.isPlaying || (!beforeUi && Directory.Exists(root)))
            throw new InvalidOperationException("Use a new capture directory and a running Editor Play Mode.");
        Directory.CreateDirectory(beforeUi ? root : root + "/frames");
        var host = new GameObject("Gameplay audio evidence recorder");
        DontDestroyOnLoad(host);
        var recorder = host.AddComponent<RecordGameplayAudio>();
        recorder._root = root;
        recorder._comparison = comparison != null;
        recorder._store = new WaveCheckpointStore(Path.GetFullPath(root + "/saves"));
        MainMenuController.CheckpointStoreFactory = () => recorder._store;
        recorder._had = Levels.Concat(Mutes).Select(key => PlayerPrefs.HasKey(Prefix + key)).ToArray();
        recorder._before = Levels.Select(key => PlayerPrefs.GetFloat(Prefix + key)).ToArray();
        recorder._mutes = Mutes.Select(key => PlayerPrefs.GetInt(Prefix + key)).ToArray();
        foreach (var key in Levels.Concat(Mutes)) PlayerPrefs.DeleteKey(Prefix + key);
        recorder._oldRate = Time.captureFramerate;
        if (!beforeUi) recorder._audio = new BinaryWriter(File.Create(root + "/mix.f32"));
        var pipeline = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType("Unity.Pipeline.Editor.Commands.Capture.CaptureCommands"))
            .First(type => type != null);
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
        recorder._capture = pipeline.GetMethod("EncodeScreenToPng", flags);
        recorder._prepare = pipeline.GetMethod("PrepareGameView", flags);
        Application.logMessageReceived += recorder.TrackErrors;
        recorder.StartCoroutine(beforeUi ? recorder.RecordBaseline() :
            recorder._comparison ? recorder.CompareMix() : recorder.Run());
        return root;
    }

    private IEnumerator RecordBaseline()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return null;
        Click("Music Button");
        yield return new WaitForEndOfFrame();
        Screenshot(Baseline + "/menu.png");
        Click("Music Close Button");
        Click("New Game Button");
        yield return WaitUntil(() => Battle != null && Battle.Simulation != null);
        Click("Pause Button");
        yield return new WaitForEndOfFrame();
        Screenshot(Baseline + "/pause.png");
        Finish();
    }

    private IEnumerator Run()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return WaitUntil(() => Music() != null);
        Owner.SetPreferences(new AudioPreferences(1f, AudioPreferences.DefaultMusic, false));
        StartCapture();

        Mark("menu-music");
        yield return Hold(1.0f);
        Click("Music Button");
        Mark("menu-audio");
        yield return Hold(.75f);
        Screenshot(_root + "/menu.png");
        Click("Mute All Button");
        Mark("mute-all");
        yield return Hold(1.2f);
        Click("Mute All Button");
        Mark("unmute-all");
        yield return Hold(1.1f);
        Click("Music Close Button");
        Click("New Game Button");
        yield return WaitUntil(() => Battle != null && Battle.Simulation != null);
        yield return Hold(.9f);

        Click("Pause Button");
        yield return new WaitForEndOfFrame();
        Screenshot(_root + "/pause.png");
        Click("Resume Button");
        var battle = Battle;
        var sim = battle.Simulation;
        Need(battle.GetComponent<ElementChoiceController>().SelectOption("flame"), "Select FLAME.");
        Click("Confirm Element Button");
        var flame = new TowerDefinitionId("flame");
        Need(battle.PlaceTower(flame, new GridCoordinate(-4, 0)).Success, "Place FLAME #1.");
        Mark("ordinary-build");
        yield return Hold(.6f);
        Need(battle.PlaceTower(flame, new GridCoordinate(-2, 0)).Success, "Place FLAME #2.");
        yield return Hold(.5f);
        Click("Start Wave Button");
        Mark("ordinary-wave");
        yield return WaitUntil(() => sim.State.Enemies.Count > 0);
        yield return Hold(1.65f);
        yield return CastAtFirstEnemy();
        Mark("ordinary-seal");
        yield return Hold(1.25f);

        Click("Pause Button");
        Mark("pause");
        yield return Hold(1.15f);
        Find<Slider>("Pause SFX Slider").value = .55f;
        Mark("sfx-preview");
        yield return Hold(.75f);
        Find<Slider>("Pause SFX Slider").value = AudioPreferences.DefaultSfx;
        yield return Hold(.5f);
        Click("Resume Button");
        Mark("resume");
        yield return WaitUntil(() => sim.State.Phase == BattlePhase.WaveComplete, 28);
        Mark("ordinary-wave-end");
        yield return Hold(.95f);
        Click("Next Wave Button");
        Click("Pause Button");
        Click("Main Menu Button");
        yield return WaitUntil(() => FindFirstObjectByType<MainMenuController>() != null);
        yield return Hold(.9f);
        Click("Continue Button");
        yield return WaitUntil(() => Battle != null && Battle.Simulation != null);
        Need(Battle.Simulation.State.WaveIndex == 1, "Continue restores the saved preparation state.");
        Mark("continue-wave-two");
        yield return Hold(.85f);
        yield return Dense();
        yield return TerminalSeal();
        yield return LeakDefeat();
        Finish();
    }

    private void StartCapture()
    {
        Time.captureFramerate = FrameRate;
        _started = AudioRenderer.Start();
        Need(_started, "Unity failed to start master output capture.");
        StartCoroutine(RecordFrames());
    }

    private IEnumerator CompareMix()
    {
        yield return SceneManager.LoadSceneAsync("Battle");
        yield return WaitUntil(() => Battle != null && Battle.Simulation != null);
        Owner.SetPreferences(new AudioPreferences(1f, 1f, false, 1f));
        StartCapture();
        yield return ComparisonBattle(true, false);
        yield return SceneManager.LoadSceneAsync("Battle");
        yield return WaitUntil(() => Battle != null && Battle.Simulation != null);
        yield return ComparisonBattle(false, false);
        yield return SceneManager.LoadSceneAsync("Battle");
        yield return WaitUntil(() => Battle != null && Battle.Simulation != null);
        yield return ComparisonBattle(false, true);
        yield return TerminalSeal();
        yield return LeakDefeat();
        Finish();
    }

    private IEnumerator ComparisonBattle(bool leaks, bool fast)
    {
        Mark(leaks ? "comparison-shade" : fast ? "comparison-seal-2x" : "comparison-seal-1x");
        var battle = Battle;
        var production = battle.Simulation;
        var shade = new EnemyDefinition(new EnemyDefinitionId("shade"), 1800, .55f, 1, 0, 5);
        var slow = new WaveSpawnGroup(shade, 15, 0, 8);
        var fastShade = new EnemyDefinition(shade.Id, 1800, 4f, 1, 0, 5);
        var fastGroup = new WaveSpawnGroup(fastShade, 3, 0, 8);
        var wave = new WaveDefinition(leaks ? new[] { fastGroup, slow } : new[] { slow });
        var sim = new BattleSimulation(production.Grid.Map, production.Path, new[] { wave }, production.TowerCatalog,
            20, 1200, 20, production.ReactionCatalog, null, AbilityDefinition.RiftSeal);
        SetFixture(battle, sim, "editor-audio-comparison");
        var families = new[] { "flame", "tide", "gale", "stone", "steam", "storm" };
        var cells = new[] { new GridCoordinate(-5, -1), new GridCoordinate(-4, -1), new GridCoordinate(-3, -1),
            new GridCoordinate(-2, -1), new GridCoordinate(-5, 0), new GridCoordinate(-4, 0) };
        for (var i = 0; i < families.Length; i++)
            Need(battle.PlaceTower(new TowerDefinitionId(families[i]), cells[i]).Success, "Place six comparison towers.");
        yield return Hold(.55f);
        if (fast) Need(battle.TryToggleBattleSpeed(), "Switch comparison battle to 2x.");
        Click("Start Wave Button");
        if (leaks)
        {
            yield return WaitUntil(() => sim.State.BaseHealth == 17, 15);
            Mark("comparison-shades-leaked", false);
        }
        else
        {
            yield return WaitUntil(() => sim.WaveElapsedTicks >= 110, 10);
            Need(sim.State.Enemies.Count >= 6, "The Seal comparison is a dense battle.");
            yield return CastAtFirstEnemy();
            Mark(fast ? "comparison-accepted-2x" : "comparison-accepted-1x", false);
        }
        yield return Hold(1.7f);
    }

    private IEnumerator CastAtFirstEnemy()
    {
        var sim = Battle.Simulation;
        var ability = Battle.GetComponent<AbilityController>();
        Need(ability.BeginPreview() &&
            ability.SelectTarget(sim.Path.GetPosition(sim.State.Enemies[0].DistanceAlongPath)) &&
            ability.ConfirmPreview(), "Aim the seal at a live enemy.");
        yield return WaitUntil(() => ability.LastCast.HasValue, 3);
        Need(ability.LastCast.Value.Succeeded && ability.LastCast.Value.TotalAppliedHpLoss > 0,
            "The live seal applies HP loss.");
    }

    private IEnumerator Dense()
    {
        yield return SceneManager.LoadSceneAsync("Battle");
        yield return WaitUntil(() => Battle != null && Battle.Simulation != null);
        Mark("dense-setup");
        Owner.SetPreferences(new AudioPreferences(1f, 1f, false, 1f));
        var battle = Battle;
        var production = battle.Simulation;
        var shade = new EnemyDefinition(new EnemyDefinitionId("shade"), 1000, 1.1f, 1, 0, 5);
        var boss = production.Waves[7].Schedule.First(group => group.Enemy.Id.Value == BossHudController.BossId).Enemy;
        var wave = new WaveDefinition(new[] { new WaveSpawnGroup(shade, 8, 0, 23), new WaveSpawnGroup(boss, 1, 115, 1) });
        var staged = new BattleSimulation(production.Grid.Map, production.Path, new[] { wave }, production.TowerCatalog,
            20, 1200, 20, production.ReactionCatalog, null, AbilityDefinition.RiftSeal);
        SetFixture(battle, staged, "editor-audio-density");
        var types = new[] { "flame", "tide", "gale", "stone", "steam", "storm" };
        var cells = new[] { new GridCoordinate(-5, -1), new GridCoordinate(-4, -1), new GridCoordinate(-3, -1),
            new GridCoordinate(-2, -1), new GridCoordinate(-5, 0), new GridCoordinate(-4, 0) };
        for (var i = 0; i < types.Length; i++)
            Need(battle.PlaceTower(new TowerDefinitionId(types[i]), cells[i]).Success, "Place six fixture towers.");
        yield return Hold(.55f);
        var temporary = staged.State.Towers[0];
        Need(battle.UpgradeTower(temporary.Id).Success, "Upgrade a fixture FLAME tower.");
        Mark("dense-upgrade");
        yield return Hold(.8f);
        Need(battle.SellTower(temporary.Id).Success, "Sell the upgraded fixture tower.");
        Mark("dense-sell");
        yield return Hold(.55f);
        Need(battle.PlaceTower(new TowerDefinitionId(types[0]), cells[0]).Success, "Restore six fixture tower families.");
        yield return Hold(.55f);
        Click("Start Wave Button");
        Mark("dense-wave-max-levels");
        yield return Hold(5.5f);
        Need(staged.State.Enemies.Count >= 6, "Dense fixture has at least six live enemies.");
        Need(battle.TryToggleBattleSpeed(), "Switch dense battle to 2x.");
        Mark("dense-2x");
        yield return Hold(1f);
        yield return CastAtFirstEnemy();
        Mark("dense-seal");
        yield return Hold(3.0f);
    }

    private IEnumerator TerminalSeal()
    {
        yield return SceneManager.LoadSceneAsync("Battle");
        yield return WaitUntil(() => Battle != null && Battle.Simulation != null);
        Mark("synthetic-terminal-seal");
        var battle = Battle;
        var production = battle.Simulation;
        var boss = new EnemyDefinition(new EnemyDefinitionId(BossHudController.BossId), 100, .3f, 20, 70, 5);
        var wave = new WaveDefinition(new[] { new WaveSpawnGroup(boss, 1, 0, 1) });
        var simulation = new BattleSimulation(production.Grid.Map, production.Path, new[] { wave }, production.TowerCatalog,
            20, 150, 20, production.ReactionCatalog, null, AbilityDefinition.RiftSeal);
        SetFixture(battle, simulation, "editor-audio-terminal-seal");
        yield return null;
        Click("Start Wave Button");
        yield return WaitUntil(() => simulation.State.Enemies.Count == 1);
        yield return Hold(.6f);
        var ability = battle.GetComponent<AbilityController>();
        var enemy = simulation.State.Enemies[0];
        Need(ability.BeginPreview() && ability.SelectTarget(simulation.Path.GetPosition(enemy.DistanceAlongPath)) &&
            ability.ConfirmPreview(), "Aim the seal at the real fixture boss.");
        yield return WaitUntil(() => simulation.State.Phase == BattlePhase.Victory);
        Mark("synthetic-terminal-seal-victory");
        yield return Hold(2.6f);
    }

    private IEnumerator LeakDefeat()
    {
        yield return SceneManager.LoadSceneAsync("Battle");
        yield return WaitUntil(() => Battle != null && Battle.Simulation != null);
        Mark("synthetic-boss-leak");
        var battle = Battle;
        var production = battle.Simulation;
        var boss = new EnemyDefinition(new EnemyDefinitionId(BossHudController.BossId), 600, 4f, 20, 70, 5);
        var wave = new WaveDefinition(new[] { new WaveSpawnGroup(boss, 1, 0, 1) });
        var staged = new BattleSimulation(production.Grid.Map, production.Path, new[] { wave }, production.TowerCatalog,
            20, 150, 20, production.ReactionCatalog, null, AbilityDefinition.RiftSeal);
        SetFixture(battle, staged, "editor-audio-boss-leak");
        yield return null;
        Click("Start Wave Button");
        yield return WaitUntil(() => staged.State.Phase == BattlePhase.Defeat, 18);
        Need(staged.State.BaseHealth == 0, "The test Warden actually leaks and causes Defeat.");
        Mark("synthetic-leak-defeat");
        yield return Hold(2.6f);
    }

    private static void SetFixture(BattleSceneController battle, BattleSimulation simulation, string id)
    {
        typeof(BattleSceneController).GetField("_simulation", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(battle, simulation);
        battle.GetComponent<BattleCheckpointController>().Configure(null, simulation, id);
        battle.ResetPresentation();
    }

    private IEnumerator RecordFrames()
    {
        while (_started)
        {
            yield return new WaitForEndOfFrame();
            if (!_started) yield break;
            var count = AudioRenderer.GetSampleCountForCaptureFrame();
            using (var frame = new NativeArray<float>(count, Allocator.Temp))
            {
                Need(AudioRenderer.Render(frame), "Render frame master output.");
                foreach (var sample in frame)
                {
                    _audio.Write(sample);
                    _peak = Mathf.Max(_peak, Mathf.Abs(sample));
                }
                _samples += frame.Length;
            }

            Screenshot($"{_root}/frames/{_frames:D05}.png");
            _frames++;

            var music = Music();
            if (music == null) continue;
            var voices = Owner.GetComponentsInChildren<AudioSource>()
                .Where(source => !source.loop && source.isPlaying && source.clip != null).ToArray();
            foreach (var source in voices)
            {
                var clip = source.clip.name;
                if (!source.mute && _observedClips.Add(_comparison ? _stage + "/" + clip : clip))
                    Mark(clip, false);
            }
            if (_comparison && Battle?.Simulation is BattleSimulation battle)
            {
                var health = battle.State.BaseHealth;
                if (ReferenceEquals(battle, _observedSimulation) && health < _observedHealth)
                    _heartLosses.Add(new { stage = _stage, frame = _frames, before = _observedHealth, after = health });
                _observedHealth = health;
                _observedSimulation = battle;
            }
            if (!_maximumVoices.TryGetValue(_stage, out var previous) || voices.Length > previous)
            {
                _maximumVoices[_stage] = voices.Length;
                var clips = Resources.FindObjectsOfTypeAll<AudioClip>().Where(clip =>
                    AssetDatabase.GetAssetPath(clip).StartsWith("Assets/_Game/Audio/", StringComparison.Ordinal)).ToArray();
                _budgetAtPeak[_stage] = new
                {
                    musicSources = Owner.SourceCount,
                    sfxSources = Owner.GetComponentsInChildren<AudioSource>().Length - Owner.SourceCount,
                    registeredClips = clips.Length,
                    loadedSfx = clips.Count(clip => clip.loadType == AudioClipLoadType.DecompressOnLoad &&
                        clip.loadState == AudioDataLoadState.Loaded),
                    streamingReady = clips.Count(clip => clip.loadType == AudioClipLoadType.Streaming &&
                        clip.loadState == AudioDataLoadState.Loaded),
                    musicPlaying = music.isPlaying
                };
            }
        }
    }

    private AudioSource Music() => Owner != null ? Owner.ActiveSource : null;

    private void Screenshot(string path)
    {
        _prepare.Invoke(null, null);
        var png = (byte[])_capture.Invoke(null, new object[] { Width, Height });
        File.WriteAllBytes(path, png);
    }

    private void Mark(string label, bool stage = true)
    {
        if (stage) _stage = label;
        _marks.Add(new { label, stage = _stage, frame = _frames, UnityEngine.Time.frameCount, scene = SceneManager.GetActiveScene().name,
            tick = Battle?.Simulation?.State.Tick, dspTime = AudioSettings.dspTime });
    }

    private void LateUpdate()
    {
        if (_errors.Count > 0) Finish();
    }

    private void Finish()
    {
        if (_finished) return;
        _finished = true;
        _audio?.Flush();
        AudioSettings.GetDSPBufferSize(out var bufferLength, out var bufferCount);
        File.WriteAllText(_root + "/manifest.json", JsonConvert.SerializeObject(new
        {
            frameRate = FrameRate, width = Width, height = Height, frames = _frames, sampleRate = AudioSettings.outputSampleRate,
            channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2,
            bufferLength, bufferCount,
            quality = QualitySettings.names[QualitySettings.GetQualityLevel()],
            samples = _samples, peak = _peak, marks = _marks, activeVoices = _maximumVoices,
            budgetAtPeak = _budgetAtPeak, heartLosses = _heartLosses, errors = _errors
        }, Formatting.Indented));
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        Application.logMessageReceived -= TrackErrors;
        if (_started) AudioRenderer.Stop();
        _started = false;
        _audio?.Dispose();
        MainMenuController.CheckpointStoreFactory = null;
        Time.captureFramerate = _oldRate;
        if (_had == null) return;
        for (var i = 0; i < Levels.Length; i++)
            if (_had[i]) PlayerPrefs.SetFloat(Prefix + Levels[i], _before[i]);
            else PlayerPrefs.DeleteKey(Prefix + Levels[i]);
        for (var i = 0; i < Mutes.Length; i++)
            if (_had[i + Levels.Length]) PlayerPrefs.SetInt(Prefix + Mutes[i], _mutes[i]);
            else PlayerPrefs.DeleteKey(Prefix + Mutes[i]);
        PlayerPrefs.Save();
    }

    private void TrackErrors(string message, string trace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            _errors.Add(message);
    }

    private static IEnumerator WaitUntil(Func<bool> ready, float maximum = 14)
    {
        var remaining = Mathf.RoundToInt(maximum * FrameRate);
        while (!ready() && remaining-- > 0) yield return null;
        Need(ready(), "Expected production state did not arrive.");
    }

    private static IEnumerator Hold(float seconds)
    {
        for (var frame = 0; frame < Mathf.RoundToInt(seconds * FrameRate); frame++) yield return null;
    }

    private static void Click(string name)
    {
        var button = Find<Button>(name);
        Need(button.IsInteractable(), "Button disabled: " + name);
        button.onClick.Invoke();
    }

    private static T Find<T>(string name) where T : Component =>
        FindObjectsByType<T>(FindObjectsSortMode.None).Single(obj => obj.name == name);

    private static void Need(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
