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
    public sealed class SunkenArchiveMissionPlayModeTests
    {
        private const string ContentId = WaveCheckpointCompatibility.SunkenArchiveContentId;
        private const string RestartRoot = "VEILWARD_ARCHIVE_RESTART_ROOT";
        private const float StepSeconds = 1f / SimulationTiming.TicksPerSecond;

        // Команды идут слева направо. Пустой ID означает улучшение установленной башни.
        private static readonly (int Wave, string Tower, int X, int Y)[] SteamPlan =
        {
            (1, "flame", -3, 0), (1, "flame", -1, 0),
            (2, null, -3, 0), (3, "flame", 4, 1),
            (4, "tide", 0, 0), (4, "steam", 2, 0),
            (5, null, 2, 0), (6, "flame", 4, -2), (6, "flame", -3, -2)
        };

        private static readonly (int Wave, string Tower, int X, int Y)[] StormPlan =
        {
            (1, "gale", -5, 0), (1, "gale", 0, 0),
            (2, "gale", -3, -2), (3, null, 0, 0),
            (4, "tide", -1, 0), (4, "storm", 2, 0),
            (5, "gale", 4, -2), (6, null, 2, 0)
        };

        private string _temporaryRoot;
        private WaveCheckpointStore _store;
        private UiLanguage _previousLanguage;
        private float _previousTimeScale;
        private static BattleSceneController Battle => Object.FindFirstObjectByType<BattleSceneController>();
        private WaveCheckpointEnvelope Checkpoint => WaveCheckpointJson.Deserialize(File.ReadAllText(_store.PrimaryPath));
        private static string CaptureDirectory => Environment.GetEnvironmentVariable("VEILWARD_ARCHIVE_CAPTURE_DIR");

        [SetUp]
        public void SetUp()
        {
            _previousLanguage = UiStrings.Language;
            UiStrings.SetLanguage(UiLanguage.English);
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            _temporaryRoot = Path.Combine(Path.GetTempPath(), "veilward-sunken-archive-" + Guid.NewGuid());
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
        public IEnumerator SixWaves_TwoDeploymentsWithoutSeal([Values("steam", "storm")] string strategy)
        {
            yield return OpenFromMap();
            var steam = strategy == "steam";
            var battle = Battle;
            var sim = battle.Simulation;
            var expectedGold = steam ? new[] { 178, 204, 250, 220, 195, 240 } : new[] { 158, 209, 205, 175, 235, 255 };
            Choose(steam ? "flame" : "gale");
            battle.OpeningFoxBanner.Dismiss();
            for (var wave = 1; wave <= 6; wave++)
            {
                Deploy(wave, steam ? SteamPlan : StormPlan);
                if (steam && wave == 1) yield return Capture("battle-preparation");
                if (wave == 6 && !string.IsNullOrEmpty(CaptureDirectory))
                {
                    Directory.CreateDirectory(CaptureDirectory);
                    File.Copy(_store.PrimaryPath, Path.Combine(CaptureDirectory, strategy + "-wave-six.json"), true);
                }
                yield return CompleteWave(strategy, verifyReaction: wave == 5);
                Assert.That(sim.State.BaseHealth, Is.EqualTo(16), $"wave {wave} Heart");
                Assert.That(sim.State.Gold, Is.EqualTo(expectedGold[wave - 1]), $"wave {wave} gold");
                if (wave == 3) Choose("tide");
                if (wave < 6) Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }

            Assert.That(sim.VictoryStars, Is.EqualTo(3));
            Assert.That(sim.AbilityState.NextCastSequence, Is.EqualTo(1));
            Assert.That(new CampaignProgressStore(_store.RootDirectory).GetBestStars(ContentId), Is.EqualTo(3));
            yield return Capture("battle-" + strategy + "-victory");
            yield return null;
            Assert.That(battle.OffersNextMission, Is.True);
            var buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (steam)
            {
                var next = buttons.Single(button => button.name == "Next Mission Button");
                Assert.That(next.isActiveAndEnabled && next.interactable, Is.True);
                next.onClick.Invoke();
                yield return null;
                yield return null;
                AssertCrimsonGateLoaded();
                yield break;
            }

            var victory = File.ReadAllBytes(_store.PrimaryPath);
            var retry = buttons.Single(button => button.name == "Retry Battle Button");
            Assert.That(retry.isActiveAndEnabled && retry.interactable, Is.True);
            retry.onClick.Invoke();
            yield return null;
            yield return null;
            AssertFresh();

            File.Delete(Path.Combine(_store.RootDirectory, "campaign-stars-v1-" + ContentId));
            File.WriteAllBytes(_store.BackupPath, victory);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Open();
            var map = CampaignMenuTestUi.View;
            map.NextPageButton.onClick.Invoke();
            Assert.That(map.Node(8).IsLocked, Is.False);
            Assert.That(new CampaignProgressStore(_store.RootDirectory).GetBestStars(ContentId), Is.EqualTo(3));
            map.Node(8).Button.onClick.Invoke();
            map.StartButton.onClick.Invoke();
            yield return null;
            yield return null;
            AssertCrimsonGateLoaded();
        }

        private void AssertCrimsonGateLoaded()
        {
            Assert.That(Checkpoint.scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.CrimsonGateContentId));
            Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(Battle.Simulation.State.WaveIndex, Is.Zero);
            Assert.That(Battle.SpawnPortal.transform.parent.name, Does.StartWith("P_Environment_CrimsonGate"));
        }

        [UnityTest]
        public IEnumerator StormJumpsBetweenOpposingGalleryBranches()
        {
            yield return OpenFromMap();
            var battle = Battle;
            var sim = battle.Simulation;
            Choose("gale");
            battle.OpeningFoxBanner.Dismiss();
            for (var wave = 1; wave <= 4; wave++)
            {
                Deploy(wave, StormPlan);
                yield return CompleteWave("cross-bend");
                if (wave == 3) Choose("tide");
                Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }

            // Продажи и новая расстановка выполняются в подготовке пятой волны.
            foreach (var tower in sim.State.Towers.ToArray())
                Assert.That(battle.SellTower(tower.Id).Success, Is.True, tower.Coordinate.ToString());
            var cell = new GridCoordinate(-3, 0);
            Assert.That(battle.PlaceTower(new TowerDefinitionId("storm"), cell).Success, Is.True);
            var storm = sim.State.Towers.Single();
            Assert.That(battle.UpgradeTower(storm.Id).Success, Is.True);
            Assert.That(storm.Level, Is.EqualTo(2));

            var effects = battle.GetComponentsInChildren<ReactionEffectView>(true);
            var startTick = sim.State.Tick;
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            for (var frame = 0; frame < 500 && sim.State.Phase == BattlePhase.Combat; frame++)
            {
                battle.AdvanceFrame(StepSeconds);
                var effect = effects.FirstOrDefault(e => e.RemainingSeconds > 0f && e.Event.Tick == sim.State.Tick &&
                    e.Event.Kind == ReactionKind.Storm && e.HitCount > 0 && IsLowerToUpperGalleryHit(e.GetHit(0)));
                if (effect == null) continue;
                var hit = effect.GetHit(0);
                Assert.That(effect.Event.TriggerKind, Is.EqualTo(ReactionTriggerKind.Intrinsic));
                Assert.That(hit.HitIndex, Is.EqualTo(1));
                Assert.That(hit.ReactionSequenceInTick, Is.EqualTo(effect.Event.SequenceInTick));
                Assert.That(hit.SourceTowerId, Is.EqualTo(storm.Id));
                Assert.That(hit.TargetEnemyId, Is.Not.EqualTo(effect.Event.PrimaryEnemyId));
                Assert.That(sim.AbilityState.NextCastSequence, Is.EqualTo(1));

                var from = hit.FromPosition;
                var to = hit.TargetPosition;
                var distance = Vector2.Distance(new Vector2(from.X, from.Y), new Vector2(to.X, to.Y));
                Assert.That(distance, Is.LessThanOrEqualTo(effect.Event.RadiusOrHopRange));
                var source = FormattableString.Invariant($"{effect.Event.PrimaryEnemyId.Value}@({from.X:F3},{from.Y:F3})");
                var target = FormattableString.Invariant($"{hit.TargetEnemyId.Value}@({to.X:F3},{to.Y:F3})");
                var range = FormattableString.Invariant($"distance={distance:F3} range={effect.Event.RadiusOrHopRange:F3}");
                TestContext.WriteLine($"SA cross-bend wave=5 tick={hit.Tick - startTick} absoluteTick={hit.Tick} " +
                    $"reaction={effect.Event.Kind}/{effect.Event.TriggerKind} event={effect.Event.SequenceInTick} " +
                    $"tower={storm.Id.Value} cell={cell} level={storm.Level} hop={hit.HitIndex} " +
                    $"from={source} to={target} {range} hpLoss={hit.AppliedHpLoss}");

                // За два такта штатный эффект успевает нарисовать первый переход целиком.
                battle.AdvanceFrame(StepSeconds);
                battle.AdvanceFrame(StepSeconds);
                Assert.That(effect.Event.Tick, Is.EqualTo(hit.Tick));
                yield return Capture("battle-storm-cross-bend");
                yield break;
            }
            Assert.Fail("Ожидался фактический переход Грозы с нижней ветви разворота на верхнюю.");
        }

        private static bool IsLowerToUpperGalleryHit(DamageResolvedEvent hit) =>
            hit.Origin == DamageOrigin.Reaction && hit.AppliedHpLoss > 0 &&
            hit.FromPosition.X > -2f && hit.FromPosition.X < 1f &&
            hit.TargetPosition.X > -2f && hit.TargetPosition.X < 1f &&
            Mathf.Abs(hit.FromPosition.Y + 1f) < .001f && Mathf.Abs(hit.TargetPosition.Y - 1f) < .001f;

        [UnityTest]
        public IEnumerator Restart_WritePreparationBeforeFinal()
        {
            var profile = Environment.GetEnvironmentVariable(RestartRoot);
            if (!string.IsNullOrEmpty(profile)) UseProfile(profile);
            yield return OpenFromMap();
            Choose("flame");
            Battle.OpeningFoxBanner.Dismiss();
            for (var wave = 1; wave < 6; wave++)
            {
                Deploy(wave, SteamPlan);
                yield return CompleteWave("checkpoint");
                if (wave == 3) Choose("tide");
                Assert.That(Battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
            Deploy(6, SteamPlan);
            Assert.That(Checkpoint.scenarioContentId, Is.EqualTo(ContentId));
            Assert.That(Checkpoint.state.waveIndex, Is.EqualTo(5));
            Assert.That(Checkpoint.state.phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(Checkpoint.state.towers.Count(t => t.level > 1), Is.GreaterThanOrEqualTo(2));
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
            Assert.That(menu.StatusText.text, Does.Contain("Sunken Archive"));
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(bytes));
            var sim = Battle.Simulation;
            Assert.That(JsonUtility.ToJson(sim.ExportCheckpoint()), Is.EqualTo(JsonUtility.ToJson(saved.state)));
            Assert.That(Battle.SpawnPortal.transform.parent.name, Does.StartWith("P_Environment_SunkenArchive"));
            yield return CompleteWave("resumed");
            Assert.That(sim.VictoryStars, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator GalleryAndBuildCellsAlignWithEnvironment()
        {
            yield return OpenFromMap();
            var battle = Battle;
            Choose("flame");
            battle.OpeningFoxBanner.Dismiss();
            var environment = battle.SpawnPortal.transform.parent;
            var road = environment.Find("Route").gameObject.AddComponent<MeshCollider>();
            var plateau = environment.Find("Plateau").gameObject.AddComponent<MeshCollider>();
            var pools = environment.Find("Flooded Reading Rooms").GetComponentsInChildren<MeshFilter>()
                .Where(filter => filter.name.EndsWith(" Water", StringComparison.Ordinal))
                .Select(filter => filter.gameObject.AddComponent<MeshCollider>())
                .ToArray();
            Assert.That(pools, Has.Length.EqualTo(3));
            var path = battle.Simulation.Path;
            for (var distance = .025f; distance < path.TotalLength; distance += .05f)
            {
                var point = path.GetPosition(distance);
                Assert.That(IsOver(road, point.X, point.Y), Is.True, $"gallery at {point.X:F2}/{point.Y:F2}");
                Assert.That(IsOver(plateau, point.X, point.Y), Is.True, $"plateau at {point.X:F2}/{point.Y:F2}");
                Assert.That(pools.Any(pool => IsOver(pool, point.X, point.Y)), Is.False, $"wet gallery at {point.X:F2}/{point.Y:F2}");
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
            for (var y = map.Origin.Y; y < map.Origin.Y + map.Height; y++)
            {
                var cell = new GridCoordinate(x, y);
                if (battle.Simulation.Grid.GetState(cell) != GridCellState.Available) continue;
                cells++;
                var center = map.GetCellCenter(cell);
                Assert.That(IsOver(plateau, center.X, center.Y), Is.True, cell.ToString());
                Assert.That(IsOver(road, center.X, center.Y), Is.False, cell.ToString());
                Assert.That(pools.Any(pool => IsOver(pool, center.X, center.Y)), Is.False, cell.ToString());
            }
            Assert.That(cells, Is.EqualTo(8));
            yield return Capture("battle-gate-joint", new Vector3(start.X + .25f, .22f, start.Y), 440, 310);
            yield return Capture("battle-heart-joint", new Vector3(end.X - .36f, .22f, end.Y), 440, 310);
            yield return Capture("battle-grass-cliff", new Vector3(.3f, -.34f, -3.72f), 560, 300);
        }

        private static IEnumerator CompleteWave(string strategy, bool verifyReaction = false)
        {
            var battle = Battle;
            var sim = battle.Simulation;
            var wave = sim.State.WaveIndex;
            var kills = sim.State.Kills;
            var startTick = sim.State.Tick;
            var gold = sim.State.Gold;
            var effects = battle.GetComponentsInChildren<ReactionEffectView>(true);
            long? captureTick = null;
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            for (var frame = 0; frame < 2200 && sim.State.Phase == BattlePhase.Combat; frame++)
            {
                battle.AdvanceFrame(StepSeconds);
                if (!verifyReaction) continue;
                if (captureTick == sim.State.Tick)
                    yield return Capture("battle-" + strategy + "-swarm-reaction");
                if (captureTick.HasValue) continue;
                var effect = effects.FirstOrDefault(e => e.RemainingSeconds > 0f && e.Event.Tick == sim.State.Tick &&
                    e.HitCount >= 2 && e.GetHit(0).AppliedHpLoss > 0 && e.GetHit(1).AppliedHpLoss > 0 &&
                    e.Event.Kind == (strategy == "steam" ? ReactionKind.Steam : ReactionKind.Storm));
                if (effect == null) continue;
                var hits = Enumerable.Range(0, effect.HitCount).Select(effect.GetHit).ToArray();
                Assert.That(hits.Select(hit => hit.TargetEnemyId).Distinct().Count(), Is.EqualTo(effect.HitCount));
                var center = effect.Event.PrimaryPosition;
                var origin = FormattableString.Invariant($"{effect.Event.PrimaryEnemyId.Value}@({center.X:F2},{center.Y:F2})");
                TestContext.WriteLine($"SA {strategy} reaction={effect.Event.Kind}/{effect.Event.TriggerKind} wave={wave + 1} " +
                    $"tick={sim.State.Tick - startTick} primary={origin} tower={effect.Event.SourceTowerId.Value} hits=" +
                    string.Join(", ", hits.Select(hit => FormattableString.Invariant(
                        $"{hit.TargetEnemyId.Value}@({hit.TargetPosition.X:F2},{hit.TargetPosition.Y:F2}) −{hit.AppliedHpLoss} HP"))));
                captureTick = sim.State.Tick + 4;
            }

            var waveKills = sim.State.Kills - kills;
            TestContext.WriteLine($"SA {strategy} wave={wave + 1} {sim.State.Phase} tick={sim.State.Tick - startTick} " +
                $"towers={sim.State.Towers.Count} gold={gold}->{sim.State.Gold} kills={waveKills} " +
                $"leaks={sim.Waves[wave].Count - waveKills} heart={sim.State.BaseHealth}");
            Assert.That(sim.State.Phase, Is.EqualTo(wave == 5 ? BattlePhase.Victory : BattlePhase.WaveComplete));
            if (verifyReaction) Assert.That(captureTick.HasValue, Is.True, "В плотной волне ожидается реакция с двумя попаданиями.");
        }

        private static void Deploy(int wave, (int Wave, string Tower, int X, int Y)[] plan)
        {
            var battle = Battle;
            foreach (var (_, tower, x, y) in plan.Where(command => command.Wave == wave))
            {
                var cell = new GridCoordinate(x, y);
                if (tower != null)
                    Assert.That(battle.PlaceTower(new TowerDefinitionId(tower), cell).Success, Is.True, $"{tower} {cell}");
                else
                {
                    var existing = battle.Simulation.State.Towers.Single(t => t.Coordinate == cell);
                    Assert.That(battle.UpgradeTower(existing.Id).Success, Is.True, $"upgrade {cell}");
                }
            }
        }

        private IEnumerator OpenFromMap()
        {
            // Отдельный профиль уже содержит рекорд со старой версии игры.
            Assert.That(new CampaignProgressStore(_store.RootDirectory)
                .TryRecordVictory(WaveCheckpointCompatibility.StormPassContentId, 3), Is.True);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Open();
            var view = CampaignMenuTestUi.View;
            view.NextPageButton.onClick.Invoke();
            Assert.That(view.Node(7).IsLocked, Is.False);
            view.Node(7).Button.onClick.Invoke();
            Assert.That(view.Node(7).IsSelected, Is.True);
            Assert.That(view.StartButton.interactable, Is.True);
            view.StartButton.onClick.Invoke();
            yield return null;
            yield return null;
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
            surface.Raycast(new Ray(new Vector3(x, 1, z), Vector3.down), out _, 2f);

        private static IEnumerator Capture(string name, Vector3? crop = null, int width = 0, int height = 0) =>
            CampaignMenuTestUi.Capture(CaptureDirectory, name, crop, width, height);
    }
}
