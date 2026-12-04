using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Veilward.Domain;
using Veilward.Infrastructure;
using Debug = UnityEngine.Debug;

namespace Veilward.Presentation
{
    [DefaultExecutionOrder(10000)]
    internal sealed class AndroidBattleProbe : MonoBehaviour
    {
        private const string Content = "eight-wave-ability-boss-v3";
        private static readonly double Milliseconds = 1000d / Stopwatch.Frequency;
        private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;
        private static readonly FrameTiming[] Timings = new FrameTiming[1];
        private static ulong _lastTimestamp;
        private static long _previousEnd, _step, _effects, _events, _checkpoint, _sync, _update, _late;
        private static long _hash;
        private static int _attacks, _maxEnemies, _bossTicks, _ticks;
        private readonly Sample[] _rows = new Sample[2048];
        private ProfilerRecorder _gc;
        private BattleSceneController _battle;
        private int _count, _begin, _end;
        private long _origin;
        private bool _warmup;
        private bool _measuring;
        private bool _captureTiming;
        private int _seconds;
        private Sample[] _enduranceSamples;
        private int _enduranceCount;
        private readonly List<Window> _windows = new List<Window>(192);
        private WaveCheckpointEnvelope _normalFixture, _bossFixture;

        private struct Window
        {
            public string Stem, Summary;
            public int Offset, Count;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Attach()
        {
            var root = new GameObject("ANDROID.3 capture");
            DontDestroyOnLoad(root);
            root.AddComponent<AndroidBattleProbe>();
        }

        private IEnumerator Start()
        {
            while (SceneManager.GetActiveScene().name != "MainMenu") yield return null;
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var intent = activity.Call<AndroidJavaObject>("getIntent"))
            {
                if (intent.Call<bool>("getBooleanExtra", "and3_target60", false))
                    UnityEngine.Application.targetFrameRate = 60;
                _seconds = intent.Call<int>("getIntExtra", "and3_seconds", 0);
                _captureTiming = !intent.Call<bool>("getBooleanExtra", "and3_no_timing", false);
                var scalePercent = intent.Call<int>("getIntExtra", "and3_scale", 0);
                if (scalePercent > 0) pipeline.renderScale = scalePercent / 100f;
            }
            _gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1);
            Debug.Log($"AND3_CONFIG {Screen.width}x{Screen.height} refresh={Screen.currentResolution.refreshRateRatio.value:F3} target={UnityEngine.Application.targetFrameRate} vsync={QualitySettings.vSyncCount} quality={QualitySettings.names[QualitySettings.GetQualityLevel()]} gpu={SystemInfo.graphicsDeviceName} api={SystemInfo.graphicsDeviceVersion} gc={_gc.Valid} timing={FrameTimingManager.IsFeatureEnabled()}");
            var directory = UnityEngine.Application.persistentDataPath;
            File.Delete(Path.Combine(directory, "and3.done"));
            Debug.Log(FormattableString.Invariant($"AND360_MODES scale={pipeline.renderScale:F2} timingCapture={_captureTiming} seconds={_seconds} clock={Stopwatch.Frequency}"));
            if (_seconds > 0)
            {
                _enduranceSamples = new Sample[checked((_seconds + 40) * 65)];
                // Коммитим страницы буфера до прогрева, чтобы запись отсчётов не увеличивала RSS постепенно.
                Array.Fill(_enduranceSamples, new Sample { Before = -1 });
            }
            const double NoDeadline = double.PositiveInfinity;
            var started = NoDeadline;
            for (var repeat = 0; repeat <= 3 || _seconds > 0; repeat++)
            {
                _warmup = repeat == 0;
                if (_seconds > 0 && repeat == 1)
                {
                    started = Time.realtimeSinceStartupAsDouble;
                    Debug.Log("AND360_START");
                }
                foreach (var wave in new[] { 7, 8 })
                {
                    for (var index = 0; index < (_warmup || _seconds > 0 ? 1 : 2); index++)
                    {
                        var speed = _warmup || _seconds > 0 ? 2 : 1 + ((repeat + index) % 2);
                        yield return Run(wave, speed, repeat, directory);
                    }
                }
                if (Time.realtimeSinceStartupAsDouble - started >= _seconds && _seconds > 0) break;
            }
            if (_seconds > 0)
            {
                Debug.Log(FormattableString.Invariant($"AND360_END runtime={Time.realtimeSinceStartupAsDouble - started:F2} windows={_windows.Count}"));
                foreach (var window in _windows)
                    WriteWindow(directory, window.Stem, window.Summary, _enduranceSamples, window.Offset, window.Count);
            }
            File.WriteAllText(Path.Combine(directory, "and3.done"), "complete");
            Debug.Log("AND3_DONE");
        }

        private IEnumerator Run(int wave, int speed, int repeat, string directory)
        {
            if (_battle == null || _seconds == 0)
                yield return SceneManager.LoadSceneAsync("Battle");
            var deadline = Time.realtimeSinceStartupAsDouble + 5;
            do
            {
                yield return null;
                _battle = FindFirstObjectByType<BattleSceneController>();
            }
            while ((_battle == null || _battle.Simulation == null) && Time.realtimeSinceStartupAsDouble < deadline);
            if (_battle == null || _battle.Simulation == null)
                throw new InvalidOperationException("Battle did not initialize.");
            _normalFixture ??= Fixture(_battle.Simulation, 7);
            _bossFixture ??= Fixture(_battle.Simulation, 8);
            _battle.GetComponent<BattleCheckpointController>().RestoreCheckpoint(wave == 7 ? _normalFixture : _bossFixture);
            if (speed != _battle.BattleSpeed && !_battle.TryToggleBattleSpeed())
                throw new InvalidOperationException("Battle speed rejected.");
            if (_seconds == 0) yield return new WaitForSecondsRealtime(1.5f);

            _begin = wave == 7 ? 120 : 330;
            _end = wave == 7 ? 300 : 510;
            _origin = _battle.Simulation.State.Tick;
            _count = _maxEnemies = _ticks = _bossTicks = _attacks = 0;
            _hash = 17;
            if (!_warmup) Debug.Log($"AND3_RUN w{wave} x{speed} r{repeat}");
            if (_battle.StartWave() != WaveTransitionResult.Started)
                throw new InvalidOperationException("Fixture did not enter combat.");
            _measuring = true;
            while (_battle.Simulation.State.Tick - _origin < _end)
            {
                if (_battle.IsPaused || _battle.Simulation.State.Phase != BattlePhase.Combat)
                    throw new InvalidOperationException("Battle interrupted.");
                yield return null;
            }
            yield return new WaitForEndOfFrame();
            _measuring = false;
            if (_warmup) yield break;
            if (_ticks != _end - _begin || (wave == 8 && _bossTicks != _ticks))
                throw new InvalidOperationException($"Unexpected exposure: ticks={_ticks} bossTicks={_bossTicks}");
            if (_count == 0) throw new InvalidOperationException("No valid frames.");
            var stem = $"w{wave}-x{speed}-r{repeat}";
            var summary = $"ticks={_ticks} bossTicks={_bossTicks} peakEnemies={_maxEnemies} attacks={_attacks} hash={_hash:X16} frames={_count}";
            if (_seconds > 0)
            {
                Array.Copy(_rows, 0, _enduranceSamples, _enduranceCount, _count);
                _windows.Add(new Window { Stem = stem, Summary = summary, Offset = _enduranceCount, Count = _count });
                _enduranceCount += _count;
            }
            else WriteWindow(directory, stem, summary, _rows, 0, _count);
            Debug.Log("AND3_SAMPLE " + stem + " " + summary);
        }

        private static void WriteWindow(string directory, string stem, string summary,
            Sample[] samples, int offset, int count)
        {
            using (var file = new StreamWriter(Path.Combine(directory, stem + ".csv")))
            {
                file.WriteLine("before,after,frame_ms,cpu_ms,main_ms,render_ms,gpu_ms,gc_bytes,unity_used_bytes,unity_reserved_bytes,update_ms,late_ms,step_ms,effects_ms,events_ms,checkpoint_ms,sync_ms,collections,mono_s,present_wait_ms");
                for (var i = 0; i < count; i++) samples[offset + i].Write(file);
            }
            File.WriteAllText(Path.Combine(directory, stem + ".txt"), summary);
        }

        private static WaveCheckpointEnvelope Fixture(BattleSimulation simulation, int wave)
        {
            var state = simulation.ExportCheckpoint();
            state.waveIndex = wave - 1;
            state.tick = 3000;
            state.kills = wave == 7 ? 45 : 56;
            state.nextEnemyId = state.kills + 1;
            state.gold = wave == 7 ? 110 : 185;
            state.elementProgression = new ElementProgressionCheckpoint
            {
                rulesId = "wave-unlocks-v1", startResonanceId = "flame", pendingChoiceId = "none",
                choicesEarned = 2, choicesSpent = 2,
                unlockedElementIds = new[] { "flame", "tide", "stone" },
                spentChoices = new[]
                {
                    new SpentElementChoiceCheckpoint { choiceId = "after-wave-3", elementId = "tide" },
                    new SpentElementChoiceCheckpoint { choiceId = "after-wave-6", elementId = "stone" }
                }
            };
            state.towers = new[]
            {
                Tower(simulation, 1, "flame", 3, 1),
                Tower(simulation, 2, "tide", 4, 1),
                Tower(simulation, 3, "steam", 4, 3),
                Tower(simulation, 4, "stone", 5, 1)
            };
            state.nextTowerId = 5;
            return new WaveCheckpointEnvelope { schemaVersion = 4, scenarioContentId = Content, state = state };
        }

        private static TowerCheckpoint Tower(BattleSimulation simulation, int id, string type, int x, int y) =>
            new TowerCheckpoint
            {
                towerId = id, towerTypeId = type, x = x, y = y, level = 1,
                investedGold = simulation.TowerCatalog.Get(new TowerDefinitionId(type)).Levels[0].Price
            };

        internal static long StartClock() => Stopwatch.GetTimestamp();
        internal static void RecordStep(long start) => _step += Stopwatch.GetTimestamp() - start;
        internal static void RecordEffects(long start) => _effects += Stopwatch.GetTimestamp() - start;
        internal static void RecordEvents(long start) => _events += Stopwatch.GetTimestamp() - start;
        internal static void RecordCheckpoint(long start) => _checkpoint += Stopwatch.GetTimestamp() - start;
        internal static void RecordSync(long start) => _sync += Stopwatch.GetTimestamp() - start;
        internal static void RecordUpdate(long start) => _update += Stopwatch.GetTimestamp() - start;
        internal static void RecordLate(long start) => _late += Stopwatch.GetTimestamp() - start;
        private static AndroidBattleProbe _instance;
        private void Awake() => _instance = this;
        private void OnDestroy() => _gc.Dispose();

        internal static void ObserveTick(BattleSimulation simulation)
        {
            var probe = _instance;
            if (probe == null || !probe._measuring) return;
            var state = simulation.State;
            var tick = state.Tick - probe._origin;
            // Записываем каждый обработанный тик, включая промежуточные тики кадра ×2.
            if (tick <= probe._begin || tick > probe._end) return;
            _ticks++;
            _maxEnemies = Math.Max(_maxEnemies, state.Enemies.Count);
            _attacks += simulation.AttackEvents.Count;
            _hash = unchecked(_hash * 31 + tick);
            _hash = unchecked(_hash * 31 + simulation.AttackEvents.Count);
            _hash = unchecked(_hash * 31 + state.Enemies.Count);
            for (var index = 0; index < state.Enemies.Count; index++)
            {
                var enemy = state.Enemies[index];
                if (enemy.Definition.Id.Value == "rift-warden") _bossTicks++;
                _hash = unchecked(_hash * 31 + enemy.Id.Value);
                _hash = unchecked(_hash * 31 + enemy.Health);
                _hash = unchecked(_hash * 31 + BitConverter.SingleToInt32Bits(enemy.DistanceAlongPath));
            }
        }

        private long _previousTick;
        private void LateUpdate()
        {
            var now = Stopwatch.GetTimestamp();
            if (_captureTiming) FrameTimingManager.CaptureFrameTimings();
            var fresh = _captureTiming && FrameTimingManager.GetLatestTimings(1, Timings) == 1 &&
                        Timings[0].frameStartTimestamp != _lastTimestamp;
            if (fresh) _lastTimestamp = Timings[0].frameStartTimestamp;
            var tick = _measuring ? _battle.Simulation.State.Tick - _origin : -1;
            if (_measuring && !_warmup && _previousTick >= _begin && tick <= _end)
            {
                if (_count == _rows.Length) throw new InvalidOperationException("Capture buffer is full.");
                _rows[_count++] = new Sample
                {
                    Before = _previousTick, After = tick,
                    Frame = (now - _previousEnd) * Milliseconds,
                    MonotonicSeconds = (double)now / Stopwatch.Frequency,
                    PresentWait = fresh ? Timings[0].cpuMainThreadPresentWaitTime : 0,
                    Cpu = fresh ? Timings[0].cpuFrameTime : 0,
                    Main = fresh ? Timings[0].cpuMainThreadFrameTime : 0,
                    Render = fresh ? Timings[0].cpuRenderThreadFrameTime : 0,
                    Gpu = fresh ? Timings[0].gpuFrameTime : 0,
                    Gc = _gc.Valid && _gc.Count > 0 ? _gc.LastValue : -1,
                    Used = Profiler.GetTotalAllocatedMemoryLong(), Reserved = Profiler.GetTotalReservedMemoryLong(),
                    Update = _update * Milliseconds, Late = _late * Milliseconds,
                    Step = _step * Milliseconds, Effects = _effects * Milliseconds,
                    Events = _events * Milliseconds, Checkpoint = _checkpoint * Milliseconds,
                    Sync = _sync * Milliseconds, Collections = GC.CollectionCount(0)
                };
            }
            _previousEnd = now;
            _previousTick = tick;
            _step = _effects = _events = _checkpoint = _sync = _update = _late = 0;
        }

        private struct Sample
        {
            public long Before, After, Gc, Used, Reserved;
            public int Collections;
            public double Frame, Cpu, Main, Render, Gpu, Update, Late, Step, Effects, Events, Checkpoint, Sync, MonotonicSeconds, PresentWait;

            public void Write(StreamWriter file) => file.WriteLine(string.Format(Culture,
                "{0},{1},{2:F4},{3:F4},{4:F4},{5:F4},{6:F4},{7},{8},{9},{10:F4},{11:F4},{12:F4},{13:F4},{14:F4},{15:F4},{16:F4},{17},{18:F9},{19:F4}",
                Before, After, Frame, Cpu, Main, Render, Gpu, Gc, Used, Reserved,
                Update, Late, Step, Effects, Events, Checkpoint, Sync, Collections, MonotonicSeconds, PresentWait));
        }
    }
}
