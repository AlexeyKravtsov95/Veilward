using System;
using System.Linq;
using NUnit.Framework;
using Veilward.Domain;
using Veilward.Infrastructure;

namespace Veilward.Tests.EditMode
{
    public sealed partial class HybridBalanceTests
    {
        private static BattleSimulation Pending(int map)
        {
            var c = Map(map);
            var s = c.CreateSessionSimulation(c.NewGameContentId);
            var cp = s.ExportCheckpoint();
            cp.phase = BattlePhase.WaveComplete;
            cp.waveIndex = s.Blessings.Wave - 1;
            cp.blessing.phase = BlessingPhase.Pending;
            s.RestoreCheckpoint(cp);
            return s;
        }

        [Test]
        public void BlessingAllReleasesRejectCrossedOffersAndStaleCommands()
        {
            for (int i = 0; i < Maps.Length; i++)
            {
                var c = Map(i);
                var old = c.CreateSessionSimulation(Hybrid2[i]);
                Assert.That(old.Blessings, Is.Null);
                var fresh = c.CreateSessionSimulation(c.NewGameContentId);
                Assert.That(fresh.Blessings.Wave, Is.EqualTo(i == 0 ? 4 : 3));
                Assert.That(fresh.BlessingState, Is.EqualTo(BlessingPhase.Before));
                Assert.That(fresh.State.Gold, Is.EqualTo(old.State.Gold));
                foreach (var id in fresh.Blessings.Options)
                {
                    var s = Pending(i);
                    var offer = s.PendingBlessing;
                    var cp = s.ExportCheckpoint();
                    var envelope = new WaveCheckpointEnvelope { schemaVersion = 5, scenarioContentId = c.NewGameContentId, state = cp };
                    var json = WaveCheckpointJson.Serialize(envelope);
                    Assert.That(WaveCheckpointJson.HasRequiredFields(json, out _));
                    Assert.That(WaveCheckpointJson.HasRequiredFields(json.Replace("\"selected\"", "\"wrong\""), out _), Is.False);
                    Assert.That(WaveCheckpointCompatibility.TryNormalize(WaveCheckpointJson.Deserialize(json),
                        c.NewGameContentId, out var saved, out _));
                    Assert.That(s.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.RejectedPendingBlessing));
                    Assert.That(s.AcceptBlessing(offer, "unknown"), Is.False);
                    Assert.That(s.AcceptBlessing(offer, new[] { Blessing.Gift, Blessing.Sight, Blessing.Seal, Blessing.Resolve }
                        .First(x => !offer.Rules.Contains(x))), Is.False);
                    foreach (var corrupt in new Action<BlessingCheckpoint>[] { b => b.wave++, b => b.contentId = Hybrid2[i],
                        b => b.options += "/pact", b => b.selected = id, b => b.phase = BlessingPhase.Accepted,
                        b => b.phase = BlessingPhase.Before })
                    {
                        envelope.state = cp.DeepCopy();
                        corrupt(envelope.state.blessing);
                        Assert.That(WaveCheckpointCompatibility.TryNormalize(envelope, c.NewGameContentId, out _, out _), Is.False);
                        Assert.Throws<ArgumentException>(() => s.RestoreCheckpoint(envelope.state));
                        Assert.That(s.PendingBlessing, Is.SameAs(offer));
                    }
                    var gold = s.State.Gold;
                    s.RestoreCheckpoint(saved.state);
                    Assert.That(s.AcceptBlessing(offer, id), Is.False);
                    var current = s.PendingBlessing;
                    Assert.That(s.AcceptBlessing(current, id));
                    Assert.That(s.AcceptBlessing(current, id), Is.False);
                    Assert.That(s.AcceptBlessing(current, current.Rules.Options[1]), Is.False);
                    Assert.That(s.State.Gold, Is.EqualTo(gold + (id == Blessing.Gift ? Blessing.Gold : 0)));
                    var accepted = s.ExportCheckpoint();
                    fresh.RestoreCheckpoint(accepted);
                    Assert.That(fresh.ActiveBlessing, Is.EqualTo(id));
                    Assert.That(fresh.State.Gold, Is.EqualTo(s.State.Gold));
                    Assert.That(fresh.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
                    Assert.That(fresh.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                    Assert.That(fresh.AcceptBlessing(current, id), Is.False);
                    fresh.RestoreCheckpoint(cp);
                    Assert.That(fresh.ActiveBlessing, Is.Null);
                    Assert.That(fresh.AbilityDefinition.Radius, Is.EqualTo(1.5f));
                }
            }
        }

        [TestCase("steam", 25, 28)]
        [TestCase("storm", 4, 5)]
        [TestCase("wildfire", 15, 17)]
        [TestCase("magma", 32, 36)]
        [TestCase("flame", 25, 25)]
        public void BlessingDirectOnly(string type, int damage, int expected)
        {
            Assert.That(Blessing.Direct(damage, Blessing.Pact, type, "shade"), Is.EqualTo(expected));
            Assert.That(Blessing.Direct(2, Blessing.Resolve, type, "rift-warden"), Is.EqualTo(3));
            Assert.That(Blessing.Direct(25, Blessing.Resolve, type, "rift-warden"), Is.EqualTo(28));
            Assert.That(Blessing.Direct(25, Blessing.Resolve, type, "shade"), Is.EqualTo(25));
        }

        [Test]
        public void BlessingRangeAppliesAcrossUpgradeEvolutionAndRestore()
        {
            var sim = Pending(0);
            var cp = sim.ExportCheckpoint();
            cp.gold = 1000;
            sim.RestoreCheckpoint(cp);
            Assert.That(sim.AcceptBlessing(sim.PendingBlessing, Blessing.Sight));
            sim.ContinueToNextWave();
            Assert.That(sim.PlaceTower(new PlaceTowerCommand(Type('F'), new GridCoordinate(-2, 0))).Success);
            Assert.That(sim.PlaceTower(new PlaceTowerCommand(Type('G'), new GridCoordinate(-1, 0))).Success);
            var tower = sim.State.Towers[0];
            Check();
            Assert.That(sim.UpgradeTower(tower.Id).Success);
            Check();
            Assert.That(sim.TryPreviewEvolution(tower.Id, Type('W'), out var proposal));
            Assert.That(sim.EvolveTower(proposal).Success);
            Check();
            Assert.That(tower.InvestedGold, Is.EqualTo(275));
            sim.RestoreCheckpoint(sim.ExportCheckpoint());
            tower = sim.State.Towers[0];
            Check();
            void Check()
            {
                var level = sim.TowerCatalog.Get(tower.Definition.Id).Levels[tower.Level - 1];
                Assert.That(sim.AttackRange(tower.Definition), Is.EqualTo(level.Range + .2f));
                Assert.That(tower.Definition, Is.SameAs(level));
            }
        }

        [Test]
        public void BlessingSealPreservesCooldownAndDamage()
        {
            var s = Pending(1);
            var cp = s.ExportCheckpoint();
            cp.ability = new AbilityCheckpoint("rift-seal-v1", "rift-seal", 200, 2);
            s.RestoreCheckpoint(cp);
            Assert.That(s.AcceptBlessing(s.PendingBlessing, Blessing.Seal));
            s.RestoreCheckpoint(s.ExportCheckpoint());
            Assert.That(s.AbilityDefinition.Radius, Is.EqualTo(1.8f).Within(.00001));
            Assert.That(s.AbilityDefinition.Damage, Is.EqualTo(AbilityDefinition.RiftSeal.Damage));
            Assert.That(s.AbilityState.CooldownRemainingTicks, Is.EqualTo(200));
        }
    }
}
