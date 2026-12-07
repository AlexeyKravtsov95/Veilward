using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Veilward.Application;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Veilward.Tests.PlayMode
{
    public sealed class MissionVisualPlayModeTests
    {
        private const float StepSeconds = 1f / SimulationTiming.TicksPerSecond;

        [UnityTest]
        public IEnumerator CampaignMaps_ShowContextualBuildAndHeartPulse()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_MAP59_CAPTURE_DIR");
            var video = Environment.GetEnvironmentVariable("VEILWARD_MAP59_VIDEO_DIR");
            var isolate = Environment.GetEnvironmentVariable("VEILWARD_MAP59_ISOLATE") == "1";
            var store = new WaveCheckpointStore(Path.Combine(Path.GetTempPath(), "veilward-maps-" + Guid.NewGuid()));
            var previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            MainMenuController.CheckpointStoreFactory = () => store;
            BattleSessionContext.Clear();
            var touchscreen = InputSystem.AddDevice<Touchscreen>();
            VeilwardMusicPlayer audio = null;
            AudioPreferences previousAudio = default;
            try
            {
                var progress = new CampaignProgressStore(store.RootDirectory);
                Assert.That(new TutorialProgressStore(store.RootDirectory).TryWrite(TutorialProgress.Skipped), Is.True);
                Assert.That(progress.TryUnlockObservatory(), Is.True);
                foreach (var (name, cell) in new[]
                         {
                             ("sanctuary", new GridCoordinate(-4, -1)),
                             ("bridge", new GridCoordinate(-4, -1)),
                             ("observatory", new GridCoordinate(-1, 0))
                         })
                {
                    yield return SceneManager.LoadSceneAsync("MainMenu");
                    yield return null;
                    var menu = Object.FindFirstObjectByType<MainMenuController>();
                    if (audio == null)
                    {
                        audio = VeilwardMusicPlayer.Instance;
                        Assert.That(audio, Is.Not.Null);
                        previousAudio = audio.Preferences;
                        audio.SetPreferences(new AudioPreferences(1f, AudioPreferences.DefaultMusic, false));
                    }
                    var entry = name == "bridge" ? menu.BridgeButton :
                        name == "observatory" ? menu.ObservatoryButton : menu.NewGameButton;
                    Assert.That(entry.interactable, Is.True, name);
                    entry.onClick.Invoke();
                    yield return null;
                    yield return null;
                    var battle = Object.FindFirstObjectByType<BattleSceneController>();
                    Assert.That(battle, Is.Not.Null, name);
                    var simulation = battle.Simulation;
                    Assert.That(battle.ChooseElement(new ChooseElementCommand(
                        simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
                    battle.OpeningFoxBanner.Dismiss();
                    battle.FreezePresentationClock();
                    yield return null;
                    yield return Capture(output, name + "-preparation");
                    if (isolate) yield return CaptureIsolation(output, name, battle);

                    var placement = battle.GetComponent<BattlePlacementController>();
                    var camera = Camera.main;
                    var overlay = Object.FindFirstObjectByType<BuildCellOverlay>(FindObjectsInactive.Include);
                    Assert.That(overlay.isActiveAndEnabled, Is.False, name);
                    var environment = battle.SealHeart.transform.parent;
                    var environmentName = environment.name;
                    Assert.That(environment.Find("Build Pads"), Is.Null, name);
                    Assert.That(battle.SealHeart.GetComponentsInChildren<LineRenderer>(true), Is.Empty, name);
                    AssertRoadMeetsHeart(battle, environment, name);
                    yield return VerifyBuildMask(battle, placement, overlay);

                    var screen = (Vector2)camera.WorldToScreenPoint(battle.GetCellCenter(cell));
                    InputSystem.QueueStateEvent(touchscreen, new TouchState { touchId = 1, position = screen, phase = TouchPhase.Began });
                    yield return null;
                    InputSystem.QueueStateEvent(touchscreen, new TouchState { touchId = 1, position = screen, phase = TouchPhase.Ended });
                    yield return null;
                    yield return null;
                    Assert.That(placement.HasSelection, Is.True, name);
                    Assert.That(placement.SelectedCell, Is.EqualTo(cell), name);
                    Assert.That(overlay.isActiveAndEnabled, Is.True, name);
                    placement.SelectTowerType(new TowerDefinitionId("flame"));
                    yield return null;
                    yield return Capture(output, name + "-selection");
                    placement.ConfirmSelection();
                    yield return null;
                    yield return null;
                    var tower = simulation.State.Towers.Single();
                    Assert.That(tower.Coordinate, Is.EqualTo(cell), name);
                    var view = battle.transform.Find($"Tower {tower.Id.Value}");
                    Assert.That(view, Is.Not.Null, name);
                    Assert.That(view.position, Is.EqualTo(battle.GetCellCenter(cell)));
                    Assert.That(overlay.isActiveAndEnabled, Is.False, name);
                    yield return Capture(output, name + "-built");

                    var health = simulation.State.BaseHealth;
                    var gold = simulation.State.Gold;
                    Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                    battle.FreezePresentationClock();
                    battle.AdvanceFrame(0);
                    for (var tick = 0; tick < 20; tick++) battle.AdvanceFrame(StepSeconds);
                    yield return Capture(output, name + "-combat");
                    if (name == "observatory")
                    {
                        if (!string.IsNullOrEmpty(video))
                        {
                            for (var frame = 0; frame < 60; frame++)
                            {
                                yield return Capture(video, $"observatory-combat-{frame:00}");
                                battle.AdvanceFrame(StepSeconds);
                                battle.AdvanceFrame(StepSeconds);
                            }
                        }
                        // На террасе FLAME держит врагов до последнего прорыва, когда волна уже завершается.
                        yield return VerifyContinue(store, environmentName, cell, health, gold);
                        battle = Object.FindFirstObjectByType<BattleSceneController>();
                        simulation = battle.Simulation;
                        Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                        battle.FreezePresentationClock();
                        battle.AdvanceFrame(0);
                    }
                    for (var tick = 0; tick < 1800 && simulation.State.Phase == BattlePhase.Combat &&
                         simulation.State.BaseHealth == health; tick++)
                        battle.AdvanceFrame(StepSeconds);
                    Assert.That(simulation.State.BaseHealth, Is.LessThan(health), name);
                    Assert.That(battle.SealHeart.IsLeakPulseActive, Is.True, name);
                    Assert.That(audio.GetComponentsInChildren<AudioSource>()
                        .Any(source => source.clip != null && source.clip.name == "HeartDamage" && source.isPlaying), Is.True, name);
                    for (var tick = 1; tick <= 24; tick++)
                    {
                        battle.AdvanceFrame(StepSeconds);
                        if (tick == 6) yield return Capture(output, name + "-leak");
                        yield return Capture(video, $"{name}-{tick:00}");
                    }

                    if (name != "observatory")
                        yield return VerifyContinue(store, environmentName, cell, health, gold);
                }
            }
            finally
            {
                if (audio != null) audio.SetPreferences(previousAudio);
                InputSystem.RemoveDevice(touchscreen);
                BattleSessionContext.Clear();
                Time.timeScale = previousTimeScale;
                MainMenuController.CheckpointStoreFactory = null;
                if (Directory.Exists(store.RootDirectory)) Directory.Delete(store.RootDirectory, true);
            }
        }

        private static IEnumerator VerifyContinue(WaveCheckpointStore store, string environmentName,
            GridCoordinate cell, int health, int gold)
        {
            Assert.That(File.Exists(store.PrimaryPath), Is.True);
            Object.FindFirstObjectByType<BattleSceneController>().ReturnToMenu();
            yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.ContinueButton.interactable, Is.True, environmentName);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            Assert.That(battle.SealHeart.transform.parent.name, Is.EqualTo(environmentName));
            var restored = battle.Simulation.State;
            Assert.That(restored.Phase, Is.EqualTo(BattlePhase.Preparation), environmentName);
            Assert.That(restored.BaseHealth, Is.EqualTo(health), environmentName);
            Assert.That(restored.Gold, Is.EqualTo(gold), environmentName);
            Assert.That(restored.Towers.Single().Coordinate, Is.EqualTo(cell));
            Assert.That(battle.SealHeart.IsLeakPulseActive, Is.False, environmentName);
            Assert.That(Object.FindFirstObjectByType<BuildCellOverlay>(FindObjectsInactive.Include)
                .isActiveAndEnabled, Is.False, environmentName);
        }

        private static IEnumerator VerifyBuildMask(BattleSceneController battle, BattlePlacementController placement,
            BuildCellOverlay overlay)
        {
            var camera = Camera.main;
            var grid = battle.Simulation.Grid;
            var map = grid.Map;
            var gold = battle.Simulation.State.Gold;
            var cells = (from y in Enumerable.Range(map.Origin.Y, map.Height)
                         from x in Enumerable.Range(map.Origin.X, map.Width)
                         select new GridCoordinate(x, y)).ToArray();
            var availableCount = cells.Count(cell => grid.GetState(cell) == GridCellState.Available);
            foreach (var cell in cells)
            {
                var center = battle.GetCellCenter(cell);
                var screen = (Vector2)camera.WorldToScreenPoint(center);
                placement.DispatchPointer(screen, 810, TouchPhase.Began);
                placement.DispatchPointer(screen, 810, TouchPhase.Ended);
                var available = grid.GetState(cell) == GridCellState.Available;
                Assert.That(placement.HasSelection, Is.EqualTo(available), cell.ToString());
                Assert.That(overlay.isActiveAndEnabled, Is.EqualTo(available), cell.ToString());
                if (available)
                {
                    Assert.That(placement.SelectedCell, Is.EqualTo(cell));
                    Assert.That(overlay.AvailableMarkCount, Is.EqualTo(availableCount - 1));
                    Assert.That(overlay.transform.position, Is.EqualTo(new Vector3(center.x, BuildCellOverlay.MarkY, center.z)));
                }
                placement.CancelSelection();
                yield return null;
            }

            Assert.That(battle.Simulation.State.Gold, Is.EqualTo(gold));
            Assert.That(battle.Simulation.State.Towers, Is.Empty);
        }

        private static void AssertRoadMeetsHeart(BattleSceneController battle, Transform environment, string mission)
        {
            var path = battle.Simulation.Path;
            var end = path.GetPosition(path.TotalLength);
            var approach = path.GetPosition(path.TotalLength - .5f);
            var heart = battle.SealHeart.transform;
            Assert.That(heart.position, Is.EqualTo(new Vector3(end.X, 0f, end.Y)));
            var stairs = heart.Find("Sanctuary Stairs").GetComponent<Renderer>();
            var route = environment.Find(mission == "sanctuary" ? "Sanctuary Route/Sanctuary Path Surface" : "Route");
            var road = route.gameObject.AddComponent<MeshCollider>();
            road.sharedMesh = route.GetComponent<MeshFilter>().sharedMesh;
            var ray = new Ray(new Vector3(approach.X, 1f, approach.Y), Vector3.down);
            Assert.That(road.Raycast(ray, out _, 2f), Is.True, mission);
            Assert.That(stairs.bounds.IntersectRay(ray), Is.True, mission);
            Object.Destroy(road);
        }

        private static IEnumerator CaptureIsolation(string output, string name, BattleSceneController battle)
        {
            var environment = battle.SealHeart.transform.parent;
            var renderers = environment.GetComponentsInChildren<Renderer>();
            var tops = renderers.OfType<MeshRenderer>().Where(r => r.GetComponent<MeshFilter>().sharedMesh.name == "SanctuaryIslandTop").ToArray();
            var cliffs = renderers.OfType<MeshRenderer>().Where(r => r.GetComponent<MeshFilter>().sharedMesh.name == "SanctuaryIslandCliff").ToArray();
            var layers = renderers.Where(r => r.enabled && !tops.Contains(r) && !cliffs.Contains(r) &&
                !r.transform.IsChildOf(environment.Find("Sanctuary Backdrop"))).ToArray();
            foreach (var renderer in layers) renderer.enabled = false;
            yield return Capture(output, name + "-terrain-only");
            var light = RenderSettings.sun;
            light.enabled = false;
            yield return Capture(output, name + "-unlit-check");
            light.enabled = true;
            foreach (var renderer in cliffs) renderer.enabled = false;
            yield return Capture(output, name + "-top-only");
            foreach (var renderer in cliffs) renderer.enabled = true;

            var flat = new Texture2D(1, 1);
            flat.SetPixel(0, 0, new Color32(86, 126, 97, 255));
            flat.Apply();
            var block = new MaterialPropertyBlock();
            block.SetTexture("_BaseMap", flat);
            foreach (var renderer in tops) renderer.SetPropertyBlock(block);
            yield return Capture(output, name + "-flat-top");
            foreach (var renderer in cliffs) renderer.SetPropertyBlock(block);
            yield return Capture(output, name + "-flat-seam");

            var checker = new Texture2D(16, 16) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < checker.height; y++)
            for (var x = 0; x < checker.width; x++)
                checker.SetPixel(x, y, (x + y) % 2 == 0 ? new Color(.56f, .68f, .46f) : new Color(.42f, .54f, .38f));
            checker.Apply();
            block.SetTexture("_BaseMap", checker);
            foreach (var renderer in tops) renderer.SetPropertyBlock(block);
            yield return Capture(output, name + "-top-uv");
            foreach (var renderer in tops.Concat(cliffs)) renderer.SetPropertyBlock(null);
            foreach (var renderer in layers) renderer.enabled = true;
            Object.Destroy(flat);
            Object.Destroy(checker);
        }

        private static IEnumerator Capture(string output, string name)
        {
            if (string.IsNullOrEmpty(output)) yield break;
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            Assert.That(image, Is.Not.Null);
            Directory.CreateDirectory(output);
            File.WriteAllBytes(Path.Combine(output, name + ".png"), image.EncodeToPNG());
            Object.Destroy(image);
        }
    }
}
