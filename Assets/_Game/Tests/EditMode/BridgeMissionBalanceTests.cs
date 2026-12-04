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
        [TestCase("crossing", 2f, 4, BattlePhase.Defeat)]
        [TestCase("heart", 10.4f, 7, BattlePhase.Victory)]
        public void FinalWave_ReplaysWithAndWithoutSeal(string layout, float castDistance, int winningHeart,
            BattlePhase phaseWithoutSeal)
        {
            var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(
                "Assets/_Game/Configs/BridgeBetweenIslands.asset");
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
