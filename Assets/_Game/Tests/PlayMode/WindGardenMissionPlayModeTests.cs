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
    public sealed class WindGardenMissionPlayModeTests : HistoricalCampaignFixture
    {
        private const string ContentId = WaveCheckpointCompatibility.WindGardenContentId;
        private const float StepSeconds = 1f / SimulationTiming.TicksPerSecond;
        private static readonly (int Wave, string Tower, int X, int Y)[] Straight =
        {
            (1, "flame", -3, 0), (1, "flame", -1, 0), (2, "flame", -5, -2), (3, "flame", -1, -2),
            (4, "stone", 1, -2), (4, "stone", 2, 0), (5, "flame", -3, -2),
            (6, "stone", 3, 0), (6, "flame", -5, 0)
        };
        private static readonly (int Wave, string Tower, int X, int Y)[] Bend =
        {
            (1, "flame", 4, 0), (1, "flame", 4, 1), (2, "flame", 3, 1), (3, "flame", 2, 0),
            (4, "tide", 3, 0), (4, "steam", 3, 3), (5, "steam", 5, 3),
            (6, "steam", 0, 1)
        };

        private WaveCheckpointStore _store;
        private string _temporaryRoot;
        private float _timeScale;
        private static BattleSceneController Battle => Object.FindFirstObjectByType<BattleSceneController>();
        private CampaignProgressStore Progress => new CampaignProgressStore(_store.RootDirectory);
        private WaveCheckpointEnvelope Checkpoint => WaveCheckpointJson.Deserialize(File.ReadAllText(_store.PrimaryPath));

        [SetUp]
        public void SetUp()
        {
            _timeScale = Time.timeScale;
            Time.timeScale = 0f;
            _temporaryRoot = Path.Combine(Path.GetTempPath(), "veilward-wind-garden-" + Guid.NewGuid());
            UseProfile(_temporaryRoot);
            BattleSessionContext.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            BattleSessionContext.Clear();
            MainMenuController.CheckpointStoreFactory = null;
            Time.timeScale = _timeScale;
            if (Directory.Exists(_temporaryRoot)) Directory.Delete(_temporaryRoot, true);
        }

        [UnityTest]
        public IEnumerator TwoDeployments_WinSixWavesAndRecordStars([Values("straight", "bend")] string route)
        {
            yield return OpenFromOldProfile();
            Choose("flame");
            var straight = route == "straight";
            var placements = straight ? Straight : Bend;
            var battle = Battle;
            var sim = battle.Simulation;
            battle.OpeningFoxBanner.Dismiss();
            Assert.That(sim.State.Gold, Is.EqualTo(245));
            if (!straight) yield return Capture("battle-preparation");

            for (var wave = 1; wave <= 6; wave++)
            {
                var before = sim.State.Gold;
                foreach (var build in placements.Where(p => p.Wave == wave))
                    Build(build.Tower, build.X, build.Y);
                if (straight && wave is 1 or 6)
                {
                    var x = wave == 1 ? -3 : -5;
                    var y = wave == 1 ? 0 : -2;
                    var tower = sim.State.Towers.Single(t => t.Coordinate == new GridCoordinate(x, y));
                    var previousRange = tower.Definition.Range;
                    var result = battle.UpgradeTower(tower.Id);
                    Assert.That(result.Success, Is.True, $"{route} {wave} upgrade: {result.FailureReason}");
                    Assert.That(tower.Definition.Range, Is.GreaterThan(previousRange));
                }

                if (!straight && wave == 1)
                {
                    var placement = battle.GetComponent<BattlePlacementController>();
                    var cell = new GridCoordinate(3, 0);
                    Assert.That(placement.TrySelectCell(cell), Is.True);
                    var overlay = Object.FindFirstObjectByType<BuildCellOverlay>();
                    Assert.That(overlay, Is.Not.Null);
                    Assert.That(overlay.GetComponent<MeshRenderer>().enabled, Is.True);
                    Assert.That(overlay.AvailableMarkCount, Is.EqualTo(12));
                    yield return Capture("battle-building");
                    placement.ClearSelection();
                }

                if (straight && wave == 6) ReportFinalWaveWithoutSeal();
                var gold = sim.State.Gold;
                var kills = sim.State.Kills;
                var health = sim.State.BaseHealth;
                var tick = sim.State.Tick;
                var peak = 0;
                var mixedPeak = 0;
                var sawSlow = false;
                var sawGroupDamage = false;
                var sealTick = 0;
                Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                battle.FreezePresentationClock();
                for (var frame = 1; frame <= 1800 && sim.State.Phase == BattlePhase.Combat; frame++)
                {
                    battle.AdvanceFrame(StepSeconds);
                    var enemies = sim.State.Enemies;
                    peak = Math.Max(peak, enemies.Count);
                    if (enemies.Any(e => e.Definition.Armor > 0) && enemies.Any(e => e.Definition.Armor == 0))
                        mixedPeak = Math.Max(mixedPeak, enemies.Count);
                    sawSlow |= enemies.Any(e => e.Wet != null);
                    sawGroupDamage |= enemies.Any(e => battle.Presentation.GetMemory(e.Id)?.Steam is
                        { HitCount: > 1, AppliedHpLoss: > 0 });
                    if (straight && wave >= 4 && frame >= 260 && sealTick == 0 &&
                        sim.AbilityState.CooldownRemainingTicks == 0)
                    {
                        var armored = enemies.Where(e => e.Definition.Armor > 0 && e.DistanceAlongPath <= 11f)
                            .OrderByDescending(e => e.DistanceAlongPath).FirstOrDefault();
                        if (armored != null)
                        {
                            var ability = battle.GetComponent<AbilityController>();
                            Assert.That(ability.BeginPreview() &&
                                ability.SelectTarget(sim.Path.GetPosition(armored.DistanceAlongPath)) && ability.ConfirmPreview(), Is.True);
                            ability.DispatchIntent();
                            Assert.That(ability.LastCast?.Succeeded, Is.True);
                            sealTick = frame;
                        }
                    }
                    if (!straight && wave == 1 && frame == 22)
                        yield return Capture("battle-gate", new Vector3(-5.65f, .25f, -.80f), 330, 220);
                    if (!straight && wave == 5 && frame == 245)
                        yield return Capture("battle-dense-wave");
                }

                var waveKills = sim.State.Kills - kills;
                TestContext.WriteLine($"WG {route} wave={wave} {sim.State.Phase} towers={sim.State.Towers.Count} ticks={sim.State.Tick - tick} " +
                    $"spent={before - gold} earned={sim.State.Gold - gold} gold={sim.State.Gold} kills={waveKills} " +
                    $"leaks={sim.Waves[wave - 1].Count - waveKills} damage={health - sim.State.BaseHealth} " +
                    $"heart={sim.State.BaseHealth} peak={peak} mixedPeak={mixedPeak} sealTick={sealTick}");
                Assert.That(sim.State.Phase, Is.EqualTo(wave == 6 ? BattlePhase.Victory : BattlePhase.WaveComplete), $"{route} wave {wave}");
                if (wave >= 4) Assert.That(mixedPeak, Is.Positive);
                if (!straight && wave >= 4)
                {
                    Assert.That(sawSlow, Is.True);
                    Assert.That(sawGroupDamage, Is.True, $"Steam must hit a group in wave {wave}.");
                }
                if (wave == 3) Choose(straight ? "stone" : "tide");
                if (wave != 6) Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }

            yield return null;
            Assert.That(sim.State.BaseHealth, Is.EqualTo(straight ? 13 : 10));
            Assert.That(sim.VictoryStars, Is.EqualTo(2));
            Assert.That(Progress.GetBestStars(ContentId), Is.EqualTo(sim.VictoryStars));
            Assert.That(Progress.GetRewardProgress(), Is.EqualTo((6 + sim.VictoryStars, true)));
            yield return Capture($"battle-{route}-victory");
            FindButton("Retry Battle Button").onClick.Invoke();
            yield return WaitForBattle();
            AssertFresh();
        }

        [UnityTest]
        public IEnumerator GardenVictory_OpensMistTerracesFromResult()
        {
            yield return OpenFromOldProfile();
            Choose("flame");
            Battle.OpeningFoxBanner.Dismiss();
            var sim = Battle.Simulation;
            for (var wave = 1; wave <= 6; wave++)
            {
                foreach (var build in Bend.Where(p => p.Wave == wave)) Build(build.Tower, build.X, build.Y);
                Assert.That(Battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                for (var tick = 0; tick < 1800 && sim.State.Phase == BattlePhase.Combat; tick++)
                    Battle.AdvanceFrame(StepSeconds);
                if (wave == 3) Choose("tide");
                if (wave != 6) Assert.That(Battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
            Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.Victory));
            yield return null;
            var next = FindButton("Next Mission Button");
            Assert.That(next.isActiveAndEnabled && next.interactable, Is.True);
            var victory = Checkpoint;
            Assert.That(victory.state.phase, Is.EqualTo(BattlePhase.Victory));
            next.onClick.Invoke();
            yield return WaitForBattle();
            Assert.That(Checkpoint.scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.MistTerracesContentId));
            Assert.That(Checkpoint.state.waveIndex, Is.Zero);
            Assert.That(Progress.GetBestStars(ContentId), Is.EqualTo(2));

            // Профиль, в котором победа сохранилась только в резервном боевом слоте.
            var record = Path.Combine(_store.RootDirectory, "campaign-stars-v1-" + ContentId);
            File.Delete(record);
            File.WriteAllText(_store.BackupPath, WaveCheckpointJson.Serialize(victory));
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Assert.That(CampaignMenuTestUi.View.Node(4).IsLocked, Is.False);
            Assert.That(Progress.GetBestStars(ContentId), Is.EqualTo(2));
            Assert.That(Object.FindFirstObjectByType<MainMenuController>().ContinueButton.interactable, Is.True);
            Assert.That(Checkpoint.scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.MistTerracesContentId));
        }

        [UnityTest]
        public IEnumerator RouteAndGardenSurfaceAgreeWithGameplay()
        {
            yield return OpenFromOldProfile();
            Choose("flame");
            var battle = Battle;
            battle.OpeningFoxBanner.Dismiss();
            var environment = battle.SpawnPortal.transform.parent;
            var route = environment.Find("Route");
            var plateau = environment.Find("Garden Island");
            var road = route.gameObject.AddComponent<MeshCollider>();
            var grass = plateau.gameObject.AddComponent<MeshCollider>();
            var roadHeight = route.TransformPoint(road.sharedMesh.bounds.center).y;
            var path = battle.Simulation.Path;
            var camera = Camera.main;
            var start = path.GetPosition(0f);
            var roadStart = camera.WorldToScreenPoint(new Vector3(start.X, roadHeight, start.Y));
            var portal = camera.WorldToScreenPoint(battle.SpawnPortal.BillboardTransform.position);
            Assert.That(Vector2.Distance(roadStart, portal), Is.LessThan(.5f));
            var end = path.GetPosition(path.TotalLength);
            Assert.That(battle.SealHeart.transform.position, Is.EqualTo(new Vector3(end.X, 0f, end.Y)));
            var stairs = battle.SealHeart.transform.Find("Sanctuary Stairs");
            Assert.That(stairs.position.x, Is.GreaterThan(end.X));
            foreach (var point in Enumerable.Range(1, (int)(path.TotalLength * 20f) - 1).Select(i => path.GetPosition(i / 20f)))
                Assert.That(road.Raycast(new Ray(new Vector3(point.X, .5f, point.Y), Vector3.down), out _, 1f), Is.True, point.ToString());
            var grid = battle.Simulation.Grid;
            var map = grid.Map;
            var cells = from x in Enumerable.Range(map.Origin.X, map.Width)
                        from y in Enumerable.Range(map.Origin.Y, map.Height)
                        let cell = new GridCoordinate(x, y)
                        where grid.GetState(cell) == GridCellState.Available
                        select cell;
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
                        var mark = new Vector3(center.X, BuildCellOverlay.MarkY, center.Y);
                        // Рельеф теперь рисованный. Проверяем пересечение лучом камеры за меткой.
                        var ray = camera.ScreenPointToRay(camera.WorldToScreenPoint(mark));
                        Assert.That(grass.Raycast(ray, out var hit, camera.farClipPlane), Is.True, cell.ToString());
                        Assert.That(Vector3.Dot(hit.point - mark, camera.transform.forward), Is.GreaterThan(0));
                        Assert.That(road.Raycast(new Ray(mark + Vector3.up, Vector3.down), out _, 2f), Is.False, cell.ToString());
                        var viewport = camera.WorldToViewportPoint(mark);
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
            Assert.That(plateau.GetComponent<Renderer>().sharedMaterial.mainTexture.name, Is.EqualTo("GardenDayLand"));
            Assert.That(plateau.GetComponent<Renderer>().sharedMaterial.renderQueue,
                Is.LessThan(route.GetComponent<Renderer>().sharedMaterial.renderQueue));
            yield return Capture("battle-road-joint", new Vector3(4.6f, roadHeight, -.45f), 390, 290);
            yield return Capture("battle-grass-edge", new Vector3(0f, -.3f, -3.8f), 380, 250);
        }

        [UnityTest]
        public IEnumerator WindGardenRestart_WriteWaveTwoWithTower()
        {
            UseProfile(Environment.GetEnvironmentVariable("VEILWARD_WIND_GARDEN_RESTART_ROOT") ?? _temporaryRoot);
            yield return OpenFromOldProfile();
            Choose("flame");
            Build("flame", -3, 0);
            Build("flame", -1, 0);
            Assert.That(Battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            for (var tick = 0; tick < 1800 && Battle.Simulation.State.Phase == BattlePhase.Combat; tick++)
                Battle.AdvanceFrame(StepSeconds);
            Assert.That(Battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            Assert.That(Checkpoint.state.waveIndex, Is.EqualTo(1));
            Assert.That(Checkpoint.state.towers.Length, Is.EqualTo(2));
            TestContext.WriteLine($"WG Write checkpoint {Checkpoint.scenarioContentId}, wave={Checkpoint.state.waveIndex + 1}, gold={Checkpoint.state.gold}");
        }

        [UnityTest]
        public IEnumerator WindGardenRestart_ContinueReadsTheExactCheckpoint()
        {
            var profile = Environment.GetEnvironmentVariable("VEILWARD_WIND_GARDEN_RESTART_ROOT");
            if (string.IsNullOrEmpty(profile)) yield return WindGardenRestart_WriteWaveTwoWithTower();
            else UseProfile(profile);
            var saved = Checkpoint;
            var bytes = File.ReadAllBytes(_store.PrimaryPath);
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            for (var frame = 0; frame < 60 && SceneManager.GetActiveScene().name != "MainMenu"; frame++)
                yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.ContinueButton.interactable, Is.True, menu.StatusText.text);
            Assert.That(CampaignMenuTestUi.View.Node(3).IsLocked, Is.False);
            Assert.That(CampaignMenuTestUi.View.IllustrationButton.interactable, Is.True);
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
            Assert.That(Battle.SpawnPortal.transform.parent.name, Does.StartWith("P_Environment_WindGarden"));
            TestContext.WriteLine($"WG Resume {saved.scenarioContentId}, wave={sim.State.WaveIndex + 1}, gold={sim.State.Gold}");
        }

        private void ReportFinalWaveWithoutSeal()
        {
            var checkpoint = Checkpoint;
            var config = Resources.FindObjectsOfTypeAll<BattleScenarioConfig>().Single(c => c.ScenarioContentId == ContentId);
            var control = config.CreateSimulationForCheckpoint(checkpoint);
            control.RestoreCheckpoint(checkpoint.state);
            var startTick = control.State.Tick;
            Assert.That(control.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            for (var tick = 0; tick < 1800 && control.State.Phase == BattlePhase.Combat; tick++) control.Step();
            Assert.That(control.State.Phase is BattlePhase.Victory or BattlePhase.Defeat, Is.True);
            TestContext.WriteLine($"WG straight control=6 no seal {control.State.Phase} heart={control.State.BaseHealth} " +
                $"kills={control.State.Kills - checkpoint.state.kills} ticks={control.State.Tick - startTick}");
        }

        private void UseProfile(string path)
        {
            _store = new WaveCheckpointStore(path);
            MainMenuController.CheckpointStoreFactory = () => _store;
        }

        private IEnumerator OpenFromOldProfile()
        {
            Directory.CreateDirectory(_store.RootDirectory);
            File.WriteAllText(Path.Combine(_store.RootDirectory, "campaign-stars-v1-observatory-v2"), "3");
            File.WriteAllText(Path.Combine(_store.RootDirectory, "campaign-stars-v1-eight-wave-ability-boss-v4"), "3");
            File.WriteAllText(Path.Combine(_store.RootDirectory, "campaign-reward-lantern-shrine-v1"), "lantern-shrine");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Assert.That(Progress.GetBestStars(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId), Is.Zero);
            Assert.That(Progress.GetRewardProgress(), Is.EqualTo((6, true)));
            Assert.That(CampaignMenuTestUi.View.Node(3).IsLocked, Is.False);
            CampaignMenuTestUi.Start(3);
            yield return WaitForBattle();
            AssertFresh();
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

        private static IEnumerator Capture(string name, Vector3? cropTarget = null, int width = 0, int height = 0) =>
            CampaignMenuTestUi.Capture(Environment.GetEnvironmentVariable("VEILWARD_WIND_GARDEN_CAPTURE_DIR"),
                name, cropTarget, width, height);
    }
}
