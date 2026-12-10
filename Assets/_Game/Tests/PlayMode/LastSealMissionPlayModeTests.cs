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
    public sealed class LastSealMissionPlayModeTests
    {
        private const string ContentId = WaveCheckpointCompatibility.LastSealContentId;
        private const string RestartRoot = "VEILWARD_LAST_SEAL_RESTART_ROOT";
        private const float StepSeconds = 1f / SimulationTiming.TicksPerSecond;

        // Пустой ID означает улучшение. Координаты относятся к осям X и Z.
        private static readonly (int Wave, string Tower, int X, int Z)[] StormPlan =
        {
            (1, "gale", -4, 0), (1, "gale", -2, 0),
            (2, "gale", -1, 0), (3, null, -2, 0),
            (4, "storm", -2, 2), (4, null, -2, 2),
            (5, "storm", 0, 0), (5, "gale", 2, 0), (5, null, 2, 0),
            (6, null, 2, 0), (6, "storm", 4, 0), (6, "tide", 0, 2)
        };

        private static readonly (int Wave, string Tower, int X, int Z)[] SteamPlan =
        {
            (1, "flame", -4, 0), (1, "flame", -2, 0),
            (2, null, -4, 0), (3, "flame", 0, 0),
            (4, "steam", -1, 0), (4, "tide", 2, 0),
            (5, null, -1, 0), (5, "flame", 4, 2),
            (6, null, 0, 0), (6, null, 4, 2), (6, "steam", 4, 0), (6, "steam", 1, 0)
        };

        private string _temporaryRoot;
        private WaveCheckpointStore _store;
        private UiLanguage _previousLanguage;
        private float _previousTimeScale;
        private static BattleSceneController Battle => Object.FindFirstObjectByType<BattleSceneController>();
        private CampaignProgressStore Progress => new CampaignProgressStore(_store.RootDirectory);
        private string FinalRecordPath => Path.Combine(_store.RootDirectory, "campaign-stars-v1-" + ContentId);
        private WaveCheckpointEnvelope Checkpoint => WaveCheckpointJson.Deserialize(File.ReadAllText(_store.PrimaryPath));
        private static string CaptureDirectory => Environment.GetEnvironmentVariable("VEILWARD_LAST_SEAL_CAPTURE_DIR");

        [SetUp]
        public void SetUp()
        {
            _previousLanguage = UiStrings.Language;
            UiStrings.SetLanguage(UiLanguage.English);
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            _temporaryRoot = Path.Combine(Path.GetTempPath(), "veilward-last-seal-" + Guid.NewGuid());
            UseProfile(_temporaryRoot);
            BattleSessionContext.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            UiStrings.SetLanguage(_previousLanguage);
            Time.timeScale = _previousTimeScale;
            BattleSessionContext.Clear();
            MainMenuController.CheckpointStoreFactory = null;
            if (Directory.Exists(_temporaryRoot)) Directory.Delete(_temporaryRoot, true);
        }

        [UnityTest]
        public IEnumerator StormDeployment_WinsAndReturnsToFinalNode()
        {
            yield return OpenFromMap();
            yield return PrepareFinal(storm: true, capture: true);
            SaveReplayPreparation("storm");
            yield return Fight(storm: true, capture: true);
            Assert.That(Battle.Simulation.VictoryStars, Is.EqualTo(3));
            Assert.That(Battle.CompletedCampaignStars, Is.EqualTo(30));
            Assert.That(Battle.OffersNextMission, Is.False);

            yield return ClickAndLoad("Result Menu Button");
            var view = CampaignMenuTestUi.View;
            Assert.That(view.IsOpen && view.Node(9).IsSelected, Is.True);
            Assert.That(view.MenuStars.text, Is.EqualTo("Campaign Complete · 30 / 30"));
            Assert.That(view.IllustrationButton.interactable, Is.True);
            yield return Capture("after-return-page-2");

            Assert.That(_store.Delete(out var error), Is.True, error);
            yield return OpenBootstrap();
            Assert.That(CampaignMenuTestUi.View.MenuStars.text, Is.EqualTo("Campaign Complete · 30 / 30"));
            Assert.That(Progress.IsCampaignCompleted, Is.True);
        }

        [UnityTest]
        public IEnumerator SteamDeployment_WinsAndDefeatedRetryKeepsCampaignComplete()
        {
            yield return OpenFromMap();
            yield return PrepareFinal(storm: false);
            SaveReplayPreparation("steam");
            yield return Fight(storm: false);
            var stars = Battle.Simulation.VictoryStars;
            Assert.That(stars, Is.EqualTo(1));
            Assert.That(Battle.Simulation.State.BaseHealth, Is.EqualTo(5));
            yield return Capture("steam-result");
            yield return ClickAndLoad("Retry Battle Button");
            AssertFresh();

            Choose("flame");
            Battle.OpeningFoxBanner.Dismiss();
            while (Battle.Simulation.State.Phase != BattlePhase.Defeat)
            {
                Assert.That(Battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                for (var tick = 0; tick < 1600 && Battle.Simulation.State.Phase == BattlePhase.Combat; tick++)
                    Battle.AdvanceFrame(StepSeconds);
                if (Battle.Simulation.State.Phase == BattlePhase.Defeat) break;
                Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
                Assert.That(Battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
            Assert.That(Checkpoint.state.phase, Is.EqualTo(BattlePhase.Defeat));
            Assert.That(Progress.GetBestStars(ContentId), Is.EqualTo(stars));
            yield return OpenBootstrap();
            Assert.That(CampaignMenuTestUi.View.MenuStars.text, Is.EqualTo($"Campaign Complete · {27 + stars} / 30"));
        }

        [UnityTest]
        public IEnumerator Restart_WritePreparationBeforeFinal()
        {
            var profile = Environment.GetEnvironmentVariable(RestartRoot);
            if (!string.IsNullOrEmpty(profile)) UseProfile(profile);
            yield return OpenFromMap();
            yield return PrepareFinal(storm: true);
            Assert.That(Checkpoint.scenarioContentId, Is.EqualTo(ContentId));
            Assert.That(Checkpoint.state.waveIndex, Is.EqualTo(5));
            Assert.That(Checkpoint.state.phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(Checkpoint.state.towers.Count(tower => tower.level > 1), Is.Positive);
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
            yield return OpenBootstrap();
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.ContinueButton.interactable, Is.True, menu.StatusText.text);
            Assert.That(menu.StatusText.text, Does.Contain("The Last Seal"));
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(bytes));
            Assert.That(JsonUtility.ToJson(Battle.Simulation.ExportCheckpoint()), Is.EqualTo(JsonUtility.ToJson(saved.state)));
            RequireEnvironment();
            yield return Fight(storm: true);
            Assert.That(Battle.Simulation.VictoryStars, Is.EqualTo(3));
            yield return ClickAndLoad("Retry Battle Button");
            AssertFresh();
            Assert.That(_store.Delete(out var error), Is.True, error);
        }

        [UnityTest]
        public IEnumerator Restart_CompletedRecordWithoutCombatSlot()
        {
            var profile = Environment.GetEnvironmentVariable(RestartRoot);
            if (string.IsNullOrEmpty(profile)) yield return Restart_ContinuesExactPreparationAndFinishes();
            else UseProfile(profile);
            Assert.That(File.Exists(_store.PrimaryPath), Is.False);
            Assert.That(File.Exists(_store.BackupPath), Is.False);
            yield return OpenBootstrap();
            Assert.That(CampaignMenuTestUi.View.MenuStars.text, Is.EqualTo("Campaign Complete · 30 / 30"));
            Assert.That(Progress.IsCampaignCompleted, Is.True);
        }

        [UnityTest]
        public IEnumerator TransientRecordFailure_RetrySavesVictoryAndStaysOnResult()
        {
            yield return WinWithRecordWriteBlocked();
            Directory.Delete(FinalRecordPath);
            var retry = GameObject.Find("Retry Battle Button").GetComponent<Button>();
            var battle = Battle;
            retry.onClick.Invoke();
            // До обновления подписей повторный тап всё ещё означает повтор записи.
            retry.onClick.Invoke();
            yield return null;
            yield return null;

            Assert.That(Battle, Is.SameAs(battle));
            Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Victory));
            Assert.That(Battle.CompletedCampaignStars, Is.EqualTo(30));
            Assert.That(Progress.GetBestStars(ContentId), Is.EqualTo(3));
            Assert.That(Checkpoint.state.phase, Is.EqualTo(BattlePhase.Victory));
            Assert.That(GameObject.Find("Result Save Status").GetComponent<Text>().text, Is.Empty);
            Assert.That(GameObject.Find("Result Title").GetComponent<Text>().text, Is.EqualTo(UiStrings.Get("campaign.completed")));
            Assert.That(retry.GetComponentInChildren<Text>().text, Is.EqualTo(UiStrings.Get("action.retry")));

            yield return ClickAndLoad("Result Menu Button");
            Assert.That(CampaignMenuTestUi.View.Node(9).IsSelected, Is.True);
            Assert.That(CampaignMenuTestUi.View.MenuStars.text, Is.EqualTo("Campaign Complete · 30 / 30"));
        }

        [UnityTest]
        public IEnumerator PersistentRecordFailure_LeaveUnsavedKeepsCheckpointAndContinue()
        {
            yield return WinWithRecordWriteBlocked();
            var primary = File.ReadAllBytes(_store.PrimaryPath);
            var backup = File.ReadAllBytes(_store.BackupPath);
            var saved = Checkpoint.state;

            var pause = Battle.GetComponent<BattlePauseController>();
            pause.OnApplicationPause(true);
            yield return null;
            yield return null;
            Assert.That(GameObject.Find("Result Menu Button"), Is.Null);
            UiStrings.SetLanguage(UiLanguage.Russian);
            yield return null;
            yield return null;
            pause.OnApplicationPause(false);
            Assert.That(pause.Resume(), Is.True);
            yield return null;
            yield return null;
            AssertSaveFailureActions();
            UiStrings.SetLanguage(UiLanguage.English);
            yield return null;
            yield return null;

            GameObject.Find("Retry Battle Button").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(Battle.FinalVictorySaveFailed, Is.True);
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(primary));
            Assert.That(File.ReadAllBytes(_store.BackupPath), Is.EqualTo(backup));
            yield return CaptureLocalized("save-failed");

            yield return ClickAndLoad("Result Menu Button");
            var view = CampaignMenuTestUi.View;
            Assert.That(view.IsOpen && view.Node(9).IsSelected, Is.True);
            Assert.That(view.MenuStars.text, Is.EqualTo("Best across versions · 27 / 30"));
            Assert.That(Progress.IsCampaignCompleted, Is.False);
            Assert.That(Directory.Exists(FinalRecordPath), Is.True);
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(primary));
            Assert.That(File.ReadAllBytes(_store.BackupPath), Is.EqualTo(backup));

            view.BackButton.onClick.Invoke();
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.ContinueButton.IsInteractable(), Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(JsonUtility.ToJson(Battle.Simulation.ExportCheckpoint()), Is.EqualTo(JsonUtility.ToJson(saved)));
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(primary));
            Assert.That(File.ReadAllBytes(_store.BackupPath), Is.EqualTo(backup));
        }

        private IEnumerator WinWithRecordWriteBlocked()
        {
            yield return OpenFromMap();
            yield return PrepareFinal(storm: true);
            var safeWave = File.ReadAllBytes(_store.PrimaryPath);
            Directory.CreateDirectory(FinalRecordPath);
            yield return Fight(storm: true);
            yield return null;
            yield return null;

            Assert.That(Battle.FinalVictorySaveFailed, Is.True);
            Assert.That(Battle.CompletedCampaignStars, Is.Null);
            Assert.That(Progress.IsCampaignCompleted, Is.False);
            Assert.That(Checkpoint.state.phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(Checkpoint.state.waveIndex, Is.EqualTo(5));
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(safeWave));
            Assert.That(GameObject.Find("Result Title").GetComponent<Text>().text, Is.EqualTo(UiStrings.Get("battle.victory")));
            AssertSaveFailureActions();
        }

        private static void AssertSaveFailureActions()
        {
            var warning = GameObject.Find("Result Save Status").GetComponent<Text>();
            Assert.That(warning.text, Is.EqualTo(UiStrings.Get("result.final.unsaved")));
            AssertFits(warning);
            foreach (var (name, key) in new[]
                     {
                         ("Retry Battle Button", "result.final.retry_save"),
                         ("Result Menu Button", "result.final.leave_unsaved")
                     })
            {
                var button = GameObject.Find(name).GetComponent<Button>();
                Assert.That(button.IsInteractable(), Is.True);
                var caption = button.GetComponentInChildren<Text>();
                Assert.That(caption.text, Is.EqualTo(UiStrings.Get(key)));
                AssertFits(caption);
            }

            static void AssertFits(Text label)
            {
                Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height), label.text);
                Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width), label.text);
            }
        }

        [UnityTest]
        public IEnumerator RoadAndBuildCellsAlignWithSanctuary()
        {
            yield return OpenFromMap();
            Choose("flame");
            Battle.OpeningFoxBanner.Dismiss();
            var environment = RequireEnvironment();
            var road = environment.Find("Route").gameObject.AddComponent<MeshCollider>();
            var plateau = environment.Find("Plateau").gameObject.AddComponent<MeshCollider>();
            var scenery = new[] { environment.Find("Open Rift"), environment.Find("Sanctuary colonnade") }
                .SelectMany(group => group.GetComponentsInChildren<MeshFilter>())
                .Select(filter => filter.gameObject.AddComponent<MeshCollider>()).ToArray();
            var path = Battle.Simulation.Path;
            for (var distance = .025f; distance < path.TotalLength; distance += .05f)
            {
                var point = path.GetPosition(distance);
                Assert.That(IsOver(road, point.X, point.Y), Is.True, $"road at {point.X:F2}/{point.Y:F2}");
                Assert.That(IsOver(plateau, point.X, point.Y), Is.True);
                Assert.That(scenery.Any(collider => IsOver(collider, point.X, point.Y)), Is.False);
            }

            var start = path.GetPosition(0f);
            var end = path.GetPosition(path.TotalLength);
            var gate = Battle.SpawnPortal.BillboardTransform.position;
            Assert.That(new Vector2(gate.x, gate.z), Is.EqualTo(new Vector2(start.X, start.Y)));
            var heart = Battle.SealHeart.transform;
            Assert.That(heart.position, Is.EqualTo(new Vector3(end.X, 0f, end.Y)));
            Assert.That(heart.Find("Sanctuary Stairs").position.x, Is.LessThan(end.X));
            var grid = Battle.Simulation.Grid;
            var map = grid.Map;
            var cells = 0;
            for (var x = map.Origin.X; x < map.Origin.X + map.Width; x++)
            for (var z = map.Origin.Y; z < map.Origin.Y + map.Height; z++)
            {
                var cell = new GridCoordinate(x, z);
                if (grid.GetState(cell) != GridCellState.Available) continue;
                cells++;
                var center = map.GetCellCenter(cell);
                Assert.That(IsOver(plateau, center.X, center.Y), Is.True, cell.ToString());
                Assert.That(IsOver(road, center.X, center.Y), Is.False, cell.ToString());
                Assert.That(scenery.Any(collider => IsOver(collider, center.X, center.Y)), Is.False, cell.ToString());
            }
            Assert.That(cells, Is.EqualTo(13));
            yield return Capture("battle-preparation");
            yield return CampaignMenuTestUi.Capture(CaptureDirectory, "battle-gate-joint",
                new Vector3(start.X + .25f, .22f, start.Y), 440, 310);
            yield return CampaignMenuTestUi.Capture(CaptureDirectory, "battle-heart-joint",
                new Vector3(end.X - .36f, .22f, end.Y), 440, 310);
        }

        private static IEnumerator PrepareFinal(bool storm, bool capture = false)
        {
            Choose(storm ? "gale" : "flame");
            Battle.OpeningFoxBanner.Dismiss();
            for (var wave = 1; wave <= 6; wave++)
            {
                Deploy(wave, storm ? StormPlan : SteamPlan);
                if (wave == 6) yield break;
                yield return Fight(storm, capture);
                if (wave == 3) Choose("tide");
                Assert.That(Battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
        }

        private static IEnumerator Fight(bool storm, bool capture = false)
        {
            var battle = Battle;
            var sim = battle.Simulation;
            var wave = sim.State.WaveIndex;
            var kills = sim.State.Kills;
            var startTick = sim.State.Tick;
            var gold = sim.State.Gold;
            var sawMixed = false;
            var overtook = false;
            int? bossDeathTick = null;
            EnemyState warden = null;
            var ability = wave == 5 ? Object.FindFirstObjectByType<AbilityController>() : null;
            if (wave == 5)
            {
                var notice = GameObject.Find("Boss Notice").GetComponent<Text>();
                foreach (var language in new[] { UiLanguage.Russian, UiLanguage.English })
                {
                    UiStrings.SetLanguage(language);
                    yield return null;
                    Assert.That(notice.text, Is.EqualTo(UiStrings.Format("boss.incoming", 600, 20)));
                }
                if (capture) yield return CaptureLocalized("warning");
            }

            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            for (var frame = 0; frame < 1600 && sim.State.Phase == BattlePhase.Combat; frame++)
            {
                battle.AdvanceFrame(StepSeconds);
                if (wave == 4)
                {
                    var enemies = sim.State.Enemies;
                    var mixed = enemies.Any(IsSwarm) && enemies.Any(enemy => enemy.Definition.Id.Value == "armored-shade");
                    if (capture && mixed && !sawMixed) yield return Capture("wave-five-mixed");
                    sawMixed |= mixed;
                }
                if (wave != 5) continue;
                var tick = (int)(sim.State.Tick - startTick);
                warden ??= sim.State.Enemies.FirstOrDefault(enemy => enemy.Definition.Id.Value == "rift-warden");
                if (warden != null)
                {
                    if (warden.IsAlive)
                        overtook |= sim.State.Enemies.Any(enemy => enemy.Definition.Id.Value == "flyer" &&
                            enemy.DistanceAlongPath > warden.DistanceAlongPath);
                    else if (!bossDeathTick.HasValue) bossDeathTick = tick;
                }
                if (capture && tick == 318) yield return CaptureLocalized("boss");
                if (tick == 391 && warden?.IsAlive == true)
                    CastSeal(battle, ability, warden, tick);
            }
            var waveKills = sim.State.Kills - kills;
            TestContext.WriteLine($"LS {(storm ? "storm" : "steam")} wave={wave + 1} {sim.State.Phase} tick={sim.State.Tick - startTick} " +
                $"towers={sim.State.Towers.Count} gold={gold}->{sim.State.Gold} kills={waveKills} " +
                $"leaks={sim.Waves[wave].Count - waveKills} heart={sim.State.BaseHealth} wardenDeath={bossDeathTick} wardenHP={warden?.Health} overtook={overtook}");
            Assert.That(sim.State.Phase, Is.EqualTo(wave == 5 ? BattlePhase.Victory : BattlePhase.WaveComplete));
            if (wave == 4)
            {
                Assert.That(sawMixed, Is.True);
                Assert.That(waveKills, Is.EqualTo(sim.Waves[wave].Count));
            }
            if (wave == 5)
            {
                Assert.That(warden, Is.Not.Null);
                Assert.That(warden.IsAlive, Is.False);
                Assert.That(overtook, Is.True);
                Assert.That(sim.State.Enemies, Is.Empty);
                Assert.That(sim.State.Tick - startTick, Is.GreaterThanOrEqualTo(sim.Waves[wave].LastSpawnTick));
                if (storm) Assert.That(waveKills, Is.EqualTo(sim.Waves[wave].Count));
                if (capture) yield return CaptureLocalized("result");
            }
        }

        private static void CastSeal(BattleSceneController battle, AbilityController ability, EnemyState warden, long tick)
        {
            var center = battle.Simulation.Path.GetPosition(warden.DistanceAlongPath);
            var health = warden.Health;
            Assert.That(ability.BeginPreview(), Is.True);
            Assert.That(ability.SelectTarget(center), Is.True);
            Assert.That(ability.ConfirmPreview(), Is.True);
            ability.DispatchIntent();
            Assert.That(ability.LastCast?.Succeeded, Is.True, ability.Status);
            TestContext.WriteLine(FormattableString.Invariant(
                $"LS seal tick={tick} center=({center.X:F2},{center.Y:F2}) wardenHP={health}->{warden.Health}"));
        }

        private static bool IsSwarm(EnemyState enemy) => enemy.Definition.Id.Value == "swarm";

        private static void Deploy(int wave, (int Wave, string Tower, int X, int Z)[] plan)
        {
            foreach (var (_, tower, x, z) in plan.Where(command => command.Wave == wave))
            {
                var cell = new GridCoordinate(x, z);
                if (tower != null)
                    Assert.That(Battle.PlaceTower(new TowerDefinitionId(tower), cell).Success, Is.True, $"{tower} {cell}");
                else
                {
                    var existing = Battle.Simulation.State.Towers.Single(candidate => candidate.Coordinate == cell);
                    Assert.That(Battle.UpgradeTower(existing.Id).Success, Is.True, $"upgrade {cell}");
                }
            }
        }

        private IEnumerator OpenFromMap()
        {
            foreach (var id in new[]
                     {
                         WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId, WaveCheckpointCompatibility.BridgeTowerUpgradeContentId,
                         WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId, WaveCheckpointCompatibility.WindGardenContentId,
                         WaveCheckpointCompatibility.MistTerracesContentId, WaveCheckpointCompatibility.MoonlitRuinsContentId,
                         WaveCheckpointCompatibility.StormPassContentId, WaveCheckpointCompatibility.SunkenArchiveContentId,
                         WaveCheckpointCompatibility.CrimsonGateContentId
                     })
                Assert.That(Progress.TryRecordVictory(id, 3), Is.True);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Open();
            CampaignMenuTestUi.View.NextPageButton.onClick.Invoke();
            CampaignMenuTestUi.Start(9);
            yield return null;
            yield return null;
            AssertFresh();
        }

        private static IEnumerator OpenBootstrap()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            for (var frame = 0; frame < 60 && SceneManager.GetActiveScene().name != "MainMenu"; frame++)
                yield return null;
            yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu"));
        }

        private static IEnumerator ClickAndLoad(string name)
        {
            yield return null;
            var button = GameObject.Find(name).GetComponent<Button>();
            Assert.That(button.IsInteractable(), Is.True);
            button.onClick.Invoke();
            yield return null;
            yield return null;
        }

        private static Transform RequireEnvironment()
        {
            var environment = Battle.SpawnPortal.transform.parent;
            Assert.That(environment.name, Does.StartWith("P_Environment_LastSeal"));
            return environment;
        }

        private void AssertFresh()
        {
            Assert.That(Checkpoint.scenarioContentId, Is.EqualTo(ContentId));
            RequireEnvironment();
            var state = Battle.Simulation.State;
            Assert.That(state.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(state.WaveIndex, Is.Zero);
            Assert.That(state.WaveCount, Is.EqualTo(6));
            Assert.That(state.Towers, Is.Empty);
            Assert.That(Battle.Simulation.AbilityState.NextCastSequence, Is.EqualTo(1));
        }

        private void SaveReplayPreparation(string run)
        {
            if (string.IsNullOrEmpty(CaptureDirectory)) return;
            Directory.CreateDirectory(CaptureDirectory);
            File.Copy(_store.PrimaryPath, Path.Combine(CaptureDirectory, run + "-wave-six.json"), true);
        }

        private void UseProfile(string path)
        {
            _store = new WaveCheckpointStore(path);
            MainMenuController.CheckpointStoreFactory = () => _store;
        }

        private static void Choose(string element)
        {
            var pending = Battle.Simulation.State.ElementProgression.PendingChoiceId;
            Assert.That(Battle.ChooseElement(new ChooseElementCommand(pending, element)).Success, Is.True);
        }

        private static bool IsOver(MeshCollider surface, float x, float z) =>
            surface.Raycast(new Ray(new Vector3(x, 4f, z), Vector3.down), out _, 5f);

        private static IEnumerator Capture(string name) => CampaignMenuTestUi.Capture(CaptureDirectory, name);

        private static IEnumerator CaptureLocalized(string screen)
        {
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(CaptureDirectory))
                yield return CampaignMenuTestUi.AtGameViewSizes(CaptureAspect);
#endif
            if (screen == "result")
            {
                yield return null;
                Assert.That(GameObject.Find("Result Title").GetComponent<Text>().text, Is.EqualTo("Campaign Complete"));
                Assert.That(GameObject.Find("Result Details").GetComponent<Text>().text, Does.Contain("30 / 30"));
            }

            IEnumerator CaptureAspect(string aspect)
            {
                foreach (var (language, locale) in new[] { (UiLanguage.Russian, "ru"), (UiLanguage.English, "en") })
                {
                    UiStrings.SetLanguage(language);
                    yield return Capture($"{aspect}-{locale}-{screen}");
                    if (screen == "boss")
                    {
                        var notice = GameObject.Find("Boss Notice").GetComponent<Text>();
                        Assert.That(notice.text, Is.EqualTo(UiStrings.Format("boss.active", 20)));
                        Assert.That(notice.preferredWidth, Is.LessThanOrEqualTo(notice.rectTransform.rect.width));
                    }
                    if (screen == "save-failed") AssertSaveFailureActions();
                    if (screen == "result")
                    {
                        Assert.That(GameObject.Find("Result Title").GetComponent<Text>().text,
                            Is.EqualTo(UiStrings.Get("campaign.completed")));
                        Assert.That(GameObject.Find("Result Menu Button").GetComponentInChildren<Text>().text,
                            Is.EqualTo(UiStrings.Get("campaign.final.map")));
                    }
                }
            }
        }
    }
}
