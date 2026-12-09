using System;
using System.IO;
using Veilward.Domain;
using Veilward.Infrastructure;

namespace Veilward.Presentation
{
    internal sealed class ObservatorySwarmComparison
    {
        private const int WaveIndex = 4;
        private const int TowerBudget = 450;
        private const int SpareGold = 111;
        private const int HeartHealth = 14;
        private const string ProfileFolder = "observatory-swarm-ab";

        private static readonly GridCoordinate[] Cells =
        {
            new GridCoordinate(-1, 0), new GridCoordinate(1, 0), new GridCoordinate(4, 0),
            new GridCoordinate(-1, 2), new GridCoordinate(3, 2)
        };
        private static readonly string[] AreaTowers = { "steam", "steam", "tide", "tide", "steam" };

        private readonly bool _area;
        private readonly string _name;
        internal string ContentId { get; }

        private ObservatorySwarmComparison(string name, string contentId, bool area)
        {
            _name = name;
            ContentId = contentId;
            _area = area;
        }

        internal static ObservatorySwarmComparison Parse(string name) => name switch
        {
            "original-single" => new ObservatorySwarmComparison(name, WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId, false),
            "original-area" => new ObservatorySwarmComparison(name, WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId, true),
            "swarm-v1-single" => new ObservatorySwarmComparison(name, WaveCheckpointCompatibility.ObservatorySwarmContentId, false),
            "swarm-v1-area" => new ObservatorySwarmComparison(name, WaveCheckpointCompatibility.ObservatorySwarmContentId, true),
            "swarm-v2-single" => new ObservatorySwarmComparison(name, WaveCheckpointCompatibility.ObservatorySwarmV2ContentId, false),
            "swarm-v2-area" => new ObservatorySwarmComparison(name, WaveCheckpointCompatibility.ObservatorySwarmV2ContentId, true),
            _ => null
        };

        internal WaveCheckpointStore CreateStore(string root) =>
            new WaveCheckpointStore(Path.Combine(root, ProfileFolder, _name));

        internal WaveCheckpointEnvelope CreateCheckpoint(BattleScenarioConfig scenario)
        {
            var simulation = scenario.CreateSessionSimulation(ContentId);
            var preparation = simulation.ExportCheckpoint();
            preparation.waveIndex = WaveIndex;
            preparation.baseHealth = HeartHealth;
            preparation.gold = TowerBudget + SpareGold;
            preparation.elementProgression = CreateProgression();
            simulation.RestoreCheckpoint(preparation);
            for (var index = 0; index < Cells.Length; index++)
            {
                var tower = new TowerDefinitionId(_area ? AreaTowers[index] : "stone");
                var placed = simulation.PlaceTower(new PlaceTowerCommand(tower, Cells[index]));
                if (!placed.Success)
                    throw new InvalidOperationException($"A/B preset {_name}: {tower.Value} at {Cells[index]}: {placed.FailureReason}");
            }
            if (simulation.State.Gold != SpareGold)
                throw new InvalidOperationException($"A/B preset {_name} must spend exactly {TowerBudget} gold.");
            return new WaveCheckpointEnvelope
            {
                schemaVersion = WaveCheckpointStore.CurrentSchemaVersion,
                scenarioContentId = ContentId,
                state = simulation.ExportCheckpoint()
            };
        }

        private ElementProgressionCheckpoint CreateProgression() => new ElementProgressionCheckpoint
        {
            rulesId = "wave-unlocks-v1",
            startResonanceId = _area ? "flame" : "gale",
            unlockedElementIds = _area ? new[] { "flame", "tide" } : new[] { "gale", "stone" },
            choicesEarned = 1,
            choicesSpent = 1,
            spentChoices = new[]
            {
                new SpentElementChoiceCheckpoint { choiceId = "after-wave-3", elementId = _area ? "tide" : "stone" }
            },
            pendingChoiceId = "none"
        };
    }
}
