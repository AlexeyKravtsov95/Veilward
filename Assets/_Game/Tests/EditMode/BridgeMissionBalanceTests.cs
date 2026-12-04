using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;

namespace Veilward.Tests.EditMode
{
    public sealed class BridgeMissionBalanceTests
    {
        private const string ConfigPath = "Assets/_Game/Configs/BridgeBetweenIslands";

        [Test]
        public void CurrentRules_ChangeOnlyWavesFourAndFive()
        {
            var previous = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(ConfigPath + ".asset").CreateSimulation();
            var current = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(ConfigPath + "V2.asset").CreateSimulation();

            Assert.That(current.State.Gold, Is.EqualTo(previous.State.Gold));
            Assert.That(current.State.BaseHealth, Is.EqualTo(previous.State.BaseHealth));
            Assert.That(current.Path.Points, Is.EqualTo(previous.Path.Points));
            Assert.That(current.Waves.Count, Is.EqualTo(6));
            foreach (var index in new[] { 0, 1, 2, 5 })
                Assert.That(current.Waves[index].Schedule.Select(Spawn), Is.EqualTo(previous.Waves[index].Schedule.Select(Spawn)));

            Assert.That(current.Waves[3].Groups.Select(Group), Is.EqualTo(new[]
            {
                ("armored-shade", 2, 0, 124, 140, .82f, 8, 2, 9),
                ("shade", 5, 48, 29, 100, 1.25f, 0, 1, 9)
            }));
            Assert.That(current.Waves[4].Groups.Select(Group), Is.EqualTo(new[]
            {
                ("armored-shade", 3, 0, 92, 140, .82f, 8, 2, 9),
                ("shade", 10, 18, 24, 100, 1.65f, 0, 1, 9)
            }));
        }

        private static (long Tick, string Id, int Hp, float Speed, int Armor, int Leak, int Reward) Spawn(WaveSpawn spawn) =>
            (spawn.RelativeTick, spawn.Enemy.Id.Value, spawn.Enemy.MaxHealth, spawn.Enemy.Speed,
                spawn.Enemy.Armor, spawn.Enemy.LeakDamage, spawn.Enemy.Reward);

        private static (string Id, int Count, int First, int Interval, int Hp, float Speed, int Armor, int Leak, int Reward)
            Group(WaveSpawnGroup group) =>
            (group.Enemy.Id.Value, group.Count, group.FirstSpawnTick, group.SpawnIntervalTicks, group.Enemy.MaxHealth,
                group.Enemy.Speed, group.Enemy.Armor, group.Enemy.LeakDamage, group.Enemy.Reward);

        [TestCase("crossing", 2f, 4, BattlePhase.Defeat)]
        [TestCase("heart", 10.4f, 7, BattlePhase.Victory)]
        public void FinalWave_ReplaysWithAndWithoutSeal(string layout, float castDistance, int winningHeart,
            BattlePhase phaseWithoutSeal)
        {
            var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(ConfigPath + "V2.asset");
            var checkpoint = WaveCheckpointJson.Deserialize(
                File.ReadAllText($"Docs/review/BRIDGE/{layout}-wave-6-preparation.json"));
            Assert.That(checkpoint.state.waveIndex, Is.EqualTo(5));

            foreach (var useSeal in new[] { false, true })
            {
                var sim = config.CreateSimulationForCheckpoint(checkpoint);
                sim.RestoreCheckpoint(checkpoint.state);
                Assert.That(sim.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                var cast = false;
                var wardenHp = 0;
                for (var i = 0; i < 1300 && sim.State.Phase == BattlePhase.Combat; i++)
                {
                    var warden = sim.State.Enemies.FirstOrDefault(e => e.Definition.Id.Value == "rift-warden");
                    if (warden != null)
                    {
                        wardenHp = warden.Health;
                        if (useSeal && !cast && warden.DistanceAlongPath >= castDistance)
                        {
                            var result = sim.CastAbility(new CastAbilityCommand(AbilityDefinitionId.RiftSeal,
                                sim.Path.GetPosition(warden.DistanceAlongPath), sim.State.WaveIndex,
                                sim.State.Tick, sim.AbilityState.NextCastSequence));
                            Assert.That(result.Succeeded, Is.True);
                            cast = true;
                        }
                    }
                    sim.Step();
                }

                var elapsed = sim.State.Tick - checkpoint.state.tick;
                TestContext.WriteLine($"{layout}, Seal: {useSeal}, result: {sim.State.Phase}, ticks: {elapsed}, " +
                                      $"Heart: {sim.State.BaseHealth}, last observed Warden HP: {wardenHp}");
                Assert.That(cast, Is.EqualTo(useSeal));
                var phase = useSeal ? BattlePhase.Victory : phaseWithoutSeal;
                Assert.That(sim.State.Phase, Is.EqualTo(phase));
                Assert.That(sim.State.BaseHealth, Is.EqualTo(phase == BattlePhase.Victory ? winningHeart : 0));
                Assert.That(sim.TryValidateCheckpoint(sim.ExportCheckpoint(), out var error), Is.True, error);
            }
        }
    }
}
