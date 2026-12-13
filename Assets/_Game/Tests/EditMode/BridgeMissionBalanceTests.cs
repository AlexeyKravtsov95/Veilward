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

        [Test]
        public void FlyerComparison_ReplacesThreeShadeSlotsAndUsesCampaignRoute()
        {
            var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(ConfigPath + "V2.asset");
            var campaign = config.CreateSessionSimulation(config.PreviousContentId);
            var original = config.CreateBridgeFlyerComparison(hasFlyers: false);
            var trial = config.CreateBridgeFlyerComparison(hasFlyers: true);
            Assert.That(trial.Path.Points, Is.EqualTo(campaign.Path.Points));
            Assert.That(trial.Waves.Count, Is.EqualTo(campaign.Waves.Count));
            for (var index = 0; index < campaign.Waves.Count; index++)
            {
                var schedule = campaign.Waves[index].Schedule.Select(Spawn).ToArray();
                Assert.That(original.Waves[index].Schedule.Select(Spawn), Is.EqualTo(schedule));
                if (index == 3)
                {
                    Assert.That(schedule.Where(spawn => spawn.Id == "armored-shade").Select(spawn => spawn.Tick),
                        Is.EqualTo(new[] { 0L, 124L }));
                    foreach (var slot in new[] { 48L, 106L, 164L })
                    {
                        var position = System.Array.FindIndex(schedule, spawn => spawn.Tick == slot && spawn.Id == "shade");
                        Assert.That(position, Is.GreaterThanOrEqualTo(0));
                        schedule[position] = (slot, BattleScenarioConfig.FlyerId, 50, 3.6f, 0,
                            schedule[position].Leak, schedule[position].Reward);
                    }
                }
                Assert.That(trial.Waves[index].Schedule.Select(Spawn), Is.EqualTo(schedule), $"Wave {index + 1}");
            }
            Assert.That(BridgeFlyerPlaytest.Parse("flyer-v1"), Is.Null);
        }

        [Test]
        public void MistTerraces_IntroducesTheSharedFlyerOnWaveThreeAndMixesLateWaves()
        {
            var bridgeConfig = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(ConfigPath + "V2.asset");
            var bridge = bridgeConfig.CreateSessionSimulation(bridgeConfig.PreviousContentId);
            Assert.That(bridge.Waves.SelectMany(wave => wave.Schedule).Any(IsFlyer), Is.False);
            var comparison = bridgeConfig.CreateBridgeFlyerComparison(hasFlyers: true);
            var reference = comparison.Waves[3].Schedule.First(IsFlyer).Enemy;
            var terraces = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>("Assets/_Game/Configs/MistTerraces.asset")
                .CreateSimulation();
            Assert.That(terraces.Waves.Count, Is.EqualTo(6));
            Assert.That(terraces.Waves.Select(wave => wave.Schedule.Count(IsFlyer)), Is.EqualTo(new[] { 0, 0, 3, 4, 5, 6 }));
            Assert.That(terraces.Waves.Take(3).SelectMany(wave => wave.Schedule).Any(spawn => spawn.Enemy.Armor > 0),
                Is.False);
            foreach (var wave in terraces.Waves.Skip(3))
                Assert.That(wave.Schedule.Any(spawn => spawn.Enemy.Id.Value == BattleScenarioConfig.ArmoredShadeId),
                    Is.True);
            var flyer = terraces.Waves[2].Schedule.First(IsFlyer).Enemy;
            Assert.That((flyer.MaxHealth, flyer.Speed, flyer.Armor, flyer.LeakDamage, flyer.Reward),
                Is.EqualTo((reference.MaxHealth, reference.Speed, reference.Armor, reference.LeakDamage, reference.Reward)));
        }

        [TestCase("BridgeBetweenIslandsV2", 3, -5, -1)]
        [TestCase("MistTerraces", 2, -5, 0)]
        public void EachTowerArchetypeCanHitAFlyer(string configName, int waveIndex, int x, int y)
        {
            var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>($"Assets/_Game/Configs/{configName}.asset");
            var mission = configName == "MistTerraces" ? config.CreateSimulation() :
                config.CreateBridgeFlyerComparison(hasFlyers: true);
            var flyer = mission.Waves[waveIndex].Schedule.First(IsFlyer).Enemy;
            foreach (var archetype in mission.TowerCatalog.Archetypes)
            {
                var simulation = new BattleSimulation(mission.Grid.Map, mission.Path,
                    new WaveDefinition(flyer, 1, 0, 1), mission.TowerCatalog, 12, 1000, mission.ReactionCatalog);
                Assert.That(simulation.PlaceTower(new PlaceTowerCommand(archetype.Id, new GridCoordinate(x, y))).Success,
                    Is.True, archetype.Id.Value);
                Assert.That(simulation.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                var hit = simulation.AttackEvents.Any(attack => attack.Damage > 0);
                for (var tick = 0; tick < 30 && !hit; tick++)
                {
                    simulation.Step();
                    hit = simulation.AttackEvents.Any(attack => attack.Damage > 0);
                }
                Assert.That(hit, Is.True, archetype.Id.Value);
            }
        }

        private static bool IsFlyer(WaveSpawn spawn) => spawn.Enemy.Id.Value == BattleScenarioConfig.FlyerId;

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
