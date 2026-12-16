#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Veilward.Application;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;
using Object = UnityEngine.Object;

namespace Veilward.Tests.PlayMode
{
    public sealed partial class HybridPanelTests
    {
        // Покупки из HYBRID.3, серия choice, позиция 0. ID 11 в финале принадлежит Tide.
        private static void BuyFinalTowers(BattleSceneController b, int map)
        {
            var cells = map switch
            {
                8 => new[] { (-1,0), (-3,0), (2,0), (0,0), (-3,-2), (4,-2), (-5,0), (4,1) },
                9 => new[] { (-2,0), (-1,0), (1,0), (2,0), (-4,0), (-5,0), (4,0), (0,0), (4,-2) },
                _ => new[] { (-2,0), (-1,0), (-4,0), (-5,0), (0,0), (1,0), (2,0), (-2,2), (0,2), (2,2) }
            };
            var state = b.Simulation.State;
            var count = map switch
            {
                8 => new[] { 2,3,5,6,8,8 },
                9 => new[] { 2,4,6,8,9,9 },
                _ => new[] { 2,5,7,9,10,10 }
            };
            for (int i = state.Towers.Count; i < count[state.WaveIndex]; i++)
            {
                var cell = new GridCoordinate(cells[i].Item1, cells[i].Item2);
                Assert.That(b.PlaceTower(new TowerDefinitionId(i % 2 == 0 ? "gale" : "stone"), cell).Success);
            }
            if (state.WaveIndex == 4 && map == 10)
            {
                Assert.That(b.UpgradeTower(state.Towers[0].Id).Success);
                Assert.That(b.PlaceTower(new TowerDefinitionId("tide"), new GridCoordinate(4,0)).Success);
            }
            if (state.WaveIndex != 5) return;
            Assert.That(b.UpgradeTower(state.Towers[0].Id).Success);
            if (map == 9) Assert.That(b.UpgradeTower(state.Towers[0].Id).Success);
            if (map == 10) Assert.That(b.UpgradeTower(state.Towers[10].Id).Success);
        }

        private static IEnumerator PlayFinalReference(BattleSceneController b, int map, string output)
        {
            var sim = b.Simulation;
            var state = sim.State;
            int wave = state.WaveIndex + 1;
            var previous = Time.timeScale;
            Time.timeScale = 0;
            try
            {
                Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                b.FreezePresentationClock();
                b.AdvanceFrame(0);
                bool mixed = false;
                for (int tick = 0; tick < 1600 && state.Phase == BattlePhase.Combat; tick++)
                {
                    if (sim.WaveElapsedTicks >= 120 && sim.AbilityState.CooldownRemainingTicks == 0 && state.Enemies.Count > 0)
                    {
                        var first = state.Enemies.OrderByDescending(e => e.DistanceAlongPath).First();
                        CastFinalSeal(b, sim.Path.GetPosition(first.DistanceAlongPath));
                        if (state.Phase != BattlePhase.Combat) break;
                    }
                    b.AdvanceFrame(1f / SimulationTiming.TicksPerSecond);
                    if (!string.IsNullOrEmpty(output) && wave == 3 && tick == 99) yield return Snapshot(output, map + "-regular");
                    if (map == 10 && wave == 5 && !mixed && state.Enemies.Any(e => e.Definition.Id.Value == "swarm")
                        && state.Enemies.Any(e => e.Definition.Id.Value == "armored-shade"))
                    {
                        mixed = true;
                        yield return Snapshot(output, "10-mixed");
                    }
                }
                TestContext.WriteLine($"{FinalId(map)} wave={wave} tick={state.Tick} hp={state.BaseHealth} kills={state.Kills} gold={state.Gold}");
                Assert.That(state.Phase, Is.EqualTo(wave < 6 ? BattlePhase.WaveComplete : BattlePhase.Victory));
                if (map == 10 && wave == 5) Assert.That(mixed);
                if (wave != 6) yield break;
                var expected = map switch { 8 => (53,230,3366), 9 => (71,330,2133), _ => (65,351,1991) };
                Assert.That(state.BaseHealth, Is.EqualTo(16));
                Assert.That(state.Kills, Is.EqualTo(expected.Item1));
                Assert.That(state.Gold, Is.EqualTo(expected.Item2));
                Assert.That(state.Tick, Is.EqualTo(expected.Item3));
                Assert.That(sim.VictoryStars, Is.EqualTo(3));
            }
            finally { Time.timeScale = previous; }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator FinalColdSlotsAndResults()
        {
            var stage = Environment.GetEnvironmentVariable("VEILWARD_FINAL_COLD");
            string output = Environment.GetEnvironmentVariable("VEILWARD_FINAL_EVENTS");
            var directory = stage is "write" or "read" ? Path.GetFullPath("TestResults/MAP3/cold") : _root;
            for (int map = 8; map <= 10; map++)
            {
                string pending = Path.Combine(directory, map + "-pending");
                string accepted = Path.Combine(directory, map + "-accepted");
                string final = Path.Combine(directory, map + "-six");
                if (stage != "read")
                {
                    foreach (var dir in new[] { pending, accepted, final })
                        Assert.That(new TutorialProgressStore(dir).TryWrite(TutorialProgress.Skipped));
                    var progress = new CampaignProgressStore(final);
                    Assert.That(progress.TryUnlockObservatory());
                    for (int i = 1; i < map; i++) Assert.That(progress.TryRecordVictory(FinalId(i), 3));
                    var source = new WaveCheckpointStore(final);
                    BattleSessionContext.SetNewGame(source, FinalId(map));
                    yield return SceneManager.LoadSceneAsync("Battle");
                    yield return null;
                    var b = Battle;
                    AssertFinalStart(b.Simulation, map, historical: true);
                    for (int wave = 1; wave <= 5; wave++)
                    {
                        b.OpeningFoxBanner.Dismiss();
                        BuyFinalTowers(b, map);
                        yield return PlayFinalReference(b, map, output);
                        yield return null;
                        if (wave == 3)
                        {
                            File.Copy(source.PrimaryPath, new WaveCheckpointStore(pending).PrimaryPath, true);
                            yield return ThroughMenu(final);
                            yield return null;
                            b = Battle;
                            Button("Blessing " + FinalChoice(map)).onClick.Invoke();
                            Button("Accept Blessing").onClick.Invoke();
                            File.Copy(source.PrimaryPath, new WaveCheckpointStore(accepted).PrimaryPath, true);
                        }
                        Assert.That(b.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
                    }
                    BuyFinalTowers(b, map);
                    if (stage == "write") continue;
                }
                yield return ThroughMenu(pending);
                Assert.That(Battle.Simulation.Blessings.ContentId, Is.EqualTo(FinalId(map)));
                Assert.That(Battle.Simulation.BlessingState, Is.EqualTo(BlessingPhase.Pending));
                Assert.That(Battle.Simulation.State.WaveIndex, Is.EqualTo(2));
                int gold = Battle.Simulation.State.Gold;
                yield return ThroughMenu(accepted);
                Assert.That(Battle.Simulation.ActiveBlessing, Is.EqualTo(FinalChoice(map)));
                Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(gold + (map == 9 ? Blessing.Gold : 0)));
                foreach (bool retry in new[] { true, false })
                {
                    string slot = Path.Combine(directory, map + (retry ? "-retry" : "-next"));
                    Directory.CreateDirectory(slot);
                    foreach (var file in Directory.GetFiles(final)) File.Copy(file, Path.Combine(slot, Path.GetFileName(file)), true);
                    yield return ThroughMenu(slot);
                    var b = Battle;
                    Assert.That(b.Simulation.State.WaveIndex, Is.EqualTo(5));
                    Assert.That(b.Simulation.ActiveBlessing, Is.EqualTo(FinalChoice(map)));
                    Assert.That(b.Simulation.Blessings.ContentId, Is.EqualTo(FinalId(map)));
                    b.OpeningFoxBanner.Dismiss();
                    yield return PlayFinalReference(b, map, output);
                    yield return null;
                    Assert.That(b.OffersNextMission, Is.EqualTo(map != 10));
                    if (map == 10)
                    {
                        Assert.That(b.CompletedCampaignStars, Is.EqualTo(30));
                        UiStrings.SetLanguage(retry ? UiLanguage.English : UiLanguage.Russian);
                        yield return null;
                        Assert.That(GameObject.Find("Result Title").GetComponent<UnityEngine.UI.Text>().text,
                            Is.EqualTo(UiStrings.Get("campaign.completed")));
                        yield return Snapshot(output, retry ? "10-result-en" : "10-result-ru");
                    }
                    var action = Button(retry ? "Retry Battle Button" : map == 10 ? "Result Menu Button" : "Next Mission Button");
                    Assert.That(action.isActiveAndEnabled && action.interactable);
                    action.onClick.Invoke();
                    yield return null;
                    yield return null;
                    if (map == 10 && !retry)
                    {
                        var view = CampaignMenuTestUi.View;
                        Assert.That(view.IsOpen && view.Node(9).IsSelected);
                        Assert.That(view.MenuStars.text, Does.Contain("30 / 30"));
                        CampaignMenuTestUi.Start(0);
                        yield return null;
                        yield return null;
                        AssertFinalStart(Battle.Simulation, 1);
                    }
                    else AssertFinalStart(Battle.Simulation, retry ? map : map + 1);
                }
            }
        }

        // Слоты для визуальной проверки сложных эпизодов, отдельно от боёв с реальной экономикой.
        private IEnumerator LoadFinalWave(int map, int wave)
        {
            yield return Load(FinalId(map));
            var b = Battle;
            b.OpeningFoxBanner.Dismiss();
            var sim = b.Simulation;
            SetPending(sim);
            Assert.That(sim.AcceptBlessing(sim.PendingBlessing, map == 8 ? Blessing.Breach : FinalChoice(map)));
            Assert.That(b.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            var cp = sim.ExportCheckpoint();
            cp.waveIndex = wave - 1;
            cp.gold = 7000;
            sim.RestoreCheckpoint(cp);
        }

        [UnityTest]
        public IEnumerator FinalArchiveStorm()
        {
            yield return LoadFinalWave(8, 5);
            var b = Battle;
            var cell = new GridCoordinate(-3,0);
            ConvertTower(cell, new GridCoordinate(-1,0), "tide", "gale", 2);
            var tower = b.Simulation.State.Towers.Single();
            Assert.That(b.UpgradeTower(tower.Id).Success);
            var effects = b.GetComponentsInChildren<ReactionEffectView>(true);
            Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            var state = b.Simulation.State;
            for (int tick = 0; tick < 500 && state.Phase == BattlePhase.Combat; tick++)
            {
                b.AdvanceFrame(1f / SimulationTiming.TicksPerSecond);
                var effect = effects.FirstOrDefault(e => e.RemainingSeconds > 0 && e.Event.Tick == state.Tick &&
                    e.Event.Kind == ReactionKind.Storm && e.HitCount > 0 &&
                    SunkenArchiveMissionPlayModeTests.IsLowerToUpperGalleryHit(e.GetHit(0)));
                if (effect == null) continue;
                var hit = effect.GetHit(0);
                Assert.That(hit.HitIndex, Is.EqualTo(1));
                Assert.That(hit.SourceTowerId, Is.EqualTo(tower.Id));
                Assert.That(hit.TargetEnemyId, Is.Not.EqualTo(effect.Event.PrimaryEnemyId));
                var from = hit.FromPosition;
                var to = hit.TargetPosition;
                TestContext.WriteLine(FormattableString.Invariant(
                    $"SA v4 wave=5 tick={hit.Tick} hop={hit.HitIndex} from={effect.Event.PrimaryEnemyId.Value}@({from.X:F3},{from.Y:F3}) to={hit.TargetEnemyId.Value}@({to.X:F3},{to.Y:F3}) hpLoss={hit.AppliedHpLoss}"));
                b.AdvanceFrame(1f / SimulationTiming.TicksPerSecond);
                b.AdvanceFrame(1f / SimulationTiming.TicksPerSecond);
                yield return CaptureFinalEvent(b, "8-storm");
                yield break;
            }
            Assert.Fail("Ожидался первый переход Грозы с нижнего участка галереи на верхний.");
        }

        private static IEnumerator CaptureFinalEvent(BattleSceneController b, string name)
        {
            var previous = Time.timeScale;
            Time.timeScale = 0;
            b.FreezePresentationClock();
            try { yield return Snapshot(Environment.GetEnvironmentVariable("VEILWARD_FINAL_EVENTS"), name); }
            finally { Time.timeScale = previous; }
        }

        [UnityTest]
        public IEnumerator FinalCrimsonSealTiming()
        {
            foreach (int cast in new[] { 125, 291, 0 })
            {
                yield return LoadFinalWave(9, 6);
                var b = Battle;
                var state = b.Simulation.State;
                foreach (int x in new[] { -2,-1,0,1,2 })
                {
                    Assert.That(b.PlaceTower(new TowerDefinitionId(x % 2 == 0 ? "gale" : "stone"), new GridCoordinate(x,0)).Success);
                    Assert.That(b.UpgradeTower(state.Towers.Last().Id).Success);
                }
                Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                for (int t = 0; t < 1400 && state.Phase == BattlePhase.Combat; t++)
                {
                    b.AdvanceFrame(1f / SimulationTiming.TicksPerSecond);
                    if (cast > 0 && state.Tick == cast)
                    {
                        var targets = state.Enemies.ToDictionary(e => e.Id, e => e.Definition.Id.Value);
                        CastFinalSeal(b, cast == 125 ? new PathPosition(-3.8f,-.5f) : new PathPosition(-3,0));
                        var hits = b.GetComponentsInChildren<AbilityEffectView>().Where(e => e.Hit.HasValue)
                            .Select(e => e.Hit.Value).OrderBy(h => h.HitIndex).ToArray();
                        var ids = hits.Select(h => targets[h.TargetEnemyId]).ToArray();
                        TestContext.WriteLine($"CG v4 cast={cast} hits={string.Join(",",ids)}");
                        Assert.That(ids, Is.Not.Empty);
                        if (cast == 125) Assert.That(ids, Is.All.EqualTo("armored-shade"));
                        else
                        {
                            Assert.That(ids, Does.Contain("swarm"));
                            Assert.That(ids, Does.Contain("flyer"));
                        }
                    }
                    if (state.Tick == 291 && cast == 125) Assert.That(b.Simulation.AbilityState.CooldownRemainingTicks, Is.Positive);
                    if (state.Tick == 295 || cast == 125 && state.Tick == 129)
                        yield return CaptureFinalEvent(b, $"9-{cast}-{state.Tick}");
                }
                Assert.That(state.Phase, Is.EqualTo(BattlePhase.Victory));
                // Контроль v4 на исходном префабе #198. У исторической расстановки v1 другие ожидания.
                var expected = cast switch { 125 => (547,9,22), 291 => (420,16,29), _ => (609,8,21) };
                Assert.That(state.Tick, Is.EqualTo(expected.Item1));
                Assert.That(state.BaseHealth, Is.EqualTo(expected.Item2));
                Assert.That(state.Kills, Is.EqualTo(expected.Item3));
                TestContext.WriteLine($"CG v4 cast={cast} tick={state.Tick} hp={state.BaseHealth} kills={state.Kills} gold={state.Gold} phase={state.Phase}");
            }
        }

        [UnityTest]
        public IEnumerator FinalOccupiedFinish()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_FINAL_EVENTS");
            if (string.IsNullOrEmpty(output)) yield return OccupiedFinish(null);
            else yield return CampaignMenuTestUi.AtGameViewSizes(aspect => OccupiedFinish(Path.Combine(output, aspect)));
        }

        private IEnumerator OccupiedFinish(string output)
        {
            foreach (int map in new[] { 9, 10 })
            {
                yield return LoadFinalWave(map, 6);
                var b = Battle;
                var sim = b.Simulation;
                // Две базовые башни оставляют живые цели для проверки вспышки между ними.
                foreach (int z in new[] { 0, map == 9 ? -2 : 2 })
                    Assert.That(b.PlaceTower(new TowerDefinitionId("gale"), new GridCoordinate(4,z)).Success);
                var previous = Time.timeScale;
                Time.timeScale = 0;
                try
                {
                    Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                    b.FreezePresentationClock();
                    b.AdvanceFrame(0);
                    bool leak = false, approach = false;
                    for (int tick = 1; tick <= 850 && sim.State.Phase == BattlePhase.Combat; tick++)
                    {
                        b.AdvanceFrame(1f / SimulationTiming.TicksPerSecond);
                        if (map == 10 && tick == 120)
                        {
                            var first = sim.State.Enemies.OrderByDescending(e => e.DistanceAlongPath).First();
                            CastFinalSeal(b, sim.Path.GetPosition(first.DistanceAlongPath));
                        }
                        if (!leak && b.SealHeart.IsLeakPulseActive)
                        {
                            leak = true;
                            Assert.That(sim.State.BaseHealth, Is.InRange(1, 15));
                            TestContext.WriteLine($"map={map} pulse={sim.State.Tick} hp={sim.State.BaseHealth}");
                            yield return Snapshot(output, map + "-occupied-leak");
                        }
                        if (map == 9 && leak) break;
                        var boss = sim.State.Enemies.FirstOrDefault(e => e.Definition.Id.Value == BossHudController.BossId);
                        if (boss == null || sim.Path.TotalLength - boss.DistanceAlongPath > .7f) continue;
                        approach = true;
                        TestContext.WriteLine($"map={map} approach={sim.State.Tick} hp={sim.State.BaseHealth}");
                        yield return Snapshot(output, "10-occupied-warden");
                        break;
                    }
                    Assert.That(leak, Is.True, $"Нет реакции Сердца на карте {map}");
                    if (map == 10) Assert.That(approach, Is.True, "Страж не вышел на настил");
                }
                finally { Time.timeScale = previous; }
            }
        }

        [UnityTest]
        public IEnumerator FinalWardenIsNotLastEnemy()
        {
            yield return LoadFinalWave(10, 6);
            var b = Battle;
            var state = b.Simulation.State;
            foreach (var cell in OpenCells(b.Simulation).Where(c => c.X < 0))
            {
                Assert.That(b.PlaceTower(new TowerDefinitionId(cell.X % 2 == 0 ? "stone" : "gale"), cell).Success);
                for (int n = 0; n < 2; n++) Assert.That(b.UpgradeTower(state.Towers.Last().Id).Success);
            }
            Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            EnemyState boss = null;
            for (int t = 0; t < 900 && state.Phase == BattlePhase.Combat; t++)
            {
                b.AdvanceFrame(1f / SimulationTiming.TicksPerSecond);
                boss ??= state.Enemies.FirstOrDefault(e => e.Definition.Id.Value == BossHudController.BossId);
                if (boss == null || boss.IsAlive) continue;
                TestContext.WriteLine($"LS v4 tick={state.Tick} remaining={state.Enemies.Count} lastSpawn={b.Simulation.Waves[5].LastSpawnTick}");
                Assert.That(state.Phase, Is.EqualTo(BattlePhase.Combat));
                Assert.That(state.Enemies.Any(e => e.IsAlive) || state.Tick < b.Simulation.Waves[5].LastSpawnTick);
                yield return CaptureFinalEvent(b, "10-warden-fell");
                yield break;
            }
            Assert.Fail("Страж не погиб в отведённое время");
        }
    }
}
#endif
