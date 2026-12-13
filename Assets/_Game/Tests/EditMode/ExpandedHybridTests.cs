using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using Veilward.Domain;
using Veilward.Presentation;
using static Veilward.Tests.EditMode.BattleReactionTests;

namespace Veilward.Tests.EditMode
{
    public sealed class ExpandedHybridTests
    {
        private static BattleSimulation Latest()
        {
            var c = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>("Assets/_Game/Configs/EightWaveAbilityBossV3.asset");
            return c.CreateSessionSimulation(c.NewGameContentId);
        }

        private static TowerDefinition Level(string name, int index = 0) =>
            Latest().TowerCatalog.Get(new TowerDefinitionId(name)).Levels[index];

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(3)]
        public void WildfireUsesStableNearestTwoEvenOnLethal(int count)
        {
            var sim = Create(new[] { Level("wildfire") }, hp: 10, gold: 110);
            Place(sim, "wildfire", 4);
            sim.StartWave();
            sim.State.Enemies[0].Advance(5);
            for (int id = count + 1; id >= 2; id--) Add(sim, id, 3.5f, hp: 5);
            var outside = Add(sim, 9, 3.49f);
            sim.Step();
            var shot = sim.AttackEvents.Single();
            Assert.That(shot.WasLethal);
            Assert.That(shot.FirstSpread.Id.Value, Is.EqualTo(count > 0 ? 2 : 0));
            Assert.That(shot.SecondSpread.Id.Value, Is.EqualTo(count > 1 ? 3 : 0));
            Assert.That(sim.State.Kills, Is.EqualTo(1));
            StepTo(sim, 17);
            Assert.That(sim.State.Kills, Is.EqualTo(1 + System.Math.Min(count, 2)));
            Assert.That(sim.State.Gold, Is.EqualTo(5 * sim.State.Kills));
            Assert.That(outside.Burn, Is.Null);
            Assert.That(sim.ReactionEvents, Is.Empty);
        }

        [Test]
        public void WildfireAndFlameShareScheduleButOnlyFlamePrimesSteam()
        {
            var sim = Create(new[] { Level("wildfire"), Tower("wet", StatusKind.Wet, fireRate: 30) }, gold: 110);
            Place(sim, "wildfire", 4);
            Place(sim, "wet", 3);
            sim.StartWave();
            var enemy = sim.State.Enemies[0];
            enemy.Advance(5);
            sim.Step();
            Assert.That(sim.ReactionEvents, Is.Empty);
            Assert.That(enemy.Burn.NextDamageTick, Is.EqualTo(16));
            enemy.ApplyStatus(new StatusEffectDefinition(StatusKind.Burn, 3, 5, 15), new TowerId(3), 1);
            sim.Step();
            Assert.That(sim.ReactionEvents.Single().Kind, Is.EqualTo(ReactionKind.Steam));
            StepTo(sim, 25);
            Assert.That(enemy.FlameTicks, Is.Zero);
            Assert.That(enemy.Burn.Power, Is.EqualTo(5));
            Assert.That(enemy.Burn.NextDamageTick, Is.EqualTo(31));
            Assert.That(enemy.Burn.RemainingTicks, Is.EqualTo(60));
            StepTo(sim, 63);
            Assert.That(sim.ReactionEvents.Count, Is.EqualTo(1));
        }

        [TestCase(0)]
        [TestCase(5)]
        [TestCase(12)]
        public void FractureBeforeAlliedHitCrackAndPierce(int armor)
        {
            var sim = Create(new[] { Level("magma"), Tower("ally", null, 20, penetration: 2) }, armor: armor, gold: 220);
            Place(sim, "magma", 4);
            Place(sim, "magma", 5);
            Place(sim, "ally", 6);
            sim.StartWave();
            var e = sim.State.Enemies[0];
            e.Advance(5);
            Status(e, StatusKind.Crack, power: 2);
            sim.Step();
            Assert.That(sim.DamageEvents[0].AppliedHpLoss, Is.EqualTo(32 - System.Math.Max(0, armor - 2)));
            Assert.That(e.EffectiveArmor, Is.EqualTo(System.Math.Max(0, armor - 5)));
            Assert.That(sim.DamageEvents[2].AppliedHpLoss, Is.EqualTo(20 - System.Math.Max(0, armor - 7)));
            Assert.That(e.Fracture.Power, Is.EqualTo(3));
            e.ApplyStatus(Level("magma", 2).StatusEffect, new TowerId(7), 1);
            e.AdvanceStatusTimers();
            e.ApplyStatus(Level("magma").StatusEffect, new TowerId(8), 2);
            Assert.That(e.Fracture.Power, Is.EqualTo(5));
            Assert.That(e.Fracture.RemainingTicks, Is.EqualTo(60));
            for (int i = 0; i < 60; i++) e.AdvanceStatusTimers();
            Assert.That(e.Fracture, Is.Null);
            Assert.That(e.EffectiveArmor, Is.EqualTo(System.Math.Max(0, armor - 2)));
            Assert.That(sim.ReactionEvents, Is.Empty);
        }

        [TestCase("armored-shade")]
        [TestCase("rift-warden")]
        public void StoneAfterMagmaOnBridgeEnemies(string name)
        {
            var c = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>("Assets/_Game/Configs/BridgeBetweenIslandsV2.asset");
            var source = c.CreateSessionSimulation(c.NewGameContentId);
            var enemy = source.Waves.SelectMany(w => w.Schedule).First(s => s.Enemy.Id.Value == name).Enemy;
            var magma = Level("magma");
            var stone = Level("stone");
            var stub = Create(new[] { magma, stone });
            var sim = new BattleSimulation(stub.Grid.Map, stub.Path, new[] { new WaveDefinition(enemy, 1, 0, 1) },
                stub.TowerCatalog, 20, 240, 0, source.ReactionCatalog);
            Place(sim, "magma", 4);
            Place(sim, "stone", 5);
            sim.StartWave();
            var target = sim.State.Enemies.Single();
            target.Advance(5);
            sim.Step();
            int reduced = enemy.Armor - magma.StatusEffect.Power;
            Assert.That(sim.DamageEvents[0].AppliedHpLoss, Is.EqualTo(magma.Damage - enemy.Armor));
            Assert.That(sim.DamageEvents[1].AppliedHpLoss, Is.EqualTo(stone.Damage - System.Math.Max(0, reduced - stone.ArmorPenetration)));
            Assert.That(target.EffectiveArmor, Is.EqualTo(System.Math.Max(0, reduced - stone.StatusEffect.Power)));
            Assert.That(sim.ReactionEvents, Is.Empty);
        }

        [Test]
        public void LethalMagmaDoesNotApplyFracture()
        {
            var sim = Create(new[] { Level("magma") }, hp: 10, gold: 110);
            Place(sim, "magma", 4);
            sim.StartWave();
            var enemy = sim.State.Enemies.Single();
            enemy.Advance(5);
            sim.Step();
            Assert.That(enemy.Fracture, Is.Null);
            Assert.That(sim.State.Kills, Is.EqualTo(1));
            Assert.That(sim.AttackEvents.Single().WasLethal);
        }

        [Test]
        public void ReplacingPartnerOrRestoringInvalidatesOffer()
        {
            var sim = Latest();
            var cp = sim.ExportCheckpoint();
            cp.gold = 1000;
            sim.RestoreCheckpoint(cp);
            var flame = new PlaceTowerCommand(new TowerDefinitionId("flame"), new GridCoordinate(-2, 0));
            var gale = new PlaceTowerCommand(new TowerDefinitionId("gale"), new GridCoordinate(2, 0));
            var tower = sim.PlaceTower(flame).Tower;
            var partner = sim.PlaceTower(gale).Tower;
            var id = new TowerDefinitionId("wildfire");
            Assert.That(sim.TryPreviewEvolution(tower.Id, id, out var offer));
            Assert.That(sim.SellTower(partner.Id).Success && sim.PlaceTower(gale).Success);
            var gold = sim.State.Gold;
            Assert.That(sim.EvolveTower(offer).Success, Is.False);
            Assert.That(sim.TryPreviewEvolution(tower.Id, id, out offer));
            sim.RestoreCheckpoint(sim.ExportCheckpoint());
            Assert.That(sim.EvolveTower(offer).Success, Is.False);
            Assert.That(sim.State.Gold, Is.EqualTo(gold));
        }

        [Test]
        public void EqualBudgetMatchedTargets()
        {
            Directory.CreateDirectory("TestResults/HYBRID.2/measure");
            using var log = File.CreateText("TestResults/HYBRID.2/measure/targets.csv");
            log.WriteLine("family,count,armor,spent,damage,ally,firstKill,firstLeak,endTick,hp,gold");
            var source = Latest();
            foreach (var count in new[] { 1, 8 })
            foreach (var armor in new[] { 0, 5, 10 })
            foreach (var name in new[] { "wildfire", "magma", "steam", "storm", "unbroken" })
            {
                var tower = name == "unbroken" ? new TowerDefinition(new TowerDefinitionId(name), 110, 3, 1, 32) : Level(name);
                var ally = Level("gale");
                var enemy = new EnemyDefinition(new EnemyDefinitionId("probe"), count == 1 ? 600 : 110, 1, 1, 5, armor);
                var catalog = new TowerCatalog(new[] { TowerArchetypeDefinition.CreateCompatibility(new[] { tower }),
                    TowerArchetypeDefinition.CreateCompatibility(new[] { ally }) });
                var sim = new BattleSimulation(source.Grid.Map, source.Path, new[] { new WaveDefinition(enemy, count, 0, 9) },
                    catalog, 20, 240, 20, source.ReactionCatalog);
                Assert.That(sim.PlaceTower(new PlaceTowerCommand(tower.Id, new GridCoordinate(-2, 0))).Success);
                Assert.That(sim.PlaceTower(new PlaceTowerCommand(ally.Id, new GridCoordinate(-1, 0))).Success);
                var state = sim.State;
                var spent = 240 - state.Gold;
                Assert.That(spent, Is.EqualTo(190));
                sim.StartWave();
                long firstKill = 0, leak = 0;
                while (state.Phase == BattlePhase.Combat && state.Tick < 3000)
                {
                    sim.Step();
                    if (state.Kills > 0 && firstKill == 0) firstKill = state.Tick;
                    if (state.BaseHealth < 20 && leak == 0) leak = state.Tick;
                }
                Assert.That(state.Phase, Is.Not.EqualTo(BattlePhase.Combat));
                int Loss(int id) => sim.DamageEvents.Where(d => d.SourceTowerId.Value == id).Sum(d => d.AppliedHpLoss);
                log.WriteLine($"{name},{count},{armor},{spent},{Loss(1)},{Loss(2)},{firstKill},{leak},{state.Tick},{state.BaseHealth},{state.Gold}");
            }
        }
    }
}
