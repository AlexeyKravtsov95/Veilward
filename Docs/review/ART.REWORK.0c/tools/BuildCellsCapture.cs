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
    // Временно компилируется только для локального GameView evidence.
    public sealed class BuildCellsCapture : MonoBehaviour
    {
        private const int Width = 1600, Height = 900, Fps = 15;
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly WaitForEndOfFrame End = new WaitForEndOfFrame();
        private static readonly MethodInfo ApplyArea = typeof(BattleHudSafeArea).GetMethod("ApplySafeArea", Flags);
        private static readonly List<RaycastResult> Hits = new List<RaycastResult>();
        private static readonly GridCoordinate Near = new GridCoordinate(3, 3);
        private static readonly GridCoordinate Center = new GridCoordinate(-4, 0);
        private static readonly GridCoordinate FirstTower = new GridCoordinate(2, 1);
        private int _sideInset, _bottomInset, _frames;
        private string _folder, _marker = "start";
        private StreamWriter _receipt;
        private RenderTexture _videoTarget;
        private Process _encoder;
        private byte[] _videoBytes;
        private bool _record, _pending, _videoFailed;

        public static void Begin(string mode)
        {
            var root = new GameObject("ART.REWORK.0c GameView capture");
            DontDestroyOnLoad(root);
            var driver = root.AddComponent<BuildCellsCapture>();
            driver.StartCoroutine(driver.Run(mode));
        }

        private IEnumerator Run(string mode)
        {
            _folder = Path.GetFullPath(Path.Combine("TestResults/ART105/capture", mode));
            Directory.CreateDirectory(_folder);
            _receipt = new StreamWriter(Path.Combine(_folder, "events.tsv"), false) { AutoFlush = true };
            ConfigureGameView(Width, Height);
            yield return Hold(.4f);
            Ensure(Screen.width == Width && Screen.height == Height, "baseline dimensions");
            var store = new WaveCheckpointStore(Path.Combine(_folder, "sessions", Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(store.RootDirectory);
            MainMenuController.CheckpointStoreFactory = () => store;

            switch (mode)
            {
                case "play": yield return Play(); break;
                case "families": yield return Families(); break;
                case "profiles": yield return Profiles(); break;
                default: throw new ArgumentOutOfRangeException(nameof(mode));
            }

            File.WriteAllText(Path.Combine(_folder, "complete.txt"), $"{mode} {_frames}\n");
            Destroy(gameObject);
        }

        private IEnumerator NewGame(string element)
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return Hold(.3f);
            Click("New Game Button");
            yield return Hold(.5f);
            Click(element);
            Click("Confirm Element Button");
            yield return Hold(.35f);
            Ensure(Battle.Simulation.State.Gold == 150 && NoMarks, "new production Preparation");
        }

        private static BattleSceneController Battle => FindFirstObjectByType<BattleSceneController>();
        private static BattlePlacementController Placement => Battle.GetComponent<BattlePlacementController>();
        private static BuildCellOverlay Overlay => FindFirstObjectByType<BuildCellOverlay>(FindObjectsInactive.Include);
        private static bool NoMarks => !Overlay.isActiveAndEnabled && Overlay.AvailableMarkCount == 0;

        private IEnumerator Play()
        {
            yield return NewGame("flame");
            yield return Still("01-idle-preparation", 0);
            Tap(Battle.Simulation.Path.Points[1]);
            Ensure(NoMarks && !Placement.HasSelection, "path has no build selection");
            yield return Still("02-invalid-path", 0);
            Tap(FirstTower);
            yield return Hold(.12f);
            Click("Catalog flame");
            Click("Confirm Button");
            yield return Hold(.3f);
            Click("Start Wave Button");
            var deadline = Time.unscaledTimeAsDouble + 45;
            while (Battle.Simulation.State.Phase == BattlePhase.Combat && Time.unscaledTimeAsDouble < deadline)
                yield return End;
            yield return Hold(.3f);
            Ensure(Battle.Simulation.State.Phase == BattlePhase.WaveComplete, "first wave earned in production Update");
            Click("Next Wave Button");
            yield return Hold(.35f);
            var earnedGold = Battle.Simulation.State.Gold;
            var flame = Battle.Simulation.TowerCatalog.Get(new TowerDefinitionId("flame"));
            Ensure(earnedGold >= flame.Levels[1].Price, "first wave earned the upgrade");
            Write("earned", $"after wave 1: tick={Battle.Simulation.State.Tick}, gold={earnedGold}");

            StartVideo();
            yield return Hold(.55f);
            Tap(Center);
            Ensure(Placement.SelectedCell == Center && Overlay.AvailableMarkCount > 0, "empty cell opens drawer and marks");
            MeasureRefresh();
            yield return Still("03-build-drawer", .55f);
            Click("Catalog tide");
            Ensure(!Button("Confirm Button").interactable && Overlay.AvailableMarkCount > 0, "locked Tide leaves footprint");
            yield return Still("04-locked", .35f);
            Click("Catalog flame");
            Ensure(Button("Confirm Button").interactable, "Flame available");
            yield return Still("05-preview-and-range", .75f);
            Click("Cancel Button");
            Ensure(NoMarks && Battle.Simulation.State.Towers.Count == 1 && Battle.Simulation.State.Gold == earnedGold,
                "Cancel leaves gold, tower count and overlay clear");
            yield return Still("06-cancel", .45f);
            Tap(FirstTower);
            Ensure(Placement.SelectedTowerId.HasValue && Overlay.AvailableMarkCount == 0, "occupied cell shows tower card");
            yield return Still("07-occupied", .55f);
            Click("Upgrade Button");
            Ensure(Battle.Simulation.State.Towers[0].Level == 2 &&
                Battle.Simulation.State.Gold == earnedGold - flame.Levels[1].Price, "paid Flame upgrade");
            yield return Still("08-upgrade", .6f);
            Click("Sell Button");
            yield return Still("09-sell-confirmation", .45f);
            Click("Confirm Sell Button");
            var afterSell = earnedGold - flame.Levels[1].Price + (flame.Levels[0].Price + flame.Levels[1].Price) * 70 / 100;
            Ensure(NoMarks && Battle.Simulation.State.Towers.Count == 0 && Battle.Simulation.State.Gold == afterSell, "single refund");
            yield return Still("10-sold", .45f);
            Tap(Center);
            yield return Hold(.12f);
            Click("Catalog flame");
            yield return Hold(.4f);
            Click("Confirm Button");
            Ensure(NoMarks && Battle.Simulation.State.Towers.Count == 1 &&
                Battle.Simulation.State.Gold == afterSell - flame.Levels[0].Price, "single purchase");
            yield return Still("11-built", .5f);
            var safeTick = Battle.Simulation.State.Tick;
            Click("Start Wave Button");
            yield return Hold(1.7f);
            Ensure(NoMarks && Battle.Simulation.State.Tick > safeTick && Battle.Simulation.State.Enemies.Count != 0,
                "production Update in Combat");
            yield return Still("12-combat", 1.2f);
            yield return StopVideo();
            Click("Pause Button");
            yield return Hold(.35f);
            Click("Main Menu Button");
            yield return Hold(.45f);
            Click("Continue Button");
            yield return Hold(.5f);
            Ensure(NoMarks && Battle.Simulation.State.Phase == BattlePhase.Preparation &&
                Battle.Simulation.State.Tick == safeTick && Battle.Simulation.State.Towers.Count == 1 &&
                Battle.Simulation.State.Gold == afterSell - flame.Levels[0].Price, "Continue from saved Preparation");
            yield return Still("13-continue", 0);
        }

        private IEnumerator Families()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return Hold(.45f);
            var scenario = (BattleScenarioConfig)typeof(BattleSceneController).GetField("scenario", Flags).GetValue(Battle);
            var simulation = scenario.CreateHistoricalAllOpenSimulation();
            var rich = simulation.ExportCheckpoint();
            rich.gold = 20000;
            simulation.RestoreCheckpoint(rich);
            typeof(BattleSceneController).GetField("_simulation", Flags).SetValue(Battle, simulation);
            Battle.GetComponent<BattleCheckpointController>().Configure(null, simulation, "eight-wave-v1");
            Battle.ResetPresentation();
            Write("fixture", "historical all-open sandbox with 20000 injected gold, production scene and model paths");
            // Три пары оставляют все основания видимыми при штатной камере и открытой карточке.
            var cells = new[] { new GridCoordinate(2, -3), new GridCoordinate(2, -2), new GridCoordinate(-1, -1),
                new GridCoordinate(-1, 0), new GridCoordinate(-4, 1), new GridCoordinate(-3, 1) };
            var ids = new[] { "flame", "tide", "gale", "stone", "steam", "storm" };
            for (var i = 0; i < ids.Length; i++)
                Ensure(Battle.PlaceTower(new TowerDefinitionId(ids[i]), cells[i]).Success, "fixture place " + ids[i]);
            for (var level = 1; level <= 3; level++)
            {
                Ensure(simulation.State.Towers.All(tower => tower.Level == level), "fixture level " + level);
                yield return Hold(.3f);
                Tap(cells[0]);
                Ensure(Placement.SelectedTowerId.HasValue && Overlay.AvailableMarkCount == 0, "fixture occupied card");
                yield return Still($"adjacent-l{level}", .15f);
                Click("Close Tower Button");
                yield return Hold(.15f);
                if (level < 3)
                {
                    foreach (var tower in simulation.State.Towers)
                        Ensure(Battle.UpgradeTower(tower.Id).Success, "fixture upgrade " + tower.Id.Value);
                }
            }

            for (var i = 0; i < ids.Length; i++)
            {
                Tap(new GridCoordinate(1, 1));
                yield return Hold(.12f);
                Click("Catalog " + ids[i]);
                Ensure(Button("Confirm Button").interactable, "all-open preview " + ids[i]);
                yield return Still("preview-" + ids[i], 0);
                Click("Cancel Button");
                yield return Hold(.12f);
            }
        }

        private IEnumerator Profiles()
        {
            yield return NewGame("flame");
            foreach (var (width, height, dpr, side, bottom, label) in new[]
                     {
                         (1600, 900, 1, 0, 0, "baseline"),
                         (1136, 640, 2, 0, 0, "narrow"),
                         (2556, 1179, 3, 132, 63, "modern"),
                         (2048, 1536, 2, 0, 40, "ipad")
                     })
            {
                ConfigureGameView(width, height);
                _sideInset = side;
                _bottomInset = bottom;
                yield return Hold(.5f);
                Ensure(Screen.width == width && Screen.height == height, label + " dimensions");
                Tap(Near);
                yield return Hold(.12f);
                Click("Catalog flame");
                yield return Hold(.12f);
                var drawer = (RectTransform)Button("Confirm Button").transform.parent;
                var footprint = Overlay.transform.position;
                for (var x = -1; x <= 1; x += 2)
                for (var z = -1; z <= 1; z += 2)
                {
                    var corner = footprint + new Vector3(x * BuildCellOverlay.FootprintHalfExtent, 0, z * BuildCellOverlay.FootprintHalfExtent);
                    Ensure(!RectTransformUtility.RectangleContainsScreenPoint(drawer, Camera.main.WorldToScreenPoint(corner)),
                        label + " drawer clears selected footprint");
                }
                MeasureTargets(label, dpr);
                yield return Still(label + "-drawer", 0);
                Click("Cancel Button");
                yield return Hold(.15f);
                Tap(Center);
                yield return Hold(.12f);
                Click("Catalog flame");
                MeasureTargets(label, dpr);
                yield return Still(label + "-center", 0);
                Click("Cancel Button");
                yield return Hold(.25f);
            }
        }

        private void MeasureRefresh()
        {
            var grid = Battle.Simulation.Grid;
            var other = new GridCoordinate(-3, 0);
            var overlay = Overlay;
            overlay.Show(grid, other, true);
            overlay.Show(grid, Center, true);
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 1000; i++) overlay.Show(grid, Center, true);
            var steady = GC.GetAllocatedBytesForCurrentThread() - before;
            before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 1000; i++) overlay.Show(grid, (i & 1) == 0 ? other : Center, true);
            var changed = GC.GetAllocatedBytesForCurrentThread() - before;
            Write("mark-allocations", $"1000 steady={steady}; 1000 changed={changed}");
        }

        private void MeasureTargets(string profile, int dpr)
        {
            var safe = FindFirstObjectByType<BattleHudSafeArea>().AppliedArea;
            foreach (var button in Placement.CatalogButtons.Concat(new[] { Button("Confirm Button"), Button("Cancel Button") }))
            {
                var corners = new Vector3[4];
                ((RectTransform)button.transform).GetWorldCorners(corners);
                var rectangle = Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
                Ensure(safe.Contains(rectangle.min) && safe.Contains(rectangle.max), button.name + " inside safe area");
                Ensure(rectangle.width / dpr >= 44 && rectangle.height / dpr >= 44, button.name + " minimum touch size");
                Raycast(rectangle.center);
                Ensure(Hits.Count > 0 && Hits[0].gameObject == button.gameObject, button.name + " target raycast");
                Write("target", $"{profile}\t{button.name}\t{rectangle.width / dpr:F2}x{rectangle.height / dpr:F2}pt");
            }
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
                // Сохраняем темп записи, повторяя текущий GameView кадр при задержке выдачи кадра.
                var copies = Math.Min(Fps, (int)((now - next) * Fps) + 1);
                next += copies / (double)Fps;
                ScreenCapture.CaptureScreenshotIntoRenderTexture(_videoTarget);
                _pending = true;
                AsyncGPUReadback.Request(_videoTarget, 0, TextureFormat.RGBA32, request =>
                {
                    _pending = false;
                    if (request.hasError)
                    {
                        _videoFailed = true;
                        return;
                    }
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
                new[] { Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), (object)width, height, $"UI {width}×{height}" });
            var groupType = group.GetType();
            groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
            var view = EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
            view.GetType().GetProperty("selectedSizeIndex", Flags).SetValue(view, (int)groupType.GetMethod("GetTotalCount").Invoke(group, null) - 1);
            view.Focus();
        }

        private static void Ensure(bool condition, string step)
        {
            if (!condition) throw new InvalidOperationException("ART.REWORK.0c capture: " + step);
        }
    }
}
#endif
