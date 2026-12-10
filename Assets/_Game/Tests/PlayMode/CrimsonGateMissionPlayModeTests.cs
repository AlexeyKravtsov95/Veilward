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
    public sealed class CrimsonGateMissionPlayModeTests
    {
        private const string ContentId = WaveCheckpointCompatibility.CrimsonGateContentId;
        private const string RestartRoot = "VEILWARD_CRIMSON_GATE_RESTART_ROOT";
        private const float StepSeconds = 1f / SimulationTiming.TicksPerSecond;

        // Команды одной строки выполняются по порядку. Пустой ID означает улучшение.
        private static readonly (int Wave, string Tower, int X, int Z)[] SealPlan =
        {
            (1, "gale", -4, 0), (1, "gale", -2, 0),
            (2, "gale", -1, 0), (3, null, -2, 0),
            (4, "storm", 0, 0), (4, null, 0, 0),
            (5, "tide", 4, 0), (6, "gale", 4, -2), (6, null, -2, 0)
        };

        private static readonly (int Wave, string Tower, int X, int Z)[] NoSealPlan =
        {
            (1, "gale", -2, 0), (1, "gale", -1, 0),
            (2, "gale", 1, 0), (3, null, -1, 0),
            (4, "storm", 0, 0), (4, null, 0, 0),
            (5, "tide", -5, 0), (6, "gale", 4, -2), (6, null, -1, 0)
        };

        private const int EarlyTick = 125;
        private const int LateTick = 291;
        private static readonly PathPosition EarlyCenter = new PathPosition(-3.8f, -.5f);
        private static readonly PathPosition LateCenter = new PathPosition(-3f, 0f);

        private string _temporaryRoot;
        private WaveCheckpointStore _store;
        private UiLanguage _previousLanguage;
        private float _previousTimeScale;
        private static BattleSceneController Battle => Object.FindFirstObjectByType<BattleSceneController>();
        private WaveCheckpointEnvelope Checkpoint => WaveCheckpointJson.Deserialize(File.ReadAllText(_store.PrimaryPath));
        private static string CaptureDirectory => Environment.GetEnvironmentVariable("VEILWARD_CRIMSON_GATE_CAPTURE_DIR");

        [SetUp]
        public void SetUp()
        {
            _previousLanguage = UiStrings.Language;
            UiStrings.SetLanguage(UiLanguage.English);
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            _temporaryRoot = Path.Combine(Path.GetTempPath(), "veilward-crimson-gate-" + Guid.NewGuid());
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
        public IEnumerator FinalWave_EarlyAndLateSealUseTheSameTowers()
        {
            yield return OpenFromMap();
            yield return PrepareFinal(useSeal: true, "late", capturePreparation: true);
            var preparation = JsonUtility.ToJson(Checkpoint.state);
            SaveReplayPreparation("late");
            yield return CompleteWave("late");
            AssertVictory(16, 3, 2);
            yield return Capture("battle-late-victory");

            yield return RetryFromVictory();

            yield return PrepareFinal(useSeal: true, "early");
            Assert.That(JsonUtility.ToJson(Checkpoint.state), Is.EqualTo(preparation), "Одинаковая подготовка до применения Печати.");
            SaveReplayPreparation("early");
            yield return CompleteWave("early");
            AssertVictory(12, 2, 2);
            yield return Capture("battle-early-victory");
        }

        [UnityTest]
        public IEnumerator FinalWave_DifferentDeploymentWinsWithoutSeal()
        {
            yield return OpenFromMap();
            yield return PrepareFinal(useSeal: false, "no-seal", capturePreparation: true);
            SaveReplayPreparation("no-seal");
            yield return CompleteWave("no-seal");
            AssertVictory(8, 2, 1);
            yield return Capture("battle-no-seal-victory");
            var victory = File.ReadAllBytes(_store.PrimaryPath);
            yield return null;
            var next = GameObject.Find("Next Mission Button").GetComponent<Button>();
            Assert.That(next.IsInteractable(), Is.True);
            next.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(Checkpoint.scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.LastSealContentId));
            Assert.That(Checkpoint.state.waveIndex, Is.Zero);
            Assert.That(Checkpoint.state.phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(Battle.SpawnPortal.transform.parent.name, Does.StartWith("P_Environment_LastSeal"));
            Assert.That(_store.Delete(out var error), Is.True, error);
            File.Delete(Path.Combine(_store.RootDirectory, "campaign-stars-v1-" + ContentId));
            File.WriteAllBytes(_store.BackupPath, victory);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Open();
            var map = CampaignMenuTestUi.View;
            map.NextPageButton.onClick.Invoke();
            Assert.That(map.Node(9).IsLocked, Is.False);
            Assert.That(new CampaignProgressStore(_store.RootDirectory).GetBestStars(ContentId), Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator Restart_WritePreparationBeforeFinal()
        {
            var profile = Environment.GetEnvironmentVariable(RestartRoot);
            if (!string.IsNullOrEmpty(profile)) UseProfile(profile);
            yield return OpenFromMap();
            yield return PrepareFinal(useSeal: true, "checkpoint");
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

            yield return SceneManager.LoadSceneAsync("Bootstrap");
            for (var frame = 0; frame < 60 && SceneManager.GetActiveScene().name != "MainMenu"; frame++)
                yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.ContinueButton.interactable, Is.True, menu.StatusText.text);
            Assert.That(menu.StatusText.text, Does.Contain("Crimson Gate"));
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(bytes));
            Assert.That(JsonUtility.ToJson(Battle.Simulation.ExportCheckpoint()), Is.EqualTo(JsonUtility.ToJson(saved.state)));
            RequireEnvironment();
            yield return CompleteWave("late", takeFrames: false);
            AssertVictory(16, 3, 2);
            yield return RetryFromVictory();
        }

        private IEnumerator RetryFromVictory()
        {
            var retry = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Single(button => button.name == "Retry Battle Button");
            Assert.That(retry.isActiveAndEnabled && retry.interactable, Is.True);
            retry.onClick.Invoke();
            yield return null;
            yield return null;
            AssertFresh();
        }

        [UnityTest]
        public IEnumerator RouteAndBuildCellsAlignWithFortress()
        {
            yield return OpenFromMap();
            Choose("flame");
            var battle = Battle;
            battle.OpeningFoxBanner.Dismiss();
            var environment = RequireEnvironment();
            var road = environment.Find("Route").gameObject.AddComponent<MeshCollider>();
            var plateau = environment.Find("Plateau").gameObject.AddComponent<MeshCollider>();
            var cliffs = environment.Find("Red escarpment").GetComponentsInChildren<MeshFilter>()
                .Select(filter => filter.gameObject.AddComponent<MeshCollider>()).ToArray();
            Assert.That(cliffs, Has.Length.EqualTo(7));
            var path = battle.Simulation.Path;
            for (var distance = .025f; distance < path.TotalLength; distance += .05f)
            {
                var point = path.GetPosition(distance);
                Assert.That(IsOver(road, point.X, point.Y), Is.True, $"road at {point.X:F2}/{point.Y:F2}");
                Assert.That(IsOver(plateau, point.X, point.Y), Is.True, $"plateau at {point.X:F2}/{point.Y:F2}");
                Assert.That(cliffs.Any(cliff => IsOver(cliff, point.X, point.Y)), Is.False, $"rock at {point.X:F2}/{point.Y:F2}");
            }
            var start = path.GetPosition(0f);
            var end = path.GetPosition(path.TotalLength);
            var gate = battle.SpawnPortal.BillboardTransform.position;
            Assert.That(new Vector2(gate.x, gate.z), Is.EqualTo(new Vector2(start.X, start.Y)));
            var heart = battle.SealHeart.transform;
            Assert.That(heart.position, Is.EqualTo(new Vector3(end.X, 0f, end.Y)));
            Assert.That(heart.Find("Sanctuary Stairs").position.x, Is.LessThan(end.X));
            var map = battle.Simulation.Grid.Map;
            var cells = 0;
            for (var x = map.Origin.X; x < map.Origin.X + map.Width; x++)
            for (var z = map.Origin.Y; z < map.Origin.Y + map.Height; z++)
            {
                var cell = new GridCoordinate(x, z);
                if (battle.Simulation.Grid.GetState(cell) != GridCellState.Available) continue;
                cells++;
                var center = map.GetCellCenter(cell);
                Assert.That(IsOver(plateau, center.X, center.Y), Is.True, cell.ToString());
                Assert.That(IsOver(road, center.X, center.Y), Is.False, cell.ToString());
                Assert.That(cliffs.Any(cliff => IsOver(cliff, center.X, center.Y)), Is.False, cell.ToString());
            }
            Assert.That(cells, Is.EqualTo(9));
            yield return Capture("battle-gate-joint", new Vector3(start.X + .25f, .22f, start.Y), 440, 310);
            yield return Capture("battle-heart-joint", new Vector3(end.X - .36f, .22f, end.Y), 440, 310);
        }

        private static IEnumerator PrepareFinal(bool useSeal, string run, bool capturePreparation = false)
        {
            Choose("gale");
            Battle.OpeningFoxBanner.Dismiss();
            var plan = useSeal ? SealPlan : NoSealPlan;
            for (var wave = 1; wave <= 6; wave++)
            {
                Deploy(wave, plan);
                if (wave == 1 && capturePreparation) yield return Capture($"battle-{run}-preparation");
                if (wave == 6) yield break;
                yield return CompleteWave(run, takeFrames: false);
                Assert.That(Battle.Simulation.State.BaseHealth, Is.EqualTo(16), $"wave {wave} Heart");
                if (wave == 3) Choose("tide");
                Assert.That(Battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
        }

        private static IEnumerator CompleteWave(string run, bool takeFrames = true)
        {
            var battle = Battle;
            var sim = battle.Simulation;
            var ability = Object.FindFirstObjectByType<AbilityController>();
            var wave = sim.State.WaveIndex;
            var kills = sim.State.Kills;
            var start = sim.State.Tick;
            var gold = sim.State.Gold;
            var sawCooldown = false;
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            for (var frame = 0; frame < 1600 && sim.State.Phase == BattlePhase.Combat; frame++)
            {
                battle.AdvanceFrame(StepSeconds);
                if (wave != 5) continue;
                var tick = sim.State.Tick - start;
                if (tick == EarlyTick && run == "early")
                    Cast(battle, ability, EarlyCenter, start, run);
                if (tick == LateTick && run == "late")
                {
                    if (takeFrames) yield return Capture("battle-mixed-group");
                    Cast(battle, ability, LateCenter, start, run);
                }
                if (tick == LateTick && run == "early")
                {
                    var remaining = sim.AbilityState.CooldownRemainingTicks;
                    Assert.That(remaining, Is.EqualTo(AbilityDefinition.RiftSeal.CooldownTicks - (LateTick - EarlyTick)));
                    Assert.That(remaining, Is.Positive);
                    var arriving = sim.State.Enemies.Where(enemy => enemy.Definition.Id.Value != "armored-shade")
                        .Where(enemy => InSealRange(sim.Path.GetPosition(enemy.DistanceAlongPath), LateCenter)).ToArray();
                    Assert.That(arriving.Select(enemy => enemy.Definition.Id.Value), Does.Contain("swarm"));
                    Assert.That(arriving.Select(enemy => enemy.Definition.Id.Value), Does.Contain("flyer"));
                    Assert.That(ability.BeginPreview(), Is.False);
                    Assert.That(ability.Status, Is.EqualTo("CooldownActive"));
                    TestContext.WriteLine($"CG early wave=6 tick={tick} cooldown={remaining} " +
                        $"arrival={string.Join(",", arriving.Select(enemy => $"{enemy.Definition.Id.Value}#{enemy.Id.Value}"))}");
                    sawCooldown = true;
                }
                if (takeFrames && run == "late" && tick == LateTick + 4)
                {
                    Assert.That(battle.GetComponentsInChildren<AbilityEffectView>().Any(effect => effect.Hit.HasValue), Is.True);
                    yield return Capture("battle-late-seal");
                }
            }

            var waveKills = sim.State.Kills - kills;
            TestContext.WriteLine($"CG {run} wave={wave + 1} {sim.State.Phase} tick={sim.State.Tick - start} " +
                $"towers={sim.State.Towers.Count} gold={gold}->{sim.State.Gold} kills={waveKills} " +
                $"leaks={sim.Waves[wave].Count - waveKills} heart={sim.State.BaseHealth}");
            Assert.That(sim.State.Phase, Is.EqualTo(wave == 5 ? BattlePhase.Victory : BattlePhase.WaveComplete));
            if (wave == 5 && run == "early") Assert.That(sawCooldown, Is.True);
        }

        private static void Cast(BattleSceneController battle, AbilityController ability, PathPosition center, long start, string run)
        {
            var sim = battle.Simulation;
            var targets = sim.State.Enemies.ToDictionary(enemy => enemy.Id, enemy => enemy.Definition.Id.Value);
            Assert.That(ability.BeginPreview(), Is.True);
            Assert.That(ability.SelectTarget(center), Is.True);
            Assert.That(ability.ConfirmPreview(), Is.True);
            ability.DispatchIntent();
            Assert.That(ability.LastCast?.Succeeded, Is.True, ability.Status);
            var effects = battle.GetComponentsInChildren<AbilityEffectView>();
            var cast = effects.Single(effect => !effect.Hit.HasValue).Cast;
            var hits = effects.Where(effect => effect.Hit.HasValue).Select(effect => effect.Hit.Value)
                .OrderBy(hit => hit.HitIndex).ToArray();
            Assert.That(hits, Has.Length.EqualTo(cast.HitCount));
            Assert.That(cast.Tick - start, Is.EqualTo(run == "early" ? EarlyTick : LateTick));
            var ids = hits.Select(hit => targets[hit.TargetEnemyId]).ToArray();
            if (run == "early") Assert.That(ids, Is.All.EqualTo("armored-shade"));
            else
            {
                Assert.That(ids, Does.Contain("swarm"));
                Assert.That(ids, Does.Contain("flyer"));
            }
            TestContext.WriteLine(FormattableString.Invariant(
                $"CG {run} cast wave=6 tick={cast.Tick - start} absoluteTick={cast.Tick} center=({center.X:F2},{center.Y:F2}) hits=") +
                string.Join(", ", hits.Select(hit => FormattableString.Invariant(
                    $"{targets[hit.TargetEnemyId]}#{hit.TargetEnemyId.Value}@({hit.TargetPosition.X:F2},{hit.TargetPosition.Y:F2}) −{hit.AppliedHpLoss} HP lethal={hit.WasLethal}"))));
        }

        private static bool InSealRange(PathPosition point, PathPosition center)
        {
            var offset = new Vector2(point.X - center.X, point.Y - center.Y);
            return offset.sqrMagnitude <= AbilityDefinition.RiftSeal.Radius * AbilityDefinition.RiftSeal.Radius;
        }

        private static void Deploy(int wave, (int Wave, string Tower, int X, int Z)[] plan)
        {
            var battle = Battle;
            foreach (var (_, tower, x, z) in plan.Where(command => command.Wave == wave))
            {
                var cell = new GridCoordinate(x, z);
                if (tower != null)
                    Assert.That(battle.PlaceTower(new TowerDefinitionId(tower), cell).Success, Is.True, $"{tower} {cell}");
                else
                {
                    var existing = battle.Simulation.State.Towers.Single(candidate => candidate.Coordinate == cell);
                    Assert.That(battle.UpgradeTower(existing.Id).Success, Is.True, $"upgrade {cell}");
                }
            }
        }

        private IEnumerator OpenFromMap()
        {
            Assert.That(new CampaignProgressStore(_store.RootDirectory)
                .TryRecordVictory(WaveCheckpointCompatibility.SunkenArchiveContentId, 3), Is.True);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Open();
            var view = CampaignMenuTestUi.View;
            view.NextPageButton.onClick.Invoke();
            Assert.That(view.Node(8).IsLocked, Is.False);
            view.Node(8).Button.onClick.Invoke();
            Assert.That(view.Node(8).IsSelected, Is.True);
            Assert.That(view.StartButton.interactable, Is.True);
            view.StartButton.onClick.Invoke();
            yield return null;
            yield return null;
            AssertFresh();
        }

        private static Transform RequireEnvironment()
        {
            var environment = Battle.SpawnPortal.transform.parent;
            Assert.That(environment.name, Does.StartWith("P_Environment_CrimsonGate"));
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

        private void AssertVictory(int health, int stars, int nextCast)
        {
            var sim = Battle.Simulation;
            Assert.That(sim.State.BaseHealth, Is.EqualTo(health));
            Assert.That(sim.VictoryStars, Is.EqualTo(stars));
            Assert.That(sim.AbilityState.NextCastSequence, Is.EqualTo(nextCast));
            Assert.That(new CampaignProgressStore(_store.RootDirectory).GetBestStars(ContentId), Is.GreaterThanOrEqualTo(stars));
            Assert.That(Battle.OffersNextMission, Is.True);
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
            var battle = Battle;
            var pending = battle.Simulation.State.ElementProgression.PendingChoiceId;
            Assert.That(battle.ChooseElement(new ChooseElementCommand(pending, element)).Success, Is.True);
        }

        private static bool IsOver(MeshCollider surface, float x, float z) =>
            surface.Raycast(new Ray(new Vector3(x, 3f, z), Vector3.down), out _, 4f);

        private static IEnumerator Capture(string name, Vector3? crop = null, int width = 0, int height = 0) =>
            CampaignMenuTestUi.Capture(CaptureDirectory, name, crop, width, height);
    }
}
