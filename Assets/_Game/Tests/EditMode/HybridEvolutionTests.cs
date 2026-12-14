using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;

namespace Veilward.Tests.EditMode
{
    public sealed class HybridEvolutionTests
    {
        private static BattleScenarioConfig Config => AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(
            "Assets/_Game/Configs/EightWaveAbilityBossV3.asset");
        private static BattleSimulation Fresh(int gold = 240)
        {
            var sim = Config.CreateSessionSimulation(Config.NewGameContentId);
            if (gold == 240) return sim;
            var checkpoint = sim.ExportCheckpoint();
            checkpoint.gold = gold;
            sim.RestoreCheckpoint(checkpoint);
            return sim;
        }

        private static TowerState Build(BattleSimulation sim, string name, int x)
        {
            var result = sim.PlaceTower(new PlaceTowerCommand(new TowerDefinitionId(name), new GridCoordinate(x, 0)));
            Assert.That(result.Success, Is.True, result.FailureReason.ToString());
            return result.Tower;
        }

        private static string Snapshot(BattleSimulation sim) => WaveCheckpointJson.Serialize(new WaveCheckpointEnvelope
            { schemaVersion = WaveCheckpointStore.SchemaFor(Config.NewGameContentId), scenarioContentId = Config.NewGameContentId, state = sim.ExportCheckpoint() }, false);

        [Test]
        public void FourSchoolsAndNoDirectHybrids()
        {
            var sim = Fresh();
            Assert.That(sim.State.Gold, Is.EqualTo(240));
            Assert.That(sim.TowerCatalog.Archetypes.Where(a => a.ShowInCatalog).Select(a => a.Id.Value),
                Is.EqualTo(new[] { "flame", "tide", "gale", "stone" }));
            var before = Snapshot(sim);
            foreach (var id in new[] { "test-tower", "steam", "storm", "wildfire", "magma", "sand" })
                Assert.That(sim.PlaceTower(new PlaceTowerCommand(new TowerDefinitionId(id), new GridCoordinate(1, 0))).Success, Is.False);
            Assert.That(sim.ChooseElement(new ChooseElementCommand("start-resonance", "gale")).Success, Is.False);
            Assert.That(Snapshot(sim), Is.EqualTo(before));
        }

        [TestCase("flame", "tide", "steam")]
        [TestCase("tide", "flame", "steam")]
        [TestCase("tide", "gale", "storm")]
        [TestCase("gale", "tide", "storm")]
        [TestCase("flame", "gale", "wildfire")]
        [TestCase("gale", "flame", "wildfire")]
        [TestCase("flame", "stone", "magma")]
        [TestCase("stone", "flame", "magma")]
        public void EquivalentPathsAndResale(string basis, string partner, string target)
        {
            for (int level = 1; level <= 3; level++)
            {
                var sim = Fresh(1000);
                var a = Build(sim, basis, -5);
                var b = Build(sim, partner, 5);
                for (int k = 1; k < level; k++) Assert.That(sim.UpgradeTower(a.Id).Success);
                var state = sim.ExportCheckpoint();
                state.towers[0].nextAttackTick = 13;
                sim.RestoreCheckpoint(state);
                a = sim.State.Towers[0];
                var before = Snapshot(sim);
                var id = new TowerDefinitionId(target);
                Assert.That(sim.TryPreviewEvolution(a.Id, id, out var offer) && offer.Available);
                Assert.That(Snapshot(sim), Is.EqualTo(before));
                var price = sim.TowerCatalog.Get(id).Levels.Take(level).Sum(d => d.Price);
                Assert.That(offer.Price, Is.EqualTo(price - a.InvestedGold));
                var receipt = sim.EvolveTower(offer);
                Assert.That(receipt.Success);
                Assert.That(receipt.Tower, Is.SameAs(a));
                Assert.That(a.Definition.Id, Is.EqualTo(id));
                Assert.That(a.NextAttackTick, Is.EqualTo(13));
                Assert.That(a.Coordinate, Is.EqualTo(new GridCoordinate(-5, 0)));
                Assert.That(a.Level, Is.EqualTo(level));
                Assert.That(sim.State.Gold, Is.EqualTo(1000 - price - b.InvestedGold));
                Assert.That(sim.State.Towers[1].Definition, Is.SameAs(b.Definition));
                var after = Snapshot(sim);
                Assert.That(sim.EvolveTower(offer).Success, Is.False);
                Assert.That(sim.TryPreviewEvolution(a.Id, b.Definition.Id, out _), Is.False);
                Assert.That(sim.TryPreviewEvolution(b.Id, id, out var locked));
                Assert.That(locked.Failure, Is.EqualTo(TowerOperationFailureReason.MissingPartner));
                Assert.That(Snapshot(sim), Is.EqualTo(after));
                Assert.That(sim.SellTower(b.Id).Success);
                for (int k = level; k < 3; k++) Assert.That(sim.UpgradeTower(a.Id).Success);
                Assert.That(sim.UpgradeTower(a.Id).Success, Is.False);
                Assert.That(a.InvestedGold, Is.EqualTo(495));
                Assert.That(sim.SellTower(a.Id).Refund, Is.EqualTo(346));
                Assert.That(sim.SellTower(a.Id).Success, Is.False);
                Assert.That(sim.State.Gold, Is.EqualTo(1000 - 149 - b.InvestedGold + b.InvestedGold * 7 / 10));
            }
        }

        [Test]
        public void RecheckPartnerPhaseLevelAndGold()
        {
            var sim = Fresh();
            var a = Build(sim, "flame", -2);
            var b = Build(sim, "tide", 2);
            var target = new TowerDefinitionId("steam");
            Assert.That(sim.TryPreviewEvolution(a.Id, target, out var offer));
            Assert.That(sim.SellTower(b.Id).Success);
            var before = Snapshot(sim);
            Assert.That(sim.EvolveTower(offer).FailureReason, Is.EqualTo(TowerOperationFailureReason.MissingPartner));
            Assert.That(Snapshot(sim), Is.EqualTo(before));
            Build(sim, "tide", 2);
            Build(sim, "gale", 1);
            Assert.That(sim.EvolveTower(offer).FailureReason, Is.EqualTo(TowerOperationFailureReason.InsufficientGold));
            Assert.That(sim.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            Assert.That(sim.EvolveTower(offer).FailureReason, Is.EqualTo(TowerOperationFailureReason.InvalidPhase));
            sim = Fresh(800);
            a = Build(sim, "flame", -2);
            Build(sim, "tide", 2);
            Assert.That(sim.TryPreviewEvolution(a.Id, target, out offer));
            Assert.That(sim.UpgradeTower(a.Id).Success);
            before = Snapshot(sim);
            Assert.That(sim.EvolveTower(offer).Success, Is.False);
            Assert.That(Snapshot(sim), Is.EqualTo(before));
        }

        [TestCase("tide", "steam", 112)]
        [TestCase("gale", "wildfire", 106)]
        [TestCase("stone", "magma", 103)]
        public void BothSlotsAndHighestStarsSurviveColdRead(string partner, string result, int expected)
        {
            var root = Path.Combine(Path.GetTempPath(), "hybrid-" + Guid.NewGuid());
            try
            {
                var store = new WaveCheckpointStore(root);
                var config = Config;
                var old = config.CreateSessionSimulation(config.PreviousContentId);
                void Save(BattleSimulation sim, string id)
                {
                    Assert.That(store.TrySave(new WaveCheckpointEnvelope { schemaVersion = WaveCheckpointStore.SchemaFor(id), scenarioContentId = id,
                        state = sim.ExportCheckpoint() }, sim.TryValidateCheckpoint, out var error, config.CreateSimulationForCheckpoint),
                        Is.True, error);
                }
                Save(old, config.PreviousContentId);
                var current = Fresh();
                var a = Build(current, "flame", -2);
                var b = Build(current, partner, 2);
                Assert.That(current.TryPreviewEvolution(a.Id, new TowerDefinitionId(result), out var proposal));
                Assert.That(current.EvolveTower(proposal).Success);
                Assert.That(current.SellTower(b.Id).Success);
                Save(current, config.NewGameContentId);
                for (int i = 0; i < 2; i++)
                {
                    var cold = new WaveCheckpointStore(root);
                    Assert.That(cold.TryLoad(config.NewGameContentId, config.CreateSimulationForCheckpoint, out var load));
                    var restored = config.CreateSimulationForCheckpoint(load.Envelope);
                    restored.RestoreCheckpoint(load.Envelope.state);
                    Assert.That(Snapshot(restored), Is.EqualTo(Snapshot(current)));
                    Assert.That(restored.State.Gold, Is.EqualTo(expected));
                    Assert.That(restored.EvolveTower(proposal).Success, Is.False);
                    load.Envelope.state.towers[0].investedGold++;
                    Assert.That(restored.TryValidateCheckpoint(load.Envelope.state, out _), Is.False);
                }
                var historicalId = "eight-wave-ability-boss-v5";
                var prior = config.CreateSessionSimulation(historicalId);
                var forged = current.ExportCheckpoint();
                Assert.That(prior.TryValidateCheckpoint(forged, out _), Is.False);
                forged.blessing = null;
                forged.elementProgression.rulesId = ElementUnlockRules.EvolutionRulesId;
                Assert.That(prior.TryValidateCheckpoint(forged, out _), Is.EqualTo(result == "steam"));
                Assert.That(WaveCheckpointCompatibility.TryNormalize(new WaveCheckpointEnvelope
                    { schemaVersion = 4, scenarioContentId = historicalId, state = forged },
                    config.NewGameContentId, out _, out _), Is.EqualTo(result == "steam"));
                File.WriteAllText(store.PrimaryPath, "{");
                Assert.That(store.TryLoad(config.NewGameContentId, config.CreateSimulationForCheckpoint, out var backup));
                Assert.That(backup.Status, Is.EqualTo(WaveCheckpointLoadStatus.LoadedBackup));
                Assert.That(backup.Envelope.scenarioContentId, Is.EqualTo(config.PreviousContentId));
                var historical = config.CreateSimulationForCheckpoint(backup.Envelope);
                historical.RestoreCheckpoint(backup.Envelope.state);
                Assert.That(historical.State.ElementProgression.PendingChoiceId, Is.EqualTo("start-resonance"));
                Save(current, config.NewGameContentId);
                Save(current, config.NewGameContentId);
                File.WriteAllText(store.PrimaryPath, "{");
                var restarted = new WaveCheckpointStore(root);
                Assert.That(restarted.TryLoad(config.NewGameContentId, config.CreateSimulationForCheckpoint, out var fallback));
                Assert.That(fallback.Status, Is.EqualTo(WaveCheckpointLoadStatus.LoadedBackup));
                var paid = config.CreateSimulationForCheckpoint(fallback.Envelope);
                paid.RestoreCheckpoint(fallback.Envelope.state);
                Assert.That(Snapshot(paid), Is.EqualTo(Snapshot(current)));
                Assert.That(paid.State.Gold, Is.EqualTo(expected));
                Assert.That(paid.EvolveTower(proposal).Success, Is.False);
                var progress = new CampaignProgressStore(root);
                Assert.That(progress.TryRecordVictory(config.PreviousContentId, 3));
                Assert.That(progress.TryRecordVictory(historicalId, 1));
                Assert.That(progress.TryRecordVictory(config.NewGameContentId, 2));
                Assert.That(progress.GetBestStars(historicalId), Is.EqualTo(1));
                Assert.That(progress.GetRewardProgress().Stars, Is.EqualTo(3));
                Assert.That(progress.TryRecordVictory("bridge-between-islands-v4", 3));
                var reopened = new CampaignProgressStore(root);
                Assert.That(reopened.GetRewardProgress(), Is.EqualTo((6, true)));
                Assert.That(reopened.GetBestStars(config.NewGameContentId), Is.EqualTo(2));
                Assert.That(reopened.GetBestStars(config.PreviousContentId), Is.EqualTo(3));
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }
    }
}
