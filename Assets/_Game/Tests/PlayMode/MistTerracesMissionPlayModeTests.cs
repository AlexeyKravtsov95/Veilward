using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Veilward.Application;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;
using Object = UnityEngine.Object;

namespace Veilward.Tests.PlayMode
{
    public sealed class MistTerracesMissionPlayModeTests : HistoricalCampaignFixture
    {
        private const string ContentId = WaveCheckpointCompatibility.MistTerracesContentId;
        private const string RestartRoot = "VEILWARD_MIST_TERRACES_RESTART_ROOT";
        private const float StepSeconds = 1f / SimulationTiming.TicksPerSecond;
        private static readonly (int Wave, string Tower, int X, int Y)[] Intercept =
        {
            (1, "gale", -5, 0), (1, "gale", -4, 0), (1, "gale", -2, 0),
            (2, "gale", 4, 0), (3, "gale", -2, 2),
            (4, "stone", 3, 0), (4, "stone", 4, 1),
            (5, "stone", 6, 0), (5, "gale", 3, -2),
            (6, "stone", 4, 3), (6, "gale", -3, -2)
        };
        private static readonly (int Wave, string Tower, int X, int Y)[] SteamDefense =
        {
            (1, "flame", -5, 0), (1, "flame", -4, 0), (1, "flame", 3, 0), (1, "flame", 4, 0),
            (2, "flame", -2, 0), (3, "flame", -2, 2),
            (4, "tide", -3, -2), (4, "steam", 4, 1),
            (5, "steam", 4, 3), (6, "steam", 6, 0), (6, "tide", 2, -2)
        };

        private string _temporaryRoot;
        private WaveCheckpointStore _store;
        private float _timeScale;
        private UiLanguage _language;
        private static BattleSceneController Battle => Object.FindFirstObjectByType<BattleSceneController>();
        private CampaignProgressStore Progress => new CampaignProgressStore(_store.RootDirectory);
        private WaveCheckpointEnvelope Checkpoint => WaveCheckpointJson.Deserialize(File.ReadAllText(_store.PrimaryPath));

        [SetUp]
        public void SetUp()
        {
            _language = UiStrings.Language;
            UiStrings.SetLanguage(UiLanguage.English);
            _timeScale = Time.timeScale;
            Time.timeScale = 0f;
            _temporaryRoot = Path.Combine(Path.GetTempPath(), "veilward-mist-" + Guid.NewGuid());
            UseProfile(_temporaryRoot);
            BattleSessionContext.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            UiStrings.SetLanguage(_language);
            BattleSessionContext.Clear();
            MainMenuController.CheckpointStoreFactory = null;
            Time.timeScale = _timeScale;
            if (Directory.Exists(_temporaryRoot)) Directory.Delete(_temporaryRoot, true);
        }

        [UnityTest]
        public IEnumerator SixWaves_TwoDeploymentsWithoutSeal([Values("intercept", "steam")] string strategy)
        {
            var intercept = strategy == "intercept";
            var expectedGold = intercept ? new[] { 137, 172, 225, 205, 231, 293 } :
                new[] { 97, 142, 205, 195, 281, 343 };
            yield return OpenFromSavedGardenVictory();
            Choose(intercept ? "gale" : "flame");
            var battle = Battle;
            var sim = battle.Simulation;
            battle.OpeningFoxBanner.Dismiss();
            if (intercept) yield return Capture("battle-preparation");

            for (var wave = 1; wave <= 6; wave++)
            {
                var before = sim.State.Gold;
                foreach (var build in (intercept ? Intercept : SteamDefense).Where(p => p.Wave == wave))
                    Build(build.Tower, build.X, build.Y);
                if (intercept && wave == 1) yield return CaptureContextualBuildCells();
                if (intercept && wave == 3) yield return CheckIntroduction();
                if (wave == 6)
                {
                    SaveReplayCheckpoint(strategy);
                    if (intercept) CompareWithGateConcentration();
                }

                var health = sim.State.BaseHealth;
                var kills = sim.State.Kills;
                var tick = sim.State.Tick;
                var gold = sim.State.Gold;
                var mixedWave = false;
                Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                battle.FreezePresentationClock();
                for (var frame = 1; frame <= 1800 && sim.State.Phase == BattlePhase.Combat; frame++)
                {
                    battle.AdvanceFrame(StepSeconds);
                    var flyer = sim.State.Enemies.FirstOrDefault(enemy =>
                        enemy.Definition.Id.Value == BattleScenarioConfig.FlyerId);
                    var armored = sim.State.Enemies.Any(enemy => enemy.Definition.Armor > 0);
                    mixedWave |= flyer != null && armored;
                    if (intercept && wave == 3 && frame == 51)
                    {
                        Assert.That(flyer, Is.Not.Null);
                        Assert.That(flyer.DistanceAlongPath, Is.InRange(.1f, 1f));
                        var sprite = battle.GetFlyingBody(flyer.Id).sprite;
                        Assert.That(sprite.name, Does.StartWith("FlyerStride"));
                        yield return Capture("battle-flyer-at-gate", new Vector3(-5.3f, .60f, -1), 420, 290);
                    }
                    if (!intercept && wave == 5 && frame == 152)
                    {
                        Assert.That(flyer != null && armored, Is.True);
                        yield return Capture("battle-mixed-wave");
                    }
                }

                var waveKills = sim.State.Kills - kills;
                TestContext.WriteLine($"MT {strategy} wave={wave} {sim.State.Phase} towers={sim.State.Towers.Count} ticks={sim.State.Tick - tick} " +
                    $"spent={before - gold} earned={sim.State.Gold - gold} gold={sim.State.Gold} kills={waveKills} " +
                    $"leaks={sim.Waves[wave - 1].Count - waveKills} damage={health - sim.State.BaseHealth} heart={sim.State.BaseHealth}");
                Assert.That(sim.State.Phase, Is.EqualTo(wave == 6 ? BattlePhase.Victory : BattlePhase.WaveComplete), $"{strategy} wave {wave}");
                Assert.That(mixedWave, Is.EqualTo(wave >= 4), $"mixed wave {wave}");
                Assert.That(sim.State.Gold, Is.EqualTo(expectedGold[wave - 1]), $"gold after wave {wave}");
                Assert.That(sim.State.BaseHealth, Is.EqualTo(14), $"heart after wave {wave}");
                if (wave == 3) Choose(intercept ? "stone" : "tide");
                if (wave != 6) Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }

            Assert.That(sim.AbilityState.NextCastSequence, Is.EqualTo(1));
            Assert.That(sim.VictoryStars, Is.EqualTo(3));
            Assert.That(Progress.GetBestStars(ContentId), Is.EqualTo(sim.VictoryStars));
            Assert.That(Progress.GetRewardProgress(), Is.EqualTo((6 + sim.VictoryStars, true)));
            yield return Capture($"battle-{strategy}-victory");
            var retry = FindButton("Retry Battle Button");
            Assert.That(retry.isActiveAndEnabled && retry.interactable, Is.True);
            var next = FindButton("Next Mission Button");
            Assert.That(next.isActiveAndEnabled && next.interactable, Is.True);
            if (intercept)
            {
                var victory = Checkpoint;
                Assert.That(victory.state.phase, Is.EqualTo(BattlePhase.Victory));
                next.onClick.Invoke();
                yield return WaitForBattle();
                Assert.That(Checkpoint.scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.MoonlitRuinsContentId));
                Assert.That(Checkpoint.state.waveIndex, Is.Zero);

                // Старый профиль с победой только в резервном слоте и без отдельного рекорда.
                File.Delete(Path.Combine(_store.RootDirectory, "campaign-stars-v1-" + ContentId));
                File.WriteAllText(_store.BackupPath, WaveCheckpointJson.Serialize(victory));
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return null;
                Assert.That(CampaignMenuTestUi.View.Node(5).IsLocked, Is.False);
                Assert.That(Progress.GetBestStars(ContentId), Is.EqualTo(3));
                yield break;
            }
            retry.onClick.Invoke();
            yield return WaitForBattle();
            AssertFresh();
        }

        [UnityTest]
        public IEnumerator RouteAndBothDefenseZonesAreOnTheVisibleTerrain()
        {
            yield return OpenFromSavedGardenVictory();
            Choose("flame");
            Battle.OpeningFoxBanner.Dismiss();
            var environment = Battle.SpawnPortal.transform.parent;
            var route = environment.Find("Route");
            var plateau = environment.Find("Terrace Island/Plateau");
            var cliff = environment.Find("Terrace Island/Cliff");
            var road = route.gameObject.AddComponent<MeshCollider>();
            var grass = plateau.gameObject.AddComponent<MeshCollider>();
            var roadHeight = route.TransformPoint(road.sharedMesh.bounds.center).y;
            var sim = Battle.Simulation;
            var path = sim.Path;
            var camera = Camera.main;
            var start = path.GetPosition(0f);
            var roadStart = camera.WorldToScreenPoint(new Vector3(start.X, roadHeight, start.Y));
            var portal = camera.WorldToScreenPoint(Battle.SpawnPortal.BillboardTransform.position);
            Assert.That(Vector2.Distance(roadStart, portal), Is.LessThan(.5f));
            var end = path.GetPosition(path.TotalLength);
            Assert.That(Battle.SealHeart.transform.position, Is.EqualTo(new Vector3(end.X, 0f, end.Y)));
            Assert.That(Battle.SealHeart.transform.Find("Sanctuary Stairs").position.x, Is.GreaterThan(end.X));
            for (var distance = .05f; distance < path.TotalLength - .05f; distance += .05f)
            {
                var point = path.GetPosition(distance);
                Assert.That(IsOver(road, point.X, point.Y), Is.True, point.ToString());
                Assert.That(IsOver(grass, point.X, point.Y), Is.True, point.ToString());
            }

            var map = sim.Grid.Map;
            var cells = (from x in Enumerable.Range(map.Origin.X, map.Width)
                         from y in Enumerable.Range(map.Origin.Y, map.Height)
                         let cell = new GridCoordinate(x, y)
                         where sim.Grid.GetState(cell) == GridCellState.Available
                         select cell).ToArray();
            Assert.That(cells.Count(cell => cell.X < 0), Is.EqualTo(6));
            Assert.That(cells.Count(cell => cell.X >= 2), Is.EqualTo(8));
            var framing = camera.GetComponent<BattleCameraFraming>();
            try
            {
                foreach (var aspect in new[] { 20f / 9, 16f / 10 })
                {
                    camera.aspect = aspect;
                    framing.ApplyForAspect(aspect);
                    foreach (var cell in cells)
                    {
                        var center = map.GetCellCenter(cell);
                        Assert.That(IsOver(grass, center.X, center.Y), Is.True, cell.ToString());
                        Assert.That(IsOver(road, center.X, center.Y), Is.False, cell.ToString());
                        var viewport = camera.WorldToViewportPoint(new Vector3(center.X, BuildCellOverlay.MarkY, center.Y));
                        Assert.That(viewport.x, Is.InRange(.05f, .95f));
                        Assert.That(viewport.y, Is.InRange(.12f, .9f));
                    }
                }
            }
            finally
            {
                camera.ResetAspect();
                framing.ApplyForAspect(camera.aspect);
                Object.Destroy(road);
                Object.Destroy(grass);
            }
            var topRim = plateau.GetComponent<MeshFilter>().sharedMesh.vertices.Skip(1).ToArray();
            var cliffRim = cliff.GetComponent<MeshFilter>().sharedMesh.vertices.Take(topRim.Length);
            Assert.That(cliffRim, Is.EqualTo(topRim));
            yield return Capture("battle-gate-joint", new Vector3(start.X, roadHeight, start.Y), 400, 290);
            yield return Capture("battle-grass-edge", new Vector3(1f, -.3f, -3.9f), 400, 250);
        }

        [UnityTest]
        public IEnumerator MistTerracesRestart_WriteWaveTwo()
        {
            var profile = Environment.GetEnvironmentVariable(RestartRoot);
            UseProfile(string.IsNullOrEmpty(profile) ? _temporaryRoot : profile);
            yield return OpenFromSavedGardenVictory();
            Choose("gale");
            foreach (var build in Intercept.Where(p => p.Wave == 1)) Build(build.Tower, build.X, build.Y);
            Assert.That(Battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            for (var tick = 0; tick < 1800 && Battle.Simulation.State.Phase == BattlePhase.Combat; tick++)
                Battle.AdvanceFrame(StepSeconds);
            Assert.That(Battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            Assert.That(Checkpoint.state.waveIndex, Is.EqualTo(1));
            Assert.That(Checkpoint.state.towers.Length, Is.EqualTo(3));
            TestContext.WriteLine($"MT Write checkpoint {Checkpoint.scenarioContentId}, wave={Checkpoint.state.waveIndex + 1}, gold={Checkpoint.state.gold}");
        }

        [UnityTest]
        public IEnumerator MistTerracesRestart_ContinueReadsTheExactCheckpoint()
        {
            var profile = Environment.GetEnvironmentVariable(RestartRoot);
            if (string.IsNullOrEmpty(profile)) yield return MistTerracesRestart_WriteWaveTwo();
            else UseProfile(profile);
            var saved = Checkpoint;
            var bytes = File.ReadAllBytes(_store.PrimaryPath);
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            for (var frame = 0; frame < 60 && SceneManager.GetActiveScene().name != "MainMenu"; frame++)
                yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.ContinueButton.interactable, Is.True, menu.StatusText.text);
            Assert.That(menu.StatusText.text, Does.Contain("Mist Terraces"));
            Assert.That(CampaignMenuTestUi.View.Node(4).IsLocked, Is.False);
            menu.ContinueButton.onClick.Invoke();
            yield return WaitForBattle();
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(bytes));
            var sim = Battle.Simulation;
            Assert.That(saved.scenarioContentId, Is.EqualTo(ContentId));
            Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(sim.State.WaveIndex, Is.EqualTo(saved.state.waveIndex).And.EqualTo(1));
            Assert.That(sim.State.Gold, Is.EqualTo(saved.state.gold));
            Assert.That(sim.State.BaseHealth, Is.EqualTo(saved.state.baseHealth));
            Assert.That(sim.ExportCheckpoint().towers.Select(t => (t.x, t.y, t.towerTypeId, t.level)),
                Is.EqualTo(saved.state.towers.Select(t => (t.x, t.y, t.towerTypeId, t.level))));
            Assert.That(Battle.SpawnPortal.transform.parent.name, Does.StartWith("P_Environment_MistTerraces"));
            TestContext.WriteLine($"MT Resume {saved.scenarioContentId}, wave={sim.State.WaveIndex + 1}, gold={sim.State.Gold}");
        }

        private void SaveReplayCheckpoint(string strategy)
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_MIST_TERRACES_CAPTURE_DIR");
            if (string.IsNullOrEmpty(output)) return;
            Directory.CreateDirectory(output);
            File.Copy(_store.PrimaryPath, Path.Combine(output, strategy + "-wave-six.json"), overwrite: true);
        }

        private void CompareWithGateConcentration()
        {
            var checkpoint = Checkpoint;
            var config = Resources.FindObjectsOfTypeAll<BattleScenarioConfig>().Single(c => c.ScenarioContentId == ContentId);
            var control = config.CreateSimulationForCheckpoint(checkpoint);
            control.RestoreCheckpoint(checkpoint.state);
            foreach (var tower in control.State.Towers.Where(t => t.Coordinate.X >= 2).ToArray())
                Assert.That(control.SellTower(tower.Id).Success, Is.True);
            foreach (var tower in control.State.Towers.Select(t => t.Id).ToArray())
                control.UpgradeTower(tower);
            Assert.That(control.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            for (var tick = 0; tick < 1800 && control.State.Phase == BattlePhase.Combat; tick++) control.Step();
            var health = control.State.BaseHealth;
            var kills = control.State.Kills - checkpoint.state.kills;
            TestContext.WriteLine($"MT gate control wave=6 {control.State.Phase} heart={health} kills={kills} gold={control.State.Gold}");
            Assert.That(health, Is.LessThan(checkpoint.state.baseHealth));
        }

        private static IEnumerator CheckIntroduction()
        {
            yield return null;
            var battle = Battle;
            var banner = battle.OpeningFoxBanner;
            Assert.That(banner.IsVisible, Is.True,
                $"phase={battle.Simulation.State.Phase}, wave={battle.Simulation.State.WaveIndex + 1}, " +
                $"hint={battle.ShowsFlyerIntroduction(battle.Simulation.State.WaveIndex)}, owner={battle.ActiveModalOwner}, " +
                $"paused={battle.IsPaused}, message={banner.Message}");
            Assert.That(banner.Message, Does.StartWith("Flyers"));
            yield return Capture("battle-flyer-hint-en");
            UiStrings.SetLanguage(UiLanguage.Russian);
            banner.Refresh();
            Assert.That(banner.Message, Does.StartWith("Летуны"));
            yield return Capture("battle-flyer-hint-ru");
            UiStrings.SetLanguage(UiLanguage.English);
        }

        private static IEnumerator CaptureContextualBuildCells()
        {
            var placement = Battle.GetComponent<BattlePlacementController>();
            var overlay = Object.FindFirstObjectByType<BuildCellOverlay>(FindObjectsInactive.Include);
            var renderer = overlay.GetComponent<MeshRenderer>();
            Assert.That(overlay.gameObject.activeInHierarchy, Is.False);
            Assert.That(placement.TrySelectCell(new GridCoordinate(4, 0)), Is.True);
            Assert.That(overlay.gameObject.activeInHierarchy && renderer.enabled, Is.True);
            Assert.That(overlay.AvailableMarkCount, Is.EqualTo(10));
            yield return Capture("battle-contextual-cells");
            placement.ClearSelection();
            Assert.That(overlay.gameObject.activeInHierarchy, Is.False);
        }

        private IEnumerator OpenFromSavedGardenVictory()
        {
            Directory.CreateDirectory(_store.RootDirectory);
            File.WriteAllText(Path.Combine(_store.RootDirectory, "campaign-stars-v1-" +
                WaveCheckpointCompatibility.WindGardenContentId), "3");
            File.WriteAllText(Path.Combine(_store.RootDirectory, "campaign-stars-v1-" +
                WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId), "3");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Assert.That(Progress.GetRewardProgress(), Is.EqualTo((6, true)));
            CampaignMenuTestUi.Start(4);
            yield return WaitForBattle();
            AssertFresh();
        }

        private void UseProfile(string path)
        {
            _store = new WaveCheckpointStore(path);
            MainMenuController.CheckpointStoreFactory = () => _store;
        }

        private void AssertFresh()
        {
            Assert.That(Checkpoint.scenarioContentId, Is.EqualTo(ContentId));
            var state = Battle.Simulation.State;
            Assert.That(state.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(state.WaveIndex, Is.Zero);
            Assert.That(state.WaveCount, Is.EqualTo(6));
            Assert.That(state.Towers, Is.Empty);
        }

        private static IEnumerator WaitForBattle()
        {
            yield return null;
            yield return null;
            Assert.That(Battle, Is.Not.Null);
        }

        private static bool IsOver(MeshCollider surface, float x, float z) =>
            surface.Raycast(new Ray(new Vector3(x, 1, z), Vector3.down), out _, 2f);

        private static void Build(string tower, int x, int y)
        {
            var result = Battle.PlaceTower(new TowerDefinitionId(tower), new GridCoordinate(x, y));
            Assert.That(result.Success, Is.True, $"{tower} ({x},{y}): {result.FailureReason}, gold={Battle.Simulation.State.Gold}");
        }

        private static void Choose(string element)
        {
            var pending = Battle.Simulation.State.ElementProgression.PendingChoiceId;
            Assert.That(Battle.ChooseElement(new ChooseElementCommand(pending, element)).Success, Is.True);
        }

        private static Button FindButton(string name) =>
            Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(b => b.name == name);

        private static IEnumerator Capture(string name, Vector3? crop = null, int width = 0, int height = 0) =>
            CampaignMenuTestUi.Capture(Environment.GetEnvironmentVariable("VEILWARD_MIST_TERRACES_CAPTURE_DIR"), name, crop, width, height);
    }
}
