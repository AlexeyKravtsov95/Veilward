using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Veilward.Application;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;
using Veilward.Tests.Shared;
using Object = UnityEngine.Object;

namespace Veilward.Tests.PlayMode
{
    public sealed class BattleSpeedPlayModeTests : HistoricalCampaignFixture
    {
        private const float StepSeconds = 1f / SimulationTiming.TicksPerSecond;
        private const float HalfStep = StepSeconds / 2f;
        private const string Output = "TestResults/wave-speed-mission-health";
        private WaveCheckpointStore _store;

        private static BattleSceneController Battle => Object.FindFirstObjectByType<BattleSceneController>();
        private static Button SpeedButton => ButtonNamed("Battle Speed Button");

        [SetUp]
        public void SetUp()
        {
            _store = new WaveCheckpointStore(Path.Combine(Output, Guid.NewGuid().ToString("N")));
            MainMenuController.CheckpointStoreFactory = () => _store;
            BattleSessionContext.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            MainMenuController.CheckpointStoreFactory = null;
            BattleSessionContext.Clear();
            if (VeilwardMusicPlayer.Instance != null)
                Object.Destroy(VeilwardMusicPlayer.Instance.gameObject);
            yield return null;
            if (Directory.Exists(Path.GetDirectoryName(_store.PrimaryPath)))
                Directory.Delete(Path.GetDirectoryName(_store.PrimaryPath), true);
        }

        [UnityTest]
        public IEnumerator SpeedHud_PointerPauseBackgroundContinueAndNewGame()
        {
            yield return NewGame();
            Assert.That(Battle.BattleSpeed, Is.EqualTo(1));
            Assert.That(SpeedButton.interactable, Is.False, "The starting element owns the input.");
            SpeedButton.onClick.Invoke();
            Assert.That(Battle.BattleSpeed, Is.EqualTo(1));
            Choose("flame");
            Assert.That(Battle.PlaceTower(new TowerDefinitionId("flame"), new GridCoordinate(-1, -1)).Success, Is.True);
            yield return null;
            AssertHud("×1");
            Assert.That(SpeedButton.interactable && Battle.OpeningFoxBanner.IsGuiding, Is.True);
            yield return Capture("01-preparation-x1");

            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)SpeedButton.transform;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Assert.That(Screen.safeArea.Contains(corners[0]) && Screen.safeArea.Contains(corners[2]), Is.True);
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = rect.TransformPoint(rect.rect.center),
                button = PointerEventData.InputButton.Left
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.That(hits[0].gameObject, Is.SameAs(SpeedButton.gameObject));
            Assert.That(ExecuteEvents.Execute(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler), Is.True);
            AssertHud("×2");
            yield return Capture("02-preparation-x2");

            var battle = Battle;
            var pause = battle.GetComponent<BattlePauseController>();
            ButtonNamed("Start Wave Button").onClick.Invoke();
            Assert.That(battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Combat));
            AssertHud("×2");
            float rate2 = 0;
            yield return MeasureTickRate(battle, measured => rate2 = measured);
            yield return Capture("03-combat-x2");

            Assert.That(ExecuteEvents.Execute(SpeedButton.gameObject, pointer, ExecuteEvents.pointerClickHandler), Is.True);
            AssertHud("×1");
            float rate1 = 0;
            yield return MeasureTickRate(battle, measured => rate1 = measured);
            TestContext.WriteLine(FormattableString.Invariant($"Active frame rates: {rate1:F2} and {rate2:F2} ticks/s."));
            Assert.That(rate1, Is.InRange(24f, 36f));
            Assert.That(rate2 / rate1, Is.InRange(1.75f, 2.25f));
            yield return Capture("04-combat-x1");

            SpeedButton.onClick.Invoke();
            ButtonNamed("Pause Button").onClick.Invoke();
            Assert.That(pause.IsPaused, Is.True);
            yield return null;
            yield return null;
            Assert.That(SpeedButton.interactable, Is.False);
            AssertHud("×2");
            SpeedButton.onClick.Invoke();
            var frozenTick = battle.Simulation.State.Tick;
            pause.OnApplicationPause(true);
            Assert.That(pause.Resume(), Is.False);
            yield return new WaitForSecondsRealtime(.1f);
            pause.OnApplicationPause(false);
            pause.OnApplicationFocus(true);
            yield return null;
            Assert.That(battle.Simulation.State.Tick, Is.EqualTo(frozenTick));
            Assert.That(pause.Resume(), Is.True);
            battle.enabled = false;
            battle.AdvanceFrame(1f);
            Assert.That(battle.Simulation.State.Tick, Is.EqualTo(frozenTick));
            battle.AdvanceFrame(StepSeconds);
            Assert.That(battle.Simulation.State.Tick, Is.EqualTo(frozenTick + 2));
            Assert.That(battle.BattleSpeed, Is.EqualTo(2));

            var saved = File.ReadAllBytes(_store.PrimaryPath);
            battle.ReturnToMenu();
            yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            AssertHud("×1");
            Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(saved));
            SpeedButton.onClick.Invoke();
            AssertHud("×2");
            ButtonNamed("Start Wave Button").onClick.Invoke();
            battle = Battle;
            for (var frame = 0; frame < 1000 && battle.Simulation.State.Phase == BattlePhase.Combat; frame++)
                battle.AdvanceFrame(StepSeconds);
            Assert.That(battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
            Assert.That(battle.BattleSpeed, Is.EqualTo(1));
            yield return null;
            AssertHud("×1");
            yield return Capture("05-wave-complete-x1");

            SpeedButton.onClick.Invoke();
            ButtonNamed("Next Wave Button").onClick.Invoke();
            yield return null;
            Assert.That(battle.Simulation.State.WaveIndex, Is.EqualTo(1));
            AssertHud("×2");
            Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));

            Battle.ReturnToMenu();
            yield return null;
            yield return null;
            CampaignMenuTestUi.Start();
            yield return null;
            yield return null;
            AssertHud("×1");
        }

        private static IEnumerator MeasureTickRate(BattleSceneController battle, Action<float> record)
        {
            // Синхронизируем замер с Update и учитываем только delta, который получает бой.
            yield return null;
            var startTick = battle.Simulation.State.Tick;
            var elapsed = 0f;
            while (elapsed < .55f)
            {
                yield return null;
                elapsed += Mathf.Min(Time.deltaTime, .25f);
            }
            record((battle.Simulation.State.Tick - startTick) / elapsed);
        }

        [UnityTest]
        public IEnumerator FastFrame_AdvancesProjectileOnlyAfterItsSpawnTick()
        {
            yield return NewGame();
            Choose("flame");
            var battle = Battle;
            battle.enabled = false;
            Assert.That(battle.PlaceTower(new TowerDefinitionId("flame"), new GridCoordinate(-1, -1)).Success, Is.True);
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            Assert.That(battle.TryToggleBattleSpeed(), Is.True);
            battle.FreezePresentationClock();
            battle.AdvanceFrame(0);

            var projectile = battle.FlameProjectiles.GetView(0);
            for (var frame = 0; frame < 250 && projectile.Remaining == 0f; frame++)
                battle.AdvanceFrame(StepSeconds);
            Assert.That(projectile.IsFlying, Is.True);
            var shotTick = battle.FlameProjectiles.GetEvent(0).Tick;
            var age = (battle.Simulation.State.Tick - shotTick) * StepSeconds;
            Assert.That(FlameStrikeView.Lifetime - projectile.Remaining, Is.EqualTo(age).Within(.00001f));

            var position = projectile.HeadPosition;
            var portalTime = battle.SpawnPortal.IdleTime;
            battle.GetComponent<BattlePauseController>().Pause();
            battle.AdvanceFrame(1f);
            Assert.That(projectile.HeadPosition, Is.EqualTo(position));
            Assert.That(battle.SpawnPortal.IdleTime, Is.EqualTo(portalTime));
        }

        [UnityTest]
        public IEnumerator CurrentReplay_SamePerTickStateCommandsAndCheckpointBytes()
        {
            var script = JsonUtility.FromJson<BossMissionScript>(
                File.ReadAllText("Docs/review/BALANCE.1/inputs/flame-experienced.commands.json"));
            ReplayResult expected = null;

            foreach (var mode in new[] { "x1", "x2", "switch-pause" })
            {
                yield return NewGame();
                var battle = Battle;
                battle.enabled = false;
                var simulation = battle.Simulation;
                Assert.That(simulation.AbilityState.RulesId, Is.EqualTo("rift-seal-v1"));
                Assert.That(File.ReadAllText(_store.PrimaryPath),
                    Does.Contain(WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId));
                Choose(script.start);
                // Каждый прогон получает одинаковую начальную фазу clock. Дальше дробный остаток живёт через смену скорости.
                battle.FreezePresentationClock();
                battle.AdvanceFrame(0f);
                var result = new ReplayResult();
                var ability = battle.GetComponent<AbilityController>();
                var pause = battle.GetComponent<BattlePauseController>();
                var reactionEffects = battle.GetComponentsInChildren<ReactionEffectView>(true);
                while (simulation.State.Phase == BattlePhase.Preparation)
                {
                    var wave = simulation.State.WaveIndex + 1;
                    Assert.That(battle.BattleSpeed, Is.EqualTo(1));
                    if (mode == "x2") SpeedButton.onClick.Invoke();
                    foreach (var cmd in script.commands.Where(command => command.wave == wave))
                    {
                        Assert.That(cmd.op, Is.EqualTo("place"));
                        Assert.That(battle.PlaceTower(new TowerDefinitionId(cmd.type), new GridCoordinate(cmd.x, cmd.y)).Success, Is.True);
                        result.Trace.Add($"Place {cmd.type} ({cmd.x},{cmd.y}) at {simulation.State.Tick}");
                    }

                    result.Checkpoints.Add(File.ReadAllBytes(_store.PrimaryPath));
                    Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                    Assert.That(battle.BattleSpeed, Is.EqualTo(mode == "x2" ? 2 : 1));
                    while (simulation.State.Phase == BattlePhase.Combat)
                    {
                        var tick = simulation.State.Tick;
                        var elapsed = simulation.WaveElapsedTicks;
                        Assert.That(elapsed, Is.LessThan(2000));
                        if (mode == "switch-pause" && wave == 1 && elapsed == 30)
                        {
                            battle.AdvanceFrame(HalfStep);
                            result.ActiveFrames++;
                            Assert.That(simulation.State.Tick, Is.EqualTo(tick));
                            SpeedButton.onClick.Invoke();
                            Assert.That(battle.BattleSpeed, Is.EqualTo(2));
                        }
                        if (mode == "switch-pause" && wave == 1 && elapsed == 60)
                        {
                            pause.Pause();
                            battle.AdvanceFrame(5f);
                            pause.OnApplicationFocus(true);
                            Assert.That(pause.Resume(), Is.True);
                            battle.AdvanceFrame(5f);
                            Assert.That(simulation.State.Tick, Is.EqualTo(tick));
                            Assert.That(battle.BattleSpeed, Is.EqualTo(2));
                            SpeedButton.onClick.Invoke();
                        }
                        if (script.TryCenter(simulation, out var center))
                        {
                            Assert.That(ability.BeginPreview() && ability.SelectTarget(center) && ability.ConfirmPreview(), Is.True);
                            ability.DispatchIntent();
                            Assert.That(ability.LastCast?.Succeeded, Is.True);
                            result.Trace.Add(FormattableString.Invariant($"Cast {center.X:R},{center.Y:R} at {tick} sequence {ability.LastCast.Value.CastSequence}"));
                            result.Trace.Add(AbilityBossTrace.Snapshot(simulation));
                        }
                        while (simulation.State.Tick == tick && simulation.State.Phase == BattlePhase.Combat)
                        {
                            battle.AdvanceFrame(HalfStep);
                            result.ActiveFrames++;
                        }
                        result.Trace.Add(AbilityBossTrace.Snapshot(simulation));
                        if (simulation.State.Tick != tick)
                            RecordReactions(result, reactionEffects, simulation.State.Tick);
                    }

                    Assert.That(battle.BattleSpeed, Is.EqualTo(1));
                    var checkpoint = File.ReadAllBytes(_store.PrimaryPath);
                    result.Checkpoints.Add(checkpoint);
                    result.Waves.Add($"{wave}|{simulation.State.Tick}|{simulation.State.BaseHealth}|{simulation.State.Gold}|{simulation.State.Kills}|{AbilityBossTrace.Hash(checkpoint)}");
                    if (simulation.State.Phase != BattlePhase.WaveComplete) break;
                    if (battle.ActiveModalOwner == BattleInputOwner.ElementChoice)
                        Choose(wave == 3 ? script.after3 : script.after6);
                    Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
                    yield return null;
                }
                Assert.That(simulation.State.Phase, Is.EqualTo(BattlePhase.Victory));
                Assert.That(result.Waves, Has.Count.EqualTo(8));
                Assert.That(result.Trace.Count(line => line.StartsWith("Cast ")), Is.GreaterThan(0));
                Assert.That(result.StatusPairSteam, Is.GreaterThan(0));
                Assert.That(result.IntrinsicSteam, Is.GreaterThan(0));
                if (expected == null) expected = result;
                else
                {
                    Assert.That(result.Trace, Is.EqualTo(expected.Trace));
                    Assert.That(result.Reactions, Is.EqualTo(expected.Reactions));
                    Assert.That(result.Checkpoints, Is.EqualTo(expected.Checkpoints));
                    if (mode == "x2") Assert.That(result.ActiveFrames * 2, Is.EqualTo(expected.ActiveFrames));
                }

                Directory.CreateDirectory(Output);
                File.WriteAllLines(Path.Combine(Output, mode + ".txt"),
                    new[] { $"Active frames of 1/60 s: {result.ActiveFrames}",
                        $"State and command SHA-256: {AbilityBossTrace.Hash(Encoding.UTF8.GetBytes(string.Join("\n", result.Trace)))}",
                        $"Reaction event and hit SHA-256: {AbilityBossTrace.Hash(Encoding.UTF8.GetBytes(string.Join("\n", result.Reactions)))}",
                        $"Steam events with damage: {result.StatusPairSteam} status pair, {result.IntrinsicSteam} intrinsic",
                        "Wave|Tick|HP|Gold|Kills|Checkpoint SHA-256" }.Concat(result.Waves));
            }
        }

        private static void RecordReactions(ReplayResult result, ReactionEffectView[] effects, long tick)
        {
            // Сравниваем события и попадания, которые реально получил production VFX consumer.
            foreach (var effect in effects.Where(effect => effect.RemainingSeconds > 0f && effect.Event.Tick == tick)
                         .OrderBy(effect => effect.Event.SequenceInTick))
            {
                var reaction = effect.Event;
                result.Reactions.Add(
                    $"{tick}|{reaction.SequenceInTick}|{reaction.Kind}|{reaction.TriggerKind}|{reaction.SourceTowerId.Value}|{reaction.PrimaryEnemyId.Value}");
                var dealtDamage = false;
                for (var index = 0; index < effect.HitCount; index++)
                {
                    var hit = effect.GetHit(index);
                    result.Reactions.Add(
                        $"{hit.HitIndex}|{hit.TargetEnemyId.Value}|{hit.ResolvedDamage}|{hit.AppliedHpLoss}|{hit.HealthAfter}");
                    dealtDamage |= hit.AppliedHpLoss > 0;
                }

                if (!dealtDamage || reaction.Kind != ReactionKind.Steam) continue;
                if (reaction.TriggerKind == ReactionTriggerKind.Intrinsic) result.IntrinsicSteam++;
                else result.StatusPairSteam++;
            }
        }

        private sealed class ReplayResult
        {
            public readonly List<string> Trace = new List<string>();
            public readonly List<string> Reactions = new List<string>();
            public readonly List<byte[]> Checkpoints = new List<byte[]>();
            public readonly List<string> Waves = new List<string>();
            public int ActiveFrames;
            public int StatusPairSteam;
            public int IntrinsicSteam;
        }

        private static IEnumerator NewGame()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Start();
            yield return null;
            yield return null;
            Assert.That(Battle.Simulation, Is.Not.Null);
        }

        private static void Choose(string option)
        {
            Assert.That(Battle.ChooseElement(new ChooseElementCommand(
                Battle.Simulation.State.ElementProgression.PendingChoiceId, option)).Success, Is.True);
        }

        private static void AssertHud(string label) =>
            Assert.That(SpeedButton.GetComponentInChildren<Text>().text, Is.EqualTo(label));

        private static Button ButtonNamed(string name) =>
            Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Single(button => button.name == name);

        private static IEnumerator Capture(string label)
        {
            if (Environment.GetEnvironmentVariable("VEILWARD_SPEED_CAPTURE") != "1") yield break;
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            Assert.That(image, Is.Not.Null);
            Directory.CreateDirectory(Output);
            File.WriteAllBytes(Path.Combine(Output, label + ".png"), image.EncodeToPNG());
            Object.Destroy(image);
        }
    }
}
