#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Veilward.Domain;
using Veilward.Infrastructure;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Veilward.Presentation
{
    // Временно компилируется только для локального GameView evidence ART.REWORK.1a (#109).
    public sealed class TideArtCapture : MonoBehaviour
    {
        private const int Width = 1600, Height = 900, Fps = 15;
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly WaitForEndOfFrame End = new WaitForEndOfFrame();
        private static readonly MethodInfo ApplyArea = typeof(BattleHudSafeArea).GetMethod("ApplySafeArea", Flags);
        private static readonly List<RaycastResult> Hits = new List<RaycastResult>();
        private int _sideInset, _bottomInset, _frames;
        private string _folder, _marker = "start";
        private StreamWriter _receipt;
        private RenderTexture _videoTarget;
        private Process _encoder;
        private byte[] _videoBytes;
        private bool _record, _pending, _videoFailed;

        public static void Begin(string mode)
        {
            var root = new GameObject("ART.REWORK.1a GameView capture");
            DontDestroyOnLoad(root);
            var driver = root.AddComponent<TideArtCapture>();
            driver.StartCoroutine(driver.Run(mode));
        }

        private IEnumerator Run(string mode)
        {
            if (mode == "all")
            {
                foreach (var sub in new[] { "earned", "fixture", "video", "profiles" })
                {
                    yield return RunSingle(sub);
                    _sideInset = 0;
                    _bottomInset = 0;
                    _frames = 0;
                }
                File.WriteAllText(Path.GetFullPath("TestResults/ART109/capture/all_complete.txt"), "ok\n");
                Destroy(gameObject);
                yield break;
            }
            yield return RunSingle(mode);
            Destroy(gameObject);
        }

        private IEnumerator RunSingle(string mode)
        {
            _folder = Path.GetFullPath(Path.Combine("TestResults/ART109/capture", mode));
            Directory.CreateDirectory(_folder);
            _receipt?.Dispose();
            _receipt = new StreamWriter(Path.Combine(_folder, "events.tsv"), false) { AutoFlush = true };
            ConfigureGameView(Width, Height);
            yield return Hold(.4f);
            Ensure(Screen.width == Width && Screen.height == Height, "baseline dimensions");
            var store = new WaveCheckpointStore(Path.Combine(_folder, "sessions", Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(store.RootDirectory);
            MainMenuController.CheckpointStoreFactory = () => store;

            switch (mode)
            {
                case "earned": yield return Earned(); break;
                case "fixture": yield return Fixture(); break;
                case "video": yield return Video(); break;
                case "profiles": yield return Profiles(); break;
                default: throw new ArgumentOutOfRangeException(nameof(mode));
            }

            _receipt.Flush();
            _receipt.Dispose();
            _receipt = null;
            File.WriteAllText(Path.Combine(_folder, "complete.txt"), $"{mode} {_frames}\n");
        }

        private static BattleSceneController Battle => FindFirstObjectByType<BattleSceneController>();
        private static BattlePlacementController Placement => Battle.GetComponent<BattlePlacementController>();
        private static BuildCellOverlay Overlay => FindFirstObjectByType<BuildCellOverlay>(FindObjectsInactive.Include);

        private static void EnsureFocused(bool resumeIfPaused = true)
        {
            var pause = FindFirstObjectByType<BattlePauseController>();
            if (pause == null) return;
            pause.OnApplicationPause(false);
            pause.OnApplicationFocus(true);
            if (resumeIfPaused && pause.IsPaused) pause.Resume();
        }

        private IEnumerator Earned()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return Hold(.3f);
            Click("New Game Button");
            yield return Hold(.45f);
            EnsureFocused();
            Click("flame");
            Click("Confirm Element Button");
            yield return Hold(.35f);
            Ensure(Battle.Simulation.State.Gold == 150, "earned start gold 150");

            // Place two FLAME towers using real earned gold to clear waves 1-3 and unlock TIDE after wave 3.
            Ensure(Battle.PlaceTower(new TowerDefinitionId("flame"), new GridCoordinate(-3, -1)).Success, "earned flame 1");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("flame"), new GridCoordinate(1, 1)).Success, "earned flame 2");
            yield return Hold(.2f);

            var origScale = Time.timeScale;
            try
            {
                Time.timeScale = 6f;
                for (var wave = 1; wave <= 3; wave++)
                {
                    Click("Start Wave Button");
                    var deadline = Time.unscaledTimeAsDouble + 40;
                    while (Battle.Simulation.State.Phase == BattlePhase.Combat && Time.unscaledTimeAsDouble < deadline)
                        yield return End;
                    Ensure(Battle.Simulation.State.Phase == BattlePhase.WaveComplete, $"earned wave {wave} complete");
                    yield return Hold(.15f);
                    if (wave == 3)
                    {
                        Time.timeScale = 1f;
                        yield return Hold(.25f);
                        Click("tide");
                        Click("Confirm Element Button");
                        yield return Hold(.25f);
                    }
                    Click("Next Wave Button");
                    yield return Hold(.25f);
                }
            }
            finally { Time.timeScale = origScale; }

            Ensure(Battle.Simulation.State.WaveIndex == 3 && Battle.Simulation.State.Phase == BattlePhase.Preparation, "earned wave 4 prep");
            Write("earned-unlock", $"wave4 prep gold={Battle.Simulation.State.Gold}, hp={Battle.Simulation.State.BaseHealth}, kills={Battle.Simulation.State.Kills}");

            // 1. Earned TIDE L1 preview beside earned FLAME towers.
            var tideCell = new GridCoordinate(-1, 0);
            Tap(tideCell);
            yield return Hold(.15f);
            Click("Catalog tide");
            yield return Hold(.25f);
            Ensure(Button("Confirm Button").interactable, "earned tide affordable");
            yield return Still("01-tide-preview", 0);

            // 2. Confirm build earned TIDE L1 and inspect occupied card.
            Click("Confirm Button");
            yield return Hold(.25f);
            Tap(tideCell);
            yield return Hold(.2f);
            Ensure(Placement.SelectedTowerId.HasValue, "earned tide selected");
            yield return Still("02-tide-built-l1", 0);
            var safeTick = Battle.Simulation.State.Tick;
            var safeGold = Battle.Simulation.State.Gold;
            Click("Close Tower Button");
            yield return Hold(.15f);

            // 3. Earned combat shot + Wet badge on Shade.
            Click("Start Wave Button");
            var combatDeadline = Time.unscaledTimeAsDouble + 25;
            var sawShotAndWet = false;
            while (Time.unscaledTimeAsDouble < combatDeadline && Battle.Simulation.State.Phase == BattlePhase.Combat)
            {
                yield return End;
                var hasTideShot = Enumerable.Range(0, BasicProjectilePool.Capacity)
                    .Any(i => { var v = Battle.BasicProjectiles.GetView(i); return v.IsFlying && v.Kind == BasicShotKind.Tide && Vector3.Distance(v.HeadPosition, v.Source) > .25f; });
                var hasWet = Battle.Simulation.State.Enemies.Any(e => e.Statuses.Any(s => s.Kind == StatusKind.Wet));
                if (hasTideShot && hasWet)
                {
                    sawShotAndWet = true;
                    SaveStill("03-tide-shot-wet");
                    break;
                }
            }
            Ensure(sawShotAndWet, "earned tide shot + Wet captured");

            // 4. Pause -> MainMenu -> Continue restores Wave 4 Preparation with earned TIDE L1.
            Click("Pause Button");
            yield return Hold(.25f);
            Click("Main Menu Button");
            yield return Hold(.35f);
            Click("Continue Button");
            yield return Hold(.4f);
            EnsureFocused();
            Ensure(Battle.Simulation.State.Phase == BattlePhase.Preparation &&
                Battle.Simulation.State.Tick == safeTick &&
                Battle.Simulation.State.Gold == safeGold, "earned continue restored");

            // 5. Legally sell the two earned FLAME towers (+49g each) to fund earned TIDE L1 -> L2 upgrade (90g).
            foreach (var flameTower in Battle.Simulation.State.Towers.Where(t => t.Coordinate != tideCell).ToArray())
                Ensure(Battle.SellTower(flameTower.Id).Success, "earned sell flame to fund tide L2");
            yield return Hold(.18f);
            Tap(tideCell);
            yield return Hold(.18f);
            Click("Upgrade Button");
            yield return Hold(.25f);
            Ensure(Battle.Simulation.State.Towers.Single(t => t.Coordinate == tideCell).Level == 2, "earned tide upgraded to L2");
            yield return Still("04-tide-upgrade-l2", 0);

            // 6. Sell earned TIDE L2, then Continue after reload.
            Click("Sell Button");
            yield return Hold(.2f);
            Click("Confirm Sell Button");
            yield return Hold(.25f);
            Click("Pause Button");
            yield return Hold(.2f);
            Click("Main Menu Button");
            yield return Hold(.35f);
            Click("Continue Button");
            yield return Hold(.4f);
            EnsureFocused();
            Ensure(Battle.Simulation.State.Towers.All(t => t.Coordinate != tideCell), "earned sell persisted across continue");
            yield return Still("05-tide-sell-continue", 0);
        }

        private BattleSimulation SetupAllOpenFixture(int gold, int waveIndex = 0)
        {
            EnsureFocused();
            var scenario = (BattleScenarioConfig)typeof(BattleSceneController).GetField("scenario", Flags).GetValue(Battle);
            var simulation = scenario.CreateHistoricalAllOpenSimulation();
            var checkpoint = simulation.ExportCheckpoint();
            checkpoint.gold = gold;
            checkpoint.waveIndex = waveIndex;
            simulation.RestoreCheckpoint(checkpoint);
            typeof(BattleSceneController).GetField("_simulation", Flags).SetValue(Battle, simulation);
            Battle.GetComponent<BattleCheckpointController>().Configure(null, simulation, "eight-wave-v1");
            Battle.ResetPresentation();
            return simulation;
        }

        private IEnumerator Fixture()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return Hold(.4f);
            var sim = SetupAllOpenFixture(20000, 0);
            Write("fixture", "explicit all-open high-gold sandbox on production Battle scene, camera, lighting and UI");

            // Place TIDE L1, L2, L3 across upper, center, lower regions alongside FLAME L1, L2, L3.
            var flame1 = new GridCoordinate(2, -3);
            var tide1 = new GridCoordinate(2, -2);
            var flame2 = new GridCoordinate(-1, -1);
            var tide2 = new GridCoordinate(-1, 0);
            var flame3 = new GridCoordinate(-4, 1);
            var tide3 = new GridCoordinate(-4, 2);

            Ensure(Battle.PlaceTower(new TowerDefinitionId("flame"), flame1).Success, "fixture flame1");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("tide"), tide1).Success, "fixture tide1");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("flame"), flame2).Success, "fixture flame2");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("tide"), tide2).Success, "fixture tide2");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("flame"), flame3).Success, "fixture flame3");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("tide"), tide3).Success, "fixture tide3");

            foreach (var coord in new[] { flame2, tide2, flame3, tide3 })
                Ensure(Battle.UpgradeTower(sim.State.Towers.Single(t => t.Coordinate == coord).Id).Success, "fixture L2");
            foreach (var coord in new[] { flame3, tide3 })
                Ensure(Battle.UpgradeTower(sim.State.Towers.Single(t => t.Coordinate == coord).Id).Success, "fixture L3");

            yield return Hold(.35f);
            yield return Still("01-tide-l1-l2-l3-and-flame", 0);

            Tap(tide1); yield return Hold(.2f); yield return Still("02-tide-l1-selected", 0); Click("Close Tower Button"); yield return Hold(.12f);
            Tap(tide2); yield return Hold(.2f); yield return Still("03-tide-l2-selected", 0); Click("Close Tower Button"); yield return Hold(.12f);
            Tap(tide3); yield return Hold(.2f); yield return Still("04-tide-l3-selected", 0); Click("Close Tower Button"); yield return Hold(.12f);

            // Shot + impact + Wet in combat.
            Click("Start Wave Button");
            var shotDeadline = Time.unscaledTimeAsDouble + 25;
            var gotShot = false;
            while (Time.unscaledTimeAsDouble < shotDeadline && Battle.Simulation.State.Phase == BattlePhase.Combat)
            {
                yield return End;
                var hasTideShot = Enumerable.Range(0, BasicProjectilePool.Capacity)
                    .Any(i => { var v = Battle.BasicProjectiles.GetView(i); return v.IsFlying && v.Kind == BasicShotKind.Tide && Vector3.Distance(v.HeadPosition, v.Source) > .25f; });
                var hasWet = Battle.Simulation.State.Enemies.Any(e => e.Statuses.Any(s => s.Kind == StatusKind.Wet));
                if (hasTideShot && hasWet)
                {
                    gotShot = true;
                    SaveStill("05-tide-shot-impact-wet");
                    break;
                }
            }
            Ensure(gotShot, "fixture tide shot + wet");

            // Dense combat with Shade + Rift Warden (Wave 8) passing behind/in front of TIDE/FLAME with HP + 2 status badges + occlusion.
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return Hold(.4f);
            EnsureFocused();
            var scenario = (BattleScenarioConfig)typeof(BattleSceneController).GetField("scenario", Flags).GetValue(Battle);
            var bossSim = scenario.CreateSimulation();
            var cp = bossSim.ExportCheckpoint();
            cp.gold = 20000;
            cp.waveIndex = 7; // Wave 8: Shade + Rift Warden
            cp.elementProgression.startResonanceId = "flame";
            cp.elementProgression.choicesEarned = 2;
            cp.elementProgression.choicesSpent = 2;
            cp.elementProgression.spentChoices = new[]
            {
                new SpentElementChoiceCheckpoint { choiceId = "after-wave-3", elementId = "tide" },
                new SpentElementChoiceCheckpoint { choiceId = "after-wave-6", elementId = "gale" }
            };
            cp.elementProgression.unlockedElementIds = new[] { "flame", "tide", "gale" };
            cp.elementProgression.pendingChoiceId = "none";
            bossSim.RestoreCheckpoint(cp);
            typeof(BattleSceneController).GetField("_simulation", Flags).SetValue(Battle, bossSim);
            Battle.GetComponent<BattleCheckpointController>().Configure(null, bossSim, scenario.ScenarioContentId);
            Battle.ResetPresentation();
            Write("fixture-dense", "explicit wave-8 dense/boss fixture on production Battle scene");

            // Place TIDE L1/L2/L3 + FLAME L1 + GALE L1 near mid-late route so Shade pack + Rift Warden pass together with HP + 2 status badges + occlusion.
            Ensure(Battle.PlaceTower(new TowerDefinitionId("tide"), new GridCoordinate(-1, 0)).Success, "dense tide L1");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("tide"), new GridCoordinate(1, 0)).Success, "dense tide L2");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("tide"), new GridCoordinate(1, 1)).Success, "dense tide L3");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("flame"), new GridCoordinate(-1, -1)).Success, "dense flame");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("gale"), new GridCoordinate(2, -1)).Success, "dense gale");
            Ensure(Battle.UpgradeTower(bossSim.State.Towers.Single(t => t.Coordinate == new GridCoordinate(1, 0)).Id).Success, "dense tide L2 up");
            var t3Id = bossSim.State.Towers.Single(t => t.Coordinate == new GridCoordinate(1, 1)).Id;
            Ensure(Battle.UpgradeTower(t3Id).Success && Battle.UpgradeTower(t3Id).Success, "dense tide L3 up");
            yield return Hold(.25f);
            Click("Start Wave Button");

            var denseDeadline = Time.unscaledTimeAsDouble + 35;
            var gotDense = false;
            var origScale = Time.timeScale;
            try
            {
                Time.timeScale = 2f;
                while (Time.unscaledTimeAsDouble < denseDeadline && Battle.Simulation.State.Phase == BattlePhase.Combat)
                {
                    yield return End;
                    var enemies = Battle.Simulation.State.Enemies;
                    var boss = enemies.FirstOrDefault(e => e.Definition.Id.Value == BossHudController.BossId);
                    var hasMultiStatus = enemies.Any(e => e.Statuses.Count >= 2);
                    if (boss != null && boss.DistanceAlongPath >= 2.2f && hasMultiStatus)
                    {
                        Time.timeScale = 1f;
                        yield return End;
                        gotDense = true;
                        SaveStill("06-dense-combat-occlusion-boss");
                        break;
                    }
                }
            }
            finally { Time.timeScale = origScale; }
            Ensure(gotDense, "dense combat with boss + multi-status captured");
            MeasureTideAllocations();
        }

        private IEnumerator Video()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return Hold(.4f);
            SetupAllOpenFixture(20000, 0);
            Write("video-fixture", "continuous Play Mode recording: idle, Upgrade L1->L2->L3, real combat shot/impact/Wet, Pause, Resume");

            var tideCell = new GridCoordinate(-1, 0);
            var flameCell = new GridCoordinate(-1, -1);
            Ensure(Battle.PlaceTower(new TowerDefinitionId("flame"), flameCell).Success, "video flame");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("tide"), tideCell).Success, "video tide");
            yield return Hold(.3f);

            StartVideo();
            _marker = "idle-L1";
            yield return Hold(2.0f);

            _marker = "upgrade-L2";
            Tap(tideCell);
            yield return Hold(.35f);
            Click("Upgrade Button");
            yield return Hold(1.4f);

            _marker = "upgrade-L3";
            Click("Upgrade Button");
            yield return Hold(1.4f);
            Click("Close Tower Button");
            yield return Hold(.35f);

            _marker = "combat-shot";
            Click("Start Wave Button");
            yield return Hold(3.8f);

            _marker = "pause";
            Click("Pause Button");
            var pausedTick = Battle.Simulation.State.Tick;
            yield return Hold(1.6f);
            Ensure(Battle.Simulation.State.Tick == pausedTick, "video pause froze tick");

            _marker = "resume";
            EnsureFocused(resumeIfPaused: false);
            Click("Resume Button");
            yield return Hold(2.2f);
            Ensure(Battle.Simulation.State.Tick > pausedTick, "video resume advanced combat");

            yield return StopVideo();
        }

        private IEnumerator Profiles()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return Hold(.4f);
            var sim = SetupAllOpenFixture(20000, 0);
            Write("profiles", "four screen profiles with TIDE L1/L2/L3, FLAME and selected footprint");

            var tide1 = new GridCoordinate(2, -2);
            var tide2 = new GridCoordinate(-1, 0);
            var tide3 = new GridCoordinate(-4, 1);
            var flame = new GridCoordinate(2, -3);
            Ensure(Battle.PlaceTower(new TowerDefinitionId("flame"), flame).Success, "profile flame");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("tide"), tide1).Success, "profile tide1");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("tide"), tide2).Success, "profile tide2");
            Ensure(Battle.PlaceTower(new TowerDefinitionId("tide"), tide3).Success, "profile tide3");
            Ensure(Battle.UpgradeTower(sim.State.Towers.Single(t => t.Coordinate == tide2).Id).Success, "profile tide2 L2");
            var id3 = sim.State.Towers.Single(t => t.Coordinate == tide3).Id;
            Ensure(Battle.UpgradeTower(id3).Success && Battle.UpgradeTower(id3).Success, "profile tide3 L3");

            foreach (var (width, height, dpr, side, bottom, label) in new[]
                     {
                         (1600, 900, 1, 0, 0, "baseline-1600x900"),
                         (1136, 640, 2, 0, 0, "narrow-1136x640"),
                         (2556, 1179, 3, 132, 63, "modern-2556x1179"),
                         (2048, 1536, 2, 0, 40, "ipad-2048x1536")
                     })
            {
                ConfigureGameView(width, height);
                _sideInset = side;
                _bottomInset = bottom;
                yield return Hold(.5f);
                Ensure(Screen.width == width && Screen.height == height, label + " dimensions");
                Tap(tide2);
                yield return Hold(.2f);
                yield return Still(label, 0);
                Click("Close Tower Button");
                yield return Hold(.15f);
            }
        }

        private void MeasureTideAllocations()
        {
            var view = FindFirstObjectByType<InkTideView>();
            if (view == null) return;
            view.Advance(0.016f);
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 1000; i++) view.Advance(0.016f);
            var idleAlloc = GC.GetAllocatedBytesForCurrentThread() - before;
            before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 1000; i++)
            {
                view.Aim(view.transform.position + ((i & 1) == 0 ? Vector3.right : Vector3.left));
                view.Recoil();
                view.Advance(0.016f);
            }
            var shotAlloc = GC.GetAllocatedBytesForCurrentThread() - before;
            Write("tide-allocations", $"1000 idle={idleAlloc}; 1000 shot={shotAlloc}");
        }

        private void Tap(GridCoordinate cell)
        {
            var center = Battle.Simulation.Grid.Map.GetCellCenter(cell);
            var screen = (Vector2)Camera.main.WorldToScreenPoint(new Vector3(center.X, 0, center.Y));
            Raycast(screen);
            Ensure(Hits.Count == 0, $"world ray unoccluded at {cell} {screen}");
            Placement.DispatchPointer(screen, 170, TouchPhase.Began);
            Placement.DispatchPointer(screen, 170, TouchPhase.Ended);
            Write("world", $"{cell}\t{screen}\t{Placement.SelectedTowerId}\t{Overlay.AvailableMarkCount}");
        }

        private static void Raycast(Vector2 position)
        {
            Canvas.ForceUpdateCanvases();
            Hits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, Hits);
        }

        private IEnumerator Hold(float seconds)
        {
            var until = Time.unscaledTimeAsDouble + seconds;
            while (Time.unscaledTimeAsDouble < until) yield return End;
        }

        private IEnumerator Still(string name, float hold)
        {
            yield return null;
            yield return Hold(.14f);
            yield return End;
            SaveStill(name);
            yield return Hold(hold);
        }

        private void SaveStill(string name)
        {
            _marker = name;
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(_folder, name + ".png"), image.EncodeToPNG());
            Destroy(image);
            Write("png", $"{name}\t{Screen.width}x{Screen.height}\t{FindFirstObjectByType<BattleHudSafeArea>().AppliedArea}");
        }

        private static Button Button(string name) =>
            FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(button => button.name == name);

        private void Click(string name)
        {
            Canvas.ForceUpdateCanvases();
            var button = Button(name);
            Ensure(button.isActiveAndEnabled && button.interactable, "active button " + name);
            var rect = (RectTransform)button.transform;
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)),
                button = PointerEventData.InputButton.Left
            };
            Hits.Clear();
            EventSystem.current.RaycastAll(pointer, Hits);
            Ensure(Hits.Count > 0 && Hits[0].gameObject == button.gameObject, "raycast " + name);
            pointer.pointerCurrentRaycast = Hits[0];
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            Write("tap", $"{name}\t{pointer.position}");
        }

        private void LateUpdate()
        {
            if (_sideInset == 0 && _bottomInset == 0) return;
            var safe = FindFirstObjectByType<BattleHudSafeArea>();
            if (safe == null) return;
            var size = new Vector2(Screen.width, Screen.height);
            var rectangle = new Rect(_sideInset, _bottomInset, size.x - _sideInset * 2, size.y - _bottomInset);
            ApplyArea.Invoke(safe, new object[] { rectangle, size, 1f });
        }

        private void StartVideo()
        {
            _videoTarget = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32);
            _videoTarget.Create();
            _videoBytes = new byte[Width * Height * 4];
            _encoder = new Process
            {
                StartInfo = new ProcessStartInfo(Environment.GetEnvironmentVariable("VEILWARD_CAPTURE_FFMPEG") ?? "/opt/homebrew/bin/ffmpeg",
                    $"-hide_banner -loglevel error -y -f rawvideo -pix_fmt rgba -video_size {Width}x{Height} -framerate {Fps} -i pipe:0 " +
                    $"-threads 3 -c:v libx264 -preset veryfast -crf 21 -pix_fmt yuv420p -movflags +faststart \"{Path.Combine(_folder, "gameview.mp4")}\"")
                {
                    UseShellExecute = false,
                    RedirectStandardInput = true
                }
            };
            Ensure(_encoder.Start(), "FFmpeg started");
            _record = true;
            StartCoroutine(RecordFrames());
        }

        private IEnumerator RecordFrames()
        {
            var next = Time.unscaledTimeAsDouble;
            while (_record && !_videoFailed)
            {
                yield return End;
                if (!_record) yield break;
                var now = Time.unscaledTimeAsDouble;
                if (_pending || now < next) continue;
                var copies = Math.Min(Fps, (int)((now - next) * Fps) + 1);
                next += copies / (double)Fps;
                ScreenCapture.CaptureScreenshotIntoRenderTexture(_videoTarget);
                _pending = true;
                AsyncGPUReadback.Request(_videoTarget, 0, TextureFormat.RGBA32, request =>
                {
                    _pending = false;
                    if (request.hasError) { _videoFailed = true; return; }
                    request.GetData<byte>().CopyTo(_videoBytes);
                    for (var i = 0; i < copies; i++)
                        _encoder.StandardInput.BaseStream.Write(_videoBytes, 0, _videoBytes.Length);
                });
                for (var i = 0; i < copies; i++) Write("frame", $"{_frames++}\t{_marker}");
            }
        }

        private IEnumerator StopVideo()
        {
            _record = false;
            while (_pending) yield return null;
            _encoder.StandardInput.Close();
            Ensure(_encoder.WaitForExit(8000) && _encoder.ExitCode == 0 && !_videoFailed && _frames > 0, "video encoded");
        }

        private void Write(string kind, string details)
        {
            var battle = Battle;
            var state = battle != null ? battle.Simulation?.State : null;
            _receipt.WriteLine($"{kind}\t{Time.unscaledTimeAsDouble:F4}\t{state?.Phase}\t{state?.Tick}\t" +
                $"{state?.Gold}\t{state?.BaseHealth}\t{state?.Kills}\t{details}");
        }

        private void OnDestroy()
        {
            _record = false;
            _receipt?.Dispose();
            if (_encoder != null)
            {
                if (!_encoder.HasExited) _encoder.StandardInput.Close();
                _encoder.Dispose();
            }
            if (_videoTarget != null)
            {
                _videoTarget.Release();
                Destroy(_videoTarget);
            }
            MainMenuController.CheckpointStoreFactory = null;
        }

        private static void ConfigureGameView(int width, int height)
        {
            var assembly = typeof(UnityEditor.Editor).Assembly;
            var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
            var sizes = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
            var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { sizesType.GetProperty("currentGroupType").GetValue(sizes) });
            var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"),
                new[] { Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), (object)width, height, $"Tide {width}×{height}" });
            var groupType = group.GetType();
            groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
            var view = EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
            view.GetType().GetProperty("selectedSizeIndex", Flags).SetValue(view, (int)groupType.GetMethod("GetTotalCount").Invoke(group, null) - 1);
            view.Focus();
        }

        private static void Ensure(bool condition, string step)
        {
            if (!condition) throw new InvalidOperationException("ART.REWORK.1a capture: " + step);
        }
    }
}
#endif
