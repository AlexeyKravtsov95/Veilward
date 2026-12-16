using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;

namespace Veilward.Tests.EditMode
{
    public sealed partial class HybridBalanceTests
    {
        private const string Pacing = "TestResults/Bal91";

        [Test]
        public void ExportCampaignPacing()
        {
            Directory.CreateDirectory(Pacing);
            using var log = File.CreateText($"{Pacing}/schedule.csv");
            using var prices = File.CreateText($"{Pacing}/prices.csv");
            prices.WriteLine("map,id,progression,ability,heart,school,prices");
            log.WriteLine("map,id,offer,after,wave,group,enemy,hp,armor,speed,leak,reward,count,first,interval,bonus,gross");
            for (int i = 0; i < Maps.Length; i++)
            {
                var config = Map(i);
                var id = config.NewGameContentId;
                var sim = config.CreateSessionSimulation(id);
                var bonus = (int)typeof(BattleSimulation).GetField("_waveCompletionBonus",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(sim);
                foreach (var a in sim.TowerCatalog.Archetypes)
                    prices.WriteLine($"{i+1},{id},{sim.State.ElementProgression.RulesId},{sim.AbilityState.AbilityId},{sim.State.BaseHealth},{a.Id.Value},{string.Join("/", a.Levels.Select(d => d.Price))}");
                var gross = sim.State.Gold;
                for (int w = 0; w < sim.Waves.Count; w++)
                {
                    var n = 0;
                    foreach (var g in sim.Waves[w].Groups)
                    {
                        var e = g.Enemy;
                        log.WriteLine(FormattableString.Invariant($"{i+1},{id},{string.Join("/", sim.Blessings.Options)},{sim.Blessings.Wave},{w+1},{++n},{e.Id.Value},{e.MaxHealth},{e.Armor},{e.Speed},{e.LeakDamage},{e.Reward},{g.Count},{g.FirstSpawnTick},{g.SpawnIntervalTicks},{bonus},{gross}"));
                    }
                    gross += sim.Waves[w].Groups.Sum(g => g.Enemy.Reward * g.Count) + bonus;
                }
            }
        }

        [Test]
        public void CampaignPacingContracts()
        {
            var releases = new HashSet<string>();
            var total = 0;
            for (int i = 0; i < Maps.Length; i++)
            {
                var config = Map(i);
                var rule = config.NewGameContentId;
                Assert.That(rule, Is.EqualTo(GridCampaign[i][..^1] + (i == 0 ? 9 : i < 3 ? 8 : 6)));
                Assert.That(releases.Add(rule));
                Assert.That(CampaignCatalog.Latest(PreviousCampaign[i]), Is.EqualTo(rule));
                Assert.That(CampaignCatalog.MissionIndex(rule), Is.EqualTo(i));
                Assert.That(CampaignCatalog.CanContinue(rule, GridCampaign[i]), Is.False);
                Assert.That(CampaignCatalog.CanContinue(GridCampaign[i], rule));
                Assert.That(CampaignCatalog.CanContinue(PreviousCampaign[i], rule));
                Assert.That(CampaignCatalog.UsesCampaignGrid(PreviousCampaign[i]), Is.False);
                Assert.That(CampaignCatalog.UsesCampaignGrid(GridCampaign[i]));
                Assert.That(CampaignCatalog.UsesCampaignGrid(rule));
                Assert.That(WaveCheckpointStore.SchemaFor(rule), Is.EqualTo(5));

                var current = config.CreateSessionSimulation(rule);
                var before = config.CreateSessionSimulation(GridCampaign[i]);
                Assert.That(Ranked(current), Is.EqualTo(Ranked(before)));
                Assert.That(current.Path.Points, Is.EqualTo(before.Path.Points));
                Assert.That(current.State.BaseHealth, Is.EqualTo(before.State.BaseHealth));
                Assert.That(current.State.Gold, Is.EqualTo(before.State.Gold));
                Assert.That(current.AbilityDefinition.CooldownTicks, Is.EqualTo(600));
                Assert.That(current.Blessings.Options, Is.EqualTo(before.Blessings.Options));
                Assert.That(current.Blessings.Wave, Is.EqualTo(i < 6 ? 4 : 5));
                Assert.That(current.Waves.Count, Is.EqualTo(i < 3 ? 8 : i < 6 ? 9 : 10));
                total += current.Waves.Count;
                var bosses = 0;
                foreach (var wave in current.Waves)
                {
                    Assert.That(wave.Schedule[0].RelativeTick, Is.Zero);
                    Assert.That(wave.Groups.Count, Is.LessThanOrEqualTo(4));
                    foreach (var g in wave.Groups)
                    {
                        if (g.Enemy.Id.Value != BossHudController.BossId) continue;
                        Assert.That(wave, Is.SameAs(current.Waves.Last()));
                        Assert.That(g.Enemy.Reward, Is.EqualTo(50));
                        bosses += g.Count;
                    }
                }
                Assert.That(bosses, Is.EqualTo(i is 0 or 1 or 2 or 5 or 9 ? 1 : 0));
                if (i == 2)
                {
                    var swarm = current.Waves[4].Groups.Single(g => g.Enemy.Id.Value == BattleScenarioConfig.SwarmId);
                    Assert.That((swarm.Count, swarm.Enemy.MaxHealth), Is.EqualTo((18,44)));
                }
            }
            Assert.That((total, CampaignCatalog.MaximumStars), Is.EqualTo((91,30)));
        }

        [Test]
        public void CampaignPacingSlots()
        {
            var stage = Environment.GetEnvironmentVariable("VEILWARD_PACING_COLD");
            var cold = stage is "write" or "read";
            var root = cold ? Path.GetFullPath($"{Pacing}/cold") : Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            try
            {
                var progress = new CampaignProgressStore(root);
                Assert.That(progress.TryUnlockObservatory());
                for (int i = 0; i < Maps.Length; i++)
                {
                    var config = Map(i);
                    foreach (var id in new[] { GridCampaign[i], config.NewGameContentId })
                    {
                        var sim = config.CreateSessionSimulation(id);
                        var plan = i == 7 ? "FTeGSSS1GS" : i == 9 ? "FTGGSSSSGS" : "GSGSGSGSGS";
                        var count = 0;
                        RunAt(sim, plan, 0, 120, TextWriter.Null, Ranked(sim).ToArray(),
                            choice: sim.Blessings.Options[0], spend: true, checkpoint: Check);
                        Assert.That(sim.VictoryStars, Is.EqualTo(3), id);
                        Assert.That(count, Is.EqualTo(5));
                        Assert.That(progress.TryRecordVictory(id, 3));
                        Assert.That(progress.TryRecordVictory(id, 2));
                        Assert.That(progress.GetBestStars(id), Is.EqualTo(3));

                        void Check(string point)
                        {
                            count++;
                            var store = new WaveCheckpointStore(Path.Combine(root, id, point));
                            var slot = new WaveCheckpointEnvelope
                                { schemaVersion = 5, scenarioContentId = id, state = sim.ExportCheckpoint() };
                            if (stage != "read")
                            {
                                for (int save = 0; save < 2; save++)
                                    Assert.That(store.TrySave(slot, sim.TryValidateCheckpoint, out var error,
                                        config.CreateSimulationForCheckpoint), Is.True, error);
                            }
                            if (stage == "write") return;
                            var restored = Load(WaveCheckpointLoadStatus.LoadedPrimary);
                            Assert.That(restored.Waves.Count, Is.EqualTo(id == GridCampaign[i] ?
                                i == 0 ? 8 : 6 : i < 3 ? 8 : i < 6 ? 9 : 10));
                            if (point == "pending")
                            {
                                var offer = restored.PendingBlessing;
                                var gold = restored.State.Gold;
                                var choice = restored.Blessings.Options[0];
                                Assert.That(restored.AcceptBlessing(offer, choice));
                                Assert.That(restored.AcceptBlessing(offer, choice), Is.False);
                                Assert.That(restored.State.Gold, Is.EqualTo(gold + (choice == Blessing.Gift ? 40 : 0)));
                            }
                            if (point == "last")
                            {
                                Assert.That(restored.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                                for (int tick = 0; tick < 60; tick++) restored.Step();
                                Assert.That(restored.State.Phase, Is.EqualTo(BattlePhase.Combat));
                                Assert.Throws<InvalidOperationException>(() => restored.ExportCheckpoint());
                                Load(WaveCheckpointLoadStatus.LoadedPrimary);
                            }
                            if (point == "victory")
                            {
                                Assert.That(restored.VictoryStars, Is.EqualTo(3));
                                restored.Step();
                                Assert.That(restored.State.Gold, Is.EqualTo(slot.state.gold));
                            }
                            var invalid = slot.state.DeepCopy();
                            invalid.waveIndex = restored.Waves.Count;
                            Assert.That(sim.TryValidateCheckpoint(invalid, out _), Is.False);
                            var bytes = File.ReadAllBytes(store.PrimaryPath);
                            try
                            {
                                File.WriteAllText(store.PrimaryPath, "{");
                                Load(WaveCheckpointLoadStatus.LoadedBackup);
                            }
                            finally { File.WriteAllBytes(store.PrimaryPath, bytes); }
                            TestContext.WriteLine($"{id} {point} wave={slot.state.waveIndex+1} gold={slot.state.gold} tick={slot.state.tick}");

                            BattleSimulation Load(WaveCheckpointLoadStatus status)
                            {
                                Assert.That(store.TryLoad(config.NewGameContentId, config.CreateSimulationForCheckpoint,
                                    out var result), Is.True, result.Error);
                                Assert.That(result.Status, Is.EqualTo(status));
                                var fresh = config.CreateSimulationForCheckpoint(result.Envelope);
                                fresh.RestoreCheckpoint(result.Envelope.state);
                                Assert.That(fresh.Blessings.ContentId, Is.EqualTo(id));
                                var actual = new WaveCheckpointEnvelope
                                    { schemaVersion = 5, scenarioContentId = id, state = fresh.ExportCheckpoint() };
                                Assert.That(WaveCheckpointJson.Serialize(actual), Is.EqualTo(WaveCheckpointJson.Serialize(slot)));
                                return fresh;
                            }
                        }
                    }
                }
                Assert.That(progress.IsBridgeUnlocked && progress.IsObservatoryUnlocked && progress.IsCampaignCompleted);
                Assert.That(progress.GetRewardProgress().Stars, Is.EqualTo(30));
            }
            finally { if (!cold && Directory.Exists(root)) Directory.Delete(root, true); }
        }
    }
}
