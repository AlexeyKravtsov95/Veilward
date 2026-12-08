// Run via Unity Pipeline in Play Mode. Capture the stock Battle camera and Unity master output.
using System;
using System.Collections;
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
using Veilward.Application;

using Veilward.Presentation;

public sealed class RecordRiftSeal : MonoBehaviour
{
    private const int Width = 1600, Height = 1000, Fps = 60;
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private string _root;
    private int _previousRate;
    private bool _rendering;
    private MethodInfo _encode;
    private readonly WaitForEndOfFrame _end = new WaitForEndOfFrame();

    public static void Begin(string revision)
    {
        var root = Path.GetFullPath(Path.Combine("TestResults/Issue158", revision));
        if (!EditorApplication.isPlaying || Directory.Exists(root))
            throw new InvalidOperationException("Start Play Mode and choose a new output directory.");
        Directory.CreateDirectory(root);
        var host = new GameObject("Rift Seal evidence");
        DontDestroyOnLoad(host);
        var recorder = host.AddComponent<RecordRiftSeal>();
        recorder._root = root;
        recorder.StartCoroutine(recorder.Run());
    }

    private IEnumerator Run()
    {
        var capture = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType("Unity.Pipeline.Editor.Commands.Capture.CaptureCommands"))
            .First(type => type != null);
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
        capture.GetMethod("PrepareGameView", flags).Invoke(null, null);
        _encode = capture.GetMethod("EncodeScreenToPng", flags);
        ConfigureGameView();
        _previousRate = Time.captureFramerate;
        Time.captureFramerate = Fps;
        for (var speed = 1; speed <= 2; speed++) yield return RecordBattle(speed);
        File.WriteAllText(Path.Combine(_root, "complete.txt"), "ok\n");
        Destroy(gameObject);
    }

    private IEnumerator RecordBattle(int speed)
    {
        BattleSessionContext.Clear();
        yield return SceneManager.LoadSceneAsync("Battle");
        yield return null;
        var battle = FindFirstObjectByType<BattleSceneController>();
        var production = battle.Simulation;
        var shade = new EnemyDefinition(new EnemyDefinitionId("shade"), 1800, .55f, 1, 0, 5);
        var wave = new WaveDefinition(new[] { new WaveSpawnGroup(shade, 15, 0, 8) });
        var sim = new BattleSimulation(production.Grid.Map, production.Path, new[] { wave }, production.TowerCatalog,
            20, 1200, 20, production.ReactionCatalog, null, AbilityDefinition.RiftSeal);
        typeof(BattleSceneController).GetField("_simulation", Instance).SetValue(battle, sim);
        battle.GetComponent<BattleCheckpointController>().Configure(null, sim, "editor-rift-seal-158");
        battle.ResetPresentation();
        var families = new[] { "flame", "tide", "gale", "stone", "steam", "storm" };
        var cells = new[] { new GridCoordinate(-5, -1), new GridCoordinate(-4, -1), new GridCoordinate(-3, -1),
            new GridCoordinate(-2, -1), new GridCoordinate(-5, 0), new GridCoordinate(-4, 0) };
        foreach (var (family, cell) in families.Zip(cells, (family, cell) => (family, cell)))
            Need(battle.PlaceTower(new TowerDefinitionId(family), cell).Success, "tower placement");
        var player = VeilwardMusicPlayer.Instance;
        player.SetPreferences(new AudioPreferences(1f, 1f, false, 1f), save: false);
        if (speed == 2) Need(battle.TryToggleBattleSpeed(), "speed toggle");
        Need(battle.StartWave() == WaveTransitionResult.Started, "start wave");
        var ability = battle.GetComponent<AbilityController>();
        var directory = Path.Combine(_root, speed + "x");
        Directory.CreateDirectory(directory);
        using var audio = new BinaryWriter(File.Create(Path.Combine(directory, "master.f32")));
        using var trace = new StreamWriter(Path.Combine(directory, "frames.jsonl")) { AutoFlush = true };
        _rendering = AudioRenderer.Start();
        Need(_rendering, "AudioRenderer.Start");
        var channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
        File.WriteAllText(Path.Combine(directory, "format.json"), JsonConvert.SerializeObject(new
            { width = Width, height = Height, fps = Fps, channels, rate = AudioSettings.outputSampleRate }));
        for (var i = 0; i < 128;)
        {
            yield return _end;
            var sampleCount = AudioRenderer.GetSampleCountForCaptureFrame();
            using var samples = new NativeArray<float>(sampleCount, Allocator.Temp);
            Need(AudioRenderer.Render(samples), "capture master samples");
            if (sim.WaveElapsedTicks < 126) continue;
            Need(Screen.width == Width && Screen.height == Height, "fixed tablet Game View");
            File.WriteAllBytes(Path.Combine(directory, $"{i:D03}.png"),
                (byte[])_encode.Invoke(null, new object[] { Width, Height }));
            var effects = battle.GetComponentsInChildren<AbilityEffectView>();
            var voices = player.transform.Find("SFX Voices").GetComponents<AudioSource>();
            trace.WriteLine(JsonConvert.SerializeObject(new { frame = i, speed = battle.BattleSpeed, tick = sim.State.Tick,
                enemies = sim.State.Enemies.Count, sequence = sim.AbilityState.NextCastSequence, ability.Status,
                hitCount = ability.LastCast?.HitCount, hpLoss = ability.LastCast?.TotalAppliedHpLoss,
                rings = effects.Count(view => !view.Hit.HasValue),
                sparks = effects.Count(view => view.Hit.HasValue && view.GetComponentInChildren<LineRenderer>().enabled),
                sfx = voices.Where(voice => voice.isPlaying && voice.clip != null)
                    .Select(voice => new { name = voice.clip.name, sample = voice.timeSamples }) }));
            foreach (var sample in samples) audio.Write(sample);
            if (i == 9) Need(ability.BeginPreview() && ability.SelectTarget(new PathPosition(0, 1)), "empty preview");
            if (i == 22) { Need(ability.Status == "NoTargets", "empty target"); ability.CancelPreview(); }
            if (i == 37)
            {
                var center = sim.Path.GetPosition(sim.State.Enemies[0].DistanceAlongPath);
                Need(sim.State.Enemies.Count >= 12 && ability.BeginPreview() && ability.SelectTarget(center), "dense preview");
            }
            if (i == 67) Need(ability.ConfirmPreview(), "confirm live target");
            if (i == 72) Need(ability.LastCast?.Succeeded == true && ability.LastCast?.TotalAppliedHpLoss > 0, "real damage");
            i++;
        }
        AudioRenderer.Stop();
        _rendering = false;
    }

    private static void ConfigureGameView()
    {
        var assembly = typeof(EditorWindow).Assembly;
        var type = assembly.GetType("UnityEditor.GameViewSizes");
        var sizes = typeof(ScriptableSingleton<>).MakeGenericType(type).GetProperty("instance").GetValue(null);
        var group = type.GetMethod("GetGroup").Invoke(sizes, new[] { type.GetProperty("currentGroupType").GetValue(sizes) });
        var kind = Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
        var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"), new[] { kind, (object)Width, Height, "Rift Seal 16:10" });
        var groupType = group.GetType();
        groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
        var view = EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
        var lastSize = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null) - 1;
        view.GetType().GetProperty("selectedSizeIndex", Instance).SetValue(view, lastSize);
        view.Focus();
    }

    private void OnDestroy()
    {
        if (_rendering) AudioRenderer.Stop();
        Time.captureFramerate = _previousRate;
    }

    private static void Need(bool condition, string step)
    {
        if (!condition) throw new InvalidOperationException("Rift Seal capture: " + step);
    }
}
