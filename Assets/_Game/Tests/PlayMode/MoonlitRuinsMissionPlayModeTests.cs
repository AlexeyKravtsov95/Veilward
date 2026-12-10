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
    public sealed class MoonlitRuinsMissionPlayModeTests
    {
        private const string ContentId = WaveCheckpointCompatibility.MoonlitRuinsContentId;
        private const string RestartRoot = "VEILWARD_MOONLIT_RESTART_ROOT";
        private const float StepSeconds = 1f / SimulationTiming.TicksPerSecond;

        private static readonly (int Wave, string Tower, int X, int Y)[] LongFire =
        {
            (1, "gale", -5, 0), (1, "gale", -4, 0), (1, "gale", -2, 0),
            (2, "gale", -2, 1), (3, "gale", 0, 1),
            (4, "stone", -1, 1), (4, "stone", 2, -1),
            (5, "stone", 0, 0), (5, "gale", 4, 0),
            (6, "stone", 3, -1), (6, "gale", 4, 2)
        };

        private static readonly (int Wave, string Tower, int X, int Y)[] HeartDefense =
        {
            (1, "flame", -4, 0), (1, "flame", -2, 0), (1, "flame", 0, 0), (1, "flame", 4, 0),
            (2, "flame", -1, 1), (3, "flame", 4, -1),
            (4, "tide", -2, 1), (4, "steam", 4, 2),
            (5, "steam", 3, -1), (6, "steam", 6, 0), (6, "tide", 2, 0)
        };

        private string _temporaryRoot;
        private WaveCheckpointStore _store;
        private float _timeScale;
        private UiLanguage _language;
        private static BattleSceneController Battle => Object.FindFirstObjectByType<BattleSceneController>();
        private WaveCheckpointEnvelope Checkpoint => WaveCheckpointJson.Deserialize(File.ReadAllText(_store.PrimaryPath));
        private static string CaptureDirectory => Environment.GetEnvironmentVariable("VEILWARD_MOONLIT_CAPTURE_DIR");

        [SetUp]
        public void SetUp()
        {
            _language = UiStrings.Language;
            UiStrings.SetLanguage(UiLanguage.English);
            _timeScale = Time.timeScale;
            Time.timeScale = 0f;
            _temporaryRoot = Path.Combine(Path.GetTempPath(), "veilward-moonlit-" + Guid.NewGuid());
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
        public IEnumerator SixWaves_TwoDeploymentsWithoutSeal([Values("long-fire", "heart-defense")] string strategy)
        {
            yield return OpenFromSavedVictory();
            var longFire = strategy == "long-fire";
            var expectedGold = longFire ? new[] { 146, 190, 252, 241, 267, 226 } :
                new[] { 106, 160, 232, 231, 317, 276 };
            var battle = Battle;
            var simulation = battle.Simulation;
            battle.FreezePresentationClock();
            Choose(longFire ? "gale" : "flame");
            battle.OpeningFoxBanner.Dismiss();
            AssertFinalSchedule(simulation);

            for (var wave = 1; wave <= 6; wave++)
            {
                Deploy(wave, longFire ? LongFire : HeartDefense);
                if (wave == 1 && longFire)
                {
                    yield return Capture("battle-preparation");
                    var placement = battle.GetComponent<BattlePlacementController>();
                    Assert.That(placement.TrySelectCell(new GridCoordinate(4, 0)), Is.True);
                    yield return Capture("battle-heart-build-cells");
                    placement.ClearSelection();
                }
                if (wave == 6)
                {
                    if (!string.IsNullOrEmpty(CaptureDirectory))
                    {
                        Directory.CreateDirectory(CaptureDirectory);
                        File.Copy(_store.PrimaryPath, Path.Combine(CaptureDirectory, strategy + "-wave-six.json"), true);
                    }
                    if (longFire)
                    {
                        yield return VerifyAndCaptureNotice();
                        yield return VerifyBossLeakAndOvertake();
                        battle = Battle;
                        simulation = battle.Simulation;
                        battle.FreezePresentationClock();
                    }
                }

                CompleteWave(battle, strategy, expectVictory: wave == 6);
                Assert.That(simulation.State.Gold, Is.EqualTo(expectedGold[wave - 1]), $"wave {wave} gold");
                Assert.That(simulation.State.BaseHealth, Is.EqualTo(16), $"wave {wave} Heart");
                if (wave == 3) Choose(longFire ? "stone" : "tide");
                if (wave != 6) Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }

            Assert.That(simulation.AbilityState.NextCastSequence, Is.EqualTo(1));
            Assert.That(simulation.VictoryStars, Is.EqualTo(3));
            Assert.That(new CampaignProgressStore(_store.RootDirectory).GetBestStars(ContentId), Is.EqualTo(3));
            yield return Capture("battle-" + strategy + "-victory");
            yield return null;
            var next = FindButton("Next Mission Button");
            Assert.That(next.isActiveAndEnabled && next.interactable, Is.True);
            Assert.That(Checkpoint.state.phase, Is.EqualTo(BattlePhase.Victory));
            if (longFire)
            {
                next.onClick.Invoke();
                yield return WaitForBattle();
                Assert.That(Checkpoint.scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.StormPassContentId));
                Assert.That(Battle.Simulation.State.WaveIndex, Is.Zero);
                Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            }
            else
            {
                var oldVictory = File.ReadAllBytes(_store.PrimaryPath);
                var retry = FindButton("Retry Battle Button");
                Assert.That(retry.isActiveAndEnabled && retry.interactable, Is.True);
                retry.onClick.Invoke();
                yield return WaitForBattle();
                AssertFresh();

                File.Delete(Path.Combine(_store.RootDirectory, "campaign-stars-v1-" + ContentId));
                File.WriteAllBytes(_store.BackupPath, oldVictory);
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return null;
                CampaignMenuTestUi.Open();
                var map = CampaignMenuTestUi.View;
                map.NextPageButton.onClick.Invoke();
                Assert.That(map.Node(6).IsLocked, Is.False);
                Assert.That(new CampaignProgressStore(_store.RootDirectory).GetBestStars(ContentId), Is.EqualTo(3));
                map.Node(6).Button.onClick.Invoke();
                map.StartButton.onClick.Invoke();
                yield return WaitForBattle();
                Assert.That(Checkpoint.scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.StormPassContentId));
                Assert.That(Battle.Simulation.State.WaveIndex, Is.Zero);
            }
        }

        [UnityTest]
        public IEnumerator Restart_WritePreparationBeforeFinal()
        {
            var profile = Environment.GetEnvironmentVariable(RestartRoot);
            if (!string.IsNullOrEmpty(profile)) UseProfile(profile);
            yield return OpenFromSavedVictory();
            Choose("gale");
            var battle = Battle;
            battle.OpeningFoxBanner.Dismiss();
            for (var wave = 1; wave < 6; wave++)
            {
                Deploy(wave, LongFire);
                CompleteWave(battle, "checkpoint", expectVictory: false);
                if (wave == 3) Choose("stone");
                Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
            Deploy(6, LongFire);
            var saved = Checkpoint;
            Assert.That(saved.scenarioContentId, Is.EqualTo(ContentId));
            Assert.That(saved.state.waveIndex, Is.EqualTo(5));
            Assert.That(saved.state.phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(saved.state.towers.Length, Is.EqualTo(LongFire.Length));
            TestContext.WriteLine($"MR write {saved.scenarioContentId}, wave={saved.state.waveIndex + 1}, gold={saved.state.gold}");
        }

        [UnityTest]
        public IEnumerator Restart_ContinuesExactPreparationAndFinishes()
        {
            var profile = Environment.GetEnvironmentVariable(RestartRoot);
            if (string.IsNullOrEmpty(profile)) yield return Restart_WritePreparationBeforeFinal();
            else UseProfile(profile);
            var saved = Checkpoint;
            Assert.That(saved.scenarioContentId, Is.EqualTo(ContentId));
            Assert.That(saved.state.waveIndex, Is.EqualTo(5));
            var bytes = File.ReadAllBytes(_store.PrimaryPath);
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            for (var frame = 0; frame < 60 && SceneManager.GetActiveScene().name != "MainMenu"; frame++)
                yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.ContinueButton.interactable, Is.True, menu.StatusText.text);
            Assert.That(menu.StatusText.text, Does.Contain("Moonlit Ruins"));
            menu.ContinueButton.onClick.Invoke();
            yield return WaitForBattle();
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(bytes));
            var sim = Battle.Simulation;
            Assert.That(JsonUtility.ToJson(sim.ExportCheckpoint()), Is.EqualTo(JsonUtility.ToJson(saved.state)));
            Assert.That(Battle.SpawnPortal.transform.parent.name, Does.StartWith("P_Environment_MoonlitRuins"));
            CompleteWave(Battle, "resumed", expectVictory: true);
            Assert.That(sim.VictoryStars, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator RouteAndBuildCellsAlignWithEnvironment()
        {
            yield return OpenFromSavedVictory();
            Choose("gale");
            Battle.OpeningFoxBanner.Dismiss();
            var battle = Battle;
            var environment = battle.SpawnPortal.transform.parent;
            var road = environment.Find("Route").gameObject.AddComponent<MeshCollider>();
            var plateauObject = environment.Find("Ruined Sanctuary Island/Plateau").gameObject;
            Assert.That(plateauObject.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_BaseMap").name,
                Is.EqualTo("BridgeIslandGrass"), "The plateau must use the texture without Sanctuary's baked road.");
            var plateau = plateauObject.AddComponent<MeshCollider>();
            var path = battle.Simulation.Path;
            for (var distance = .05f; distance < path.TotalLength - .05f; distance += .05f)
            {
                var point = path.GetPosition(distance);
                Assert.That(IsOver(road, point.X, point.Y), Is.True, $"road {point}");
                Assert.That(IsOver(plateau, point.X, point.Y), Is.True, $"plateau {point}");
            }

            var start = path.GetPosition(0f);
            var end = path.GetPosition(path.TotalLength);
            var gate = battle.SpawnPortal.BillboardTransform.position;
            Assert.That(new Vector2(gate.x, gate.z), Is.EqualTo(new Vector2(start.X, start.Y)));
            var heart = battle.SealHeart.transform;
            Assert.That(heart.position, Is.EqualTo(new Vector3(end.X, 0f, end.Y)));
            Assert.That(heart.Find("Sanctuary Stairs").position.x, Is.GreaterThan(end.X));
            var map = battle.Simulation.Grid.Map;
            var cellCount = 0;
            for (var x = map.Origin.X; x < map.Origin.X + map.Width; x++)
                for (var y = map.Origin.Y; y < map.Origin.Y + map.Height; y++)
                {
                    var cell = new GridCoordinate(x, y);
                    if (battle.Simulation.Grid.GetState(cell) != GridCellState.Available) continue;
                    cellCount++;
                    var center = map.GetCellCenter(cell);
                    Assert.That(IsOver(plateau, center.X, center.Y), Is.True, cell.ToString());
                    Assert.That(IsOver(road, center.X, center.Y), Is.False, cell.ToString());
                }
            Assert.That(cellCount, Is.EqualTo(16));
            yield return Capture("battle-gate-joint", new Vector3(start.X + .25f, .22f, start.Y), 480, 330);
            yield return Capture("battle-heart-joint", new Vector3(end.X + .36f, .22f, end.Y), 480, 330);
        }

        private IEnumerator VerifyBossLeakAndOvertake()
        {
            var saved = Checkpoint;
            // Запускаем контроль из того же легального чекпойнта, но продаём оборону.
            var controlRoot = Path.Combine(_store.RootDirectory, "leak-control");
            Directory.CreateDirectory(controlRoot);
            var control = new WaveCheckpointStore(controlRoot);
            File.Copy(_store.PrimaryPath, control.PrimaryPath);
            BattleSessionContext.SetContinue(control, saved);
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return WaitForBattle();
            var battle = Battle;
            var sim = battle.Simulation;
            battle.FreezePresentationClock();
            foreach (var id in sim.State.Towers.Select(tower => tower.Id).ToArray())
                Assert.That(battle.SellTower(id).Success, Is.True);
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            var overtook = false;
            var healthBeforeStep = sim.State.BaseHealth;
            var boss = default(EnemyState);
            for (var frame = 1; frame <= 1800 && sim.State.Phase == BattlePhase.Combat; frame++)
            {
                healthBeforeStep = sim.State.BaseHealth;
                battle.AdvanceFrame(StepSeconds);
                if (frame == 24)
                {
                    boss = sim.State.Enemies.Single();
                    Assert.That(boss.Definition.Id.Value, Is.EqualTo(BossHudController.BossId));
                    yield return Capture("battle-warden-entrance");
                }
                if (overtook || boss == null || !sim.State.Enemies.Contains(boss)) continue;
                var flyer = sim.State.Enemies.FirstOrDefault(e => e.Definition.Id.Value == BattleScenarioConfig.FlyerId &&
                    e.DistanceAlongPath > boss.DistanceAlongPath + 2.1f);
                if (flyer == null) continue;
                overtook = true;
                Assert.That(battle.GetFlyingBody(flyer.Id).sprite.name, Does.StartWith("FlyerStride"));
                TestContext.WriteLine($"MR overtake tick={sim.WaveElapsedTicks} flyer={flyer.DistanceAlongPath:F2} boss={boss.DistanceAlongPath:F2}");
                yield return Capture("battle-flyer-overtake");
            }

            Assert.That(overtook, Is.True);
            Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.Defeat));
            Assert.That(sim.State.BaseHealth, Is.Zero);
            Assert.That(healthBeforeStep, Is.EqualTo(saved.state.baseHealth - 3));
            Assert.That(boss.IsAlive, Is.True);
            Assert.That(sim.State.Enemies.Contains(boss), Is.False);
            Assert.That(boss.DistanceAlongPath,
                Is.InRange(sim.Path.TotalLength - 2f * boss.Definition.Speed * StepSeconds, sim.Path.TotalLength));
            Assert.That(sim.State.Kills, Is.EqualTo(saved.state.kills));
            TestContext.WriteLine($"MR leak control Defeat heart={healthBeforeStep}→0 kills=0 tick={sim.State.Tick - saved.state.tick}");
            yield return ReloadFinalPreparation();
        }

        private IEnumerator ReloadFinalPreparation()
        {
            BattleSessionContext.SetContinue(_store, Checkpoint);
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return WaitForBattle();
        }

        private IEnumerator VerifyAndCaptureNotice()
        {
            var hud = Object.FindFirstObjectByType<BossHudController>();
            yield return null;
            Assert.That(hud.IsVisible && !hud.HealthVisible, Is.True);
            Assert.That(hud.Notice, Does.StartWith("Rift Warden incoming"));

            // Оба кадра показывают один чекпойнт без переходных эффектов предыдущей волны.
            yield return ReloadFinalPreparation();
            yield return Capture("battle-final-preparation-en");
            UiStrings.SetLanguage(UiLanguage.Russian);
            yield return ReloadFinalPreparation();
            hud = Object.FindFirstObjectByType<BossHudController>();
            Assert.That(hud.IsVisible && !hud.HealthVisible, Is.True);
            Assert.That(hud.Notice, Does.StartWith("Идёт Страж Разрыва"));
            yield return Capture("battle-final-preparation-ru");
            UiStrings.SetLanguage(UiLanguage.English);
        }

        private static void AssertFinalSchedule(BattleSimulation simulation)
        {
            var waves = simulation.Waves;
            Assert.That(waves.Count, Is.EqualTo(6));
            Assert.That(waves.Take(5).SelectMany(wave => wave.Schedule)
                .Any(spawn => spawn.Enemy.Id.Value == BossHudController.BossId), Is.False);
            var final = waves[5].Schedule;
            Assert.That(final.Select(spawn => spawn.Enemy.Id.Value), Is.EqualTo(new[]
                { BossHudController.BossId, BattleScenarioConfig.FlyerId, BattleScenarioConfig.FlyerId, BattleScenarioConfig.FlyerId }));
            Assert.That(final.Select(spawn => spawn.RelativeTick), Is.EqualTo(new long[] { 0, 150, 245, 340 }));
            var warden = final[0].Enemy;
            Assert.That((warden.MaxHealth, warden.Speed, warden.Armor, warden.LeakDamage, warden.Reward),
                Is.EqualTo((600, 1f, 5, 20, 50)));
        }

        private static void CompleteWave(BattleSceneController battle, string strategy, bool expectVictory)
        {
            var sim = battle.Simulation;
            var wave = sim.State.WaveIndex;
            var kills = sim.State.Kills;
            var tick = sim.State.Tick;
            var gold = sim.State.Gold;
            var health = sim.State.BaseHealth;
            var bossFellWithFlyers = false;
            var trackedBoss = default(EnemyState);

            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            for (var frame = 0; frame < 1800 && sim.State.Phase == BattlePhase.Combat; frame++)
            {
                var bossWasAlive = trackedBoss?.IsAlive == true;
                battle.AdvanceFrame(StepSeconds);
                if (!expectVictory) continue;
                trackedBoss ??= sim.State.Enemies.FirstOrDefault(e => e.Definition.Id.Value == BossHudController.BossId);
                if (!bossWasAlive || trackedBoss.IsAlive ||
                    !sim.State.Enemies.Any(e => e.IsAlive && e.Definition.Id.Value == BattleScenarioConfig.FlyerId)) continue;
                bossFellWithFlyers = true;
                Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.Combat));
                TestContext.WriteLine($"MR {strategy} boss dead with active flyer tick={sim.State.Tick - tick}");
            }

            var waveKills = sim.State.Kills - kills;
            TestContext.WriteLine($"MR {strategy} wave={wave + 1} {sim.State.Phase} towers={sim.State.Towers.Count} ticks={sim.State.Tick - tick} " +
                $"startGold={gold} gold={sim.State.Gold} kills={waveKills} leaks={sim.Waves[wave].Count - waveKills} " +
                $"damage={health - sim.State.BaseHealth} heart={sim.State.BaseHealth}");
            Assert.That(sim.State.Phase, Is.EqualTo(expectVictory ? BattlePhase.Victory : BattlePhase.WaveComplete));
            if (expectVictory)
            {
                Assert.That(trackedBoss, Is.Not.Null);
                Assert.That(trackedBoss.IsAlive, Is.False);
                if (strategy == "long-fire") Assert.That(bossFellWithFlyers, Is.True);
            }
        }

        private IEnumerator OpenFromSavedVictory()
        {
            Directory.CreateDirectory(_store.RootDirectory);
            File.WriteAllText(Path.Combine(_store.RootDirectory, "campaign-stars-v1-" +
                WaveCheckpointCompatibility.MistTerracesContentId), "3");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Start(5);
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

        private static void Deploy(int wave, (int Wave, string Tower, int X, int Y)[] script)
        {
            var battle = Battle;
            foreach (var build in script.Where(command => command.Wave == wave))
            {
                var result = battle.PlaceTower(new TowerDefinitionId(build.Tower), new GridCoordinate(build.X, build.Y));
                Assert.That(result.Success, Is.True,
                    $"{build.Tower} ({build.X},{build.Y}): {result.FailureReason}, gold={battle.Simulation.State.Gold}");
            }
        }

        private static void Choose(string element)
        {
            var pending = Battle.Simulation.State.ElementProgression.PendingChoiceId;
            Assert.That(Battle.ChooseElement(new ChooseElementCommand(pending, element)).Success, Is.True);
        }

        private static IEnumerator WaitForBattle()
        {
            yield return null;
            yield return null;
            Assert.That(Battle, Is.Not.Null);
        }

        private static bool IsOver(MeshCollider surface, float x, float z) =>
            surface.Raycast(new Ray(new Vector3(x, 1, z), Vector3.down), out _, 2f);

        private static Button FindButton(string name) =>
            Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(b => b.name == name);

        private static IEnumerator Capture(string name, Vector3? crop = null, int width = 0, int height = 0) =>
            CampaignMenuTestUi.Capture(CaptureDirectory, name, crop, width, height);
    }
}
