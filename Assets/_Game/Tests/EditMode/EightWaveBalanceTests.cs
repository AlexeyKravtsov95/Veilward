using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;
using Veilward.Tests.Shared;

namespace Veilward.Tests.EditMode
{
    public sealed class EightWaveBalanceTests
    {
        private const string InputDirectory = "Docs/review/BALANCE.1/inputs";
        private const string OutputDirectory = "TestResults/BALANCE.1";
        internal const string ProductionPath = "Assets/_Game/Configs/EightWaveAbilityBossV3.asset";

        internal static BattleScenarioConfig ProductionConfig() =>
            AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(ProductionPath);

        [TestCase("flame", "novice")]
        [TestCase("gale", "novice")]
        [TestCase("flame", "experienced")]
        [TestCase("gale", "experienced")]
        [TestCase("flame", "neighbor")]
        [TestCase("gale", "neighbor")]
        public void ReplayMatchedRoutes(string start, string strategy)
        {
            var baseline = AbilityBossReplayTests.Config();
            var current = ProductionConfig();
            Assert.That(baseline.ScenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.BalancedAbilityBossContentId));
            Assert.That(current.ScenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.ProductionAbilityBossContentId));

            var original = Repeat(baseline, start, strategy, "baseline");
            var tuned = Repeat(current, start, strategy, "production");
            Assert.That(original.report.enemies.Any(enemy => enemy.leaked), Is.True);

            if (strategy == "novice")
            {
                Assert.That(original.sim.State.Phase, Is.EqualTo(BattlePhase.Defeat));
                Assert.That(tuned.sim.State.Phase, Is.EqualTo(BattlePhase.Defeat));
            }
            else
            {
                Assert.That(tuned.sim.State.Phase, Is.EqualTo(BattlePhase.Victory));
                Assert.That(tuned.report.waves.Count, Is.EqualTo(8));
                Assert.That(tuned.report.enemies.Count, Is.EqualTo(68));
                Assert.That(tuned.report.enemies.All(enemy => enemy.lethal && !enemy.leaked), Is.True);
                Assert.That(tuned.report.abilityApplied, Is.GreaterThan(0));
            }
        }

        [TestCase("flame", "novice")]
        [TestCase("gale", "novice")]
        [TestCase("flame", "experienced")]
        [TestCase("gale", "experienced")]
        [TestCase("flame", "neighbor")]
        [TestCase("gale", "neighbor")]
        [TestCase("flame", "coverage")]
        [TestCase("gale", "coverage")]
        public void UpgradeBalance_ReplaysBeforeAndAfter(string start, string strategy)
        {
            var config = ProductionConfig();
            foreach (var id in new[] { config.ScenarioContentId, config.PreviousContentId })
            {
                var run = Repeat(config, start, strategy, $"upgrades/{id}", id);
                if (strategy == "novice")
                {
                    Assert.That(run.sim.State.Phase, Is.EqualTo(BattlePhase.Defeat));
                    Assert.That(run.report.enemies.Any(enemy => enemy.leaked), Is.True);
                    continue;
                }

                Assert.That(run.sim.State.Phase, Is.EqualTo(BattlePhase.Victory));
                Assert.That(run.report.bossKills, Is.EqualTo(1));
                if (strategy == "coverage")
                {
                    Assert.That(run.report.abilityKills, Is.GreaterThan(0));
                    Assert.That(run.report.cells.All(cell => cell.applied > 0), Is.True);
                }
                else
                {
                    Assert.That(run.report.enemies.Count, Is.EqualTo(68));
                    Assert.That(run.report.enemies.All(enemy => enemy.lethal && !enemy.leaked), Is.True);
                }
            }
        }

        [TestCase("buy-second")]
        [TestCase("buy-upgrade")]
        public void UpgradeBalance_CompareSameWaveSixBudget(string strategy)
        {
            var config = ProductionConfig();
            foreach (var id in new[] { config.ScenarioContentId, config.PreviousContentId })
            {
                var run = Repeat(config, "flame", strategy, $"upgrades/{id}", id);
                Assert.That(run.report.waves.Count, Is.EqualTo(8));
                Assert.That(run.sim.State.Phase, Is.EqualTo(BattlePhase.Victory));
            }
        }

        [TestCase("flame")]
        [TestCase("gale")]
        public void ReplayHistoricalCoverageControl(string start)
        {
            var run = Repeat(AbilityBossReplayTests.Config(), start, "optimized", "baseline");
            Assert.That(run.sim.State.Phase, Is.EqualTo(BattlePhase.Victory));
            Assert.That(run.report.bossKills, Is.EqualTo(1));
            Assert.That(run.report.cells.All(cell => cell.applied > 0), Is.True);
        }

        [TestCase("flame")]
        [TestCase("gale")]
        public void Reg214_ProductionCoverageSurvivesOpeningBalance(string start)
        {
            var run = Repeat(ProductionConfig(), start, "coverage", "production");
            Assert.That(run.sim.State.Phase, Is.EqualTo(BattlePhase.Victory));
            Assert.That(run.report.bossKills, Is.EqualTo(1));
            Assert.That(run.report.abilityApplied, Is.GreaterThan(0));
            Assert.That(run.report.abilityKills, Is.GreaterThan(0));
            Assert.That(run.report.cells.All(cell => cell.applied > 0), Is.True);
        }

        [TestCase("flame", 45)]
        [TestCase("flame", 60)]
        [TestCase("gale", 130)]
        [TestCase("gale", 145)]
        [TestCase("gale", 175)]
        [TestCase("gale", 190)]
        public void ExperiencedRouteSurvivesOpeningCastWindow(string start, int delay)
        {
            var run = new AbilityBossTrace.Run(ProductionConfig().CreateSimulation(), LoadScript(start, "experienced"));
            PlayWithBudget(run, delay);
            AbilityBossTrace.Write($"{OutputDirectory}/timing/{start}-{delay}", run);

            Assert.That(run.sim.State.Phase, Is.EqualTo(BattlePhase.Victory));
            Assert.That(run.report.enemies.All(enemy => enemy.lethal && !enemy.leaked), Is.True);
        }

        [Test]
        public void ProducedScenarioChangesOnlyOpeningEnemySpeed()
        {
            var before = AbilityBossReplayTests.Config().CreateSimulation();
            var after = ProductionConfig().CreateSimulation();
            Assert.That(AbilityBossTrace.Wire(after), Is.EqualTo(AbilityBossTrace.Wire(before)));
            Assert.That(after.AbilityDefinition, Is.SameAs(before.AbilityDefinition));
            Assert.That(after.Waves.Count, Is.EqualTo(before.Waves.Count));
            for (var wave = 0; wave < before.Waves.Count; wave++)
            {
                var oldSpawns = before.Waves[wave].Schedule;
                var newSpawns = after.Waves[wave].Schedule;
                Assert.That(newSpawns.Count, Is.EqualTo(oldSpawns.Count));
                for (var i = 0; i < oldSpawns.Count; i++)
                {
                    var previous = oldSpawns[i];
                    var current = newSpawns[i];
                    Assert.That(current.RelativeTick, Is.EqualTo(previous.RelativeTick));
                    Assert.That(current.Enemy.Id, Is.EqualTo(previous.Enemy.Id));
                    Assert.That(current.Enemy.MaxHealth, Is.EqualTo(previous.Enemy.MaxHealth));
                    Assert.That(current.Enemy.Armor, Is.EqualTo(previous.Enemy.Armor));
                    Assert.That(current.Enemy.Reward, Is.EqualTo(previous.Enemy.Reward));
                    Assert.That(current.Enemy.LeakDamage, Is.EqualTo(previous.Enemy.LeakDamage));
                    Assert.That(current.Enemy.Speed, Is.EqualTo(wave < 3 ? 0.9f : wave == 3 ? 1.2f : previous.Enemy.Speed));
                }
            }
        }

        private static AbilityBossTrace.Run Repeat(BattleScenarioConfig config, string start, string strategy, string version, string contentId = null)
        {
            var script = LoadScript(start, strategy);
            var first = Replay(config, script, strategy, contentId);
            var second = Replay(config, LoadScript(start, strategy), strategy, contentId);
            AbilityBossTrace.Write($"{OutputDirectory}/{version}/{start}-{strategy}", first);
            Assert.That(second.trace, Is.EqualTo(first.trace));
            return first;
        }

        private static AbilityBossTrace.Run Replay(BattleScenarioConfig config, BossMissionScript script, string strategy, string contentId)
        {
            var run = new AbilityBossTrace.Run(config.CreateSessionSimulation(contentId ?? config.ScenarioContentId), script);
            if (strategy == "optimized" || strategy == "coverage")
                run.Play();
            else
                PlayWithBudget(run);

            return run;
        }

        private static void PlayWithBudget(AbilityBossTrace.Run run, int? openingDelay = null)
        {
            var sim = run.sim;
            var script = run.script;
            run.Choose(script.start);
            while (sim.State.Phase == BattlePhase.Preparation)
            {
                var wave = sim.State.WaveIndex + 1;
                foreach (var command in script.commands.Where(command => command.wave == wave))
                {
                    var levels = sim.TowerCatalog.Get(new TowerDefinitionId(command.type)).Levels;
                    var level = command.op == "upgrade"
                        ? sim.State.Towers.Single(tower => tower.Id.Value == command.id).Level
                        : 0;
                    if (sim.State.Gold >= levels[level].Price)
                        run.Execute(command);
                    else
                        run.Capture($"Skipped {command.op} {command.type} #{command.id} price={levels[level].Price}");
                }

                run.Start();
                var castDelay = script.casts == null && wave <= 3
                    ? openingDelay ?? (script.start == "gale" ? 160 : 0)
                    : 0;
                while (sim.State.Phase == BattlePhase.Combat && sim.WaveElapsedTicks < 2000)
                {
                    if (sim.WaveElapsedTicks >= castDelay && script.TryCenter(sim, out var center))
                        run.Cast(center);
                    if (sim.State.Phase == BattlePhase.Combat)
                        run.Step();
                }

                Assert.That(sim.State.Phase, Is.Not.EqualTo(BattlePhase.Combat));
                run.FinishWave();
                if (sim.State.Phase != BattlePhase.WaveComplete)
                    break;
                if (sim.State.ElementProgression.HasPendingChoice)
                    run.Choose(wave == 3 ? script.after3 : script.after6);
                Assert.That(sim.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
                run.Capture("Next");
            }
            run.report.outcome = sim.State.Phase.ToString();
        }

        private static BossMissionScript LoadScript(string start, string strategy)
        {
            if (strategy == "optimized")
                return AbilityBossTrace.Load(start);
            if (strategy == "coverage")
            {
                var coverage = AbilityBossTrace.Load(start);
                coverage.casts = null;
                coverage.threshold = 160;
                coverage.bossDelay = 100;
                return coverage;
            }

            var route = strategy == "neighbor" || strategy.StartsWith("buy-", System.StringComparison.Ordinal)
                ? "experienced" : strategy;
            var script = JsonUtility.FromJson<BossMissionScript>(
                File.ReadAllText($"{InputDirectory}/{start}-{route}.commands.json"));
            if (strategy == "neighbor")
                script.commands[0].x--;
            if (strategy == "buy-upgrade" || strategy == "buy-second")
            {
                // Один и тот же бюджет перед W6. Меняем только покупку на этой волне.
                var index = System.Array.FindIndex(script.commands, command => command.wave == 6);
                script.commands[index] = strategy == "buy-upgrade"
                    ? new BossMissionCommand { wave = 6, op = "upgrade", type = "flame", id = 1 }
                    : new BossMissionCommand { wave = 6, op = "place", type = "flame", x = 2, y = 0 };
            }

            return script;
        }
    }
}
