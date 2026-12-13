using System;
using Veilward.Domain;
using static Veilward.Infrastructure.WaveCheckpointCompatibility;

namespace Veilward.Infrastructure
{
    internal static class CampaignCatalog
    {
        private static readonly string[][] Missions =
        {
            new[] { "eight-wave-ability-boss-v6", "eight-wave-ability-boss-v5", SanctuaryTowerUpgradeContentId, ProductionAbilityBossContentId, BalancedAbilityBossContentId,
                AbilityBossContentId, NativeContentId, LegacyEightWaveContentId },
            new[] { "bridge-between-islands-v5", "bridge-between-islands-v4", BridgeTowerUpgradeContentId, BridgeContentId, LegacyBridgeContentId },
            new[] { "observatory-v5", "observatory-v4", ObservatoryCampaignSwarmContentId, ObservatoryTowerUpgradeContentId, ObservatoryContentId },
            new[] { "wind-garden-v3", "wind-garden-v2", WindGardenContentId },
            new[] { "mist-terraces-v3", "mist-terraces-v2", MistTerracesContentId },
            new[] { "moonlit-ruins-v3", "moonlit-ruins-v2", MoonlitRuinsContentId },
            new[] { "storm-pass-v3", "storm-pass-v2", StormPassContentId },
            new[] { "sunken-archive-v3", "sunken-archive-v2", SunkenArchiveContentId },
            new[] { "crimson-gate-v3", "crimson-gate-v2", CrimsonGateContentId },
            new[] { "last-seal-v3", "last-seal-v2", LastSealContentId }
        };

        // Порядок определяет выпуск для старта. Способности сохранения заданы его ID.
        public static string Latest(string id)
        {
            var index = MissionIndex(id);
            return index < 0 ? id : Missions[index][0];
        }

        internal static ElementUnlockRules EvolutionFor(string id) => id switch
        {
            "eight-wave-ability-boss-v6" => ElementUnlockRules.ExpandedEvolution,
            "eight-wave-ability-boss-v5" => ElementUnlockRules.Evolution,
            "bridge-between-islands-v5" => ElementUnlockRules.ExpandedEvolution,
            "bridge-between-islands-v4" => ElementUnlockRules.Evolution,
            "observatory-v5" => ElementUnlockRules.ExpandedEvolution,
            "observatory-v4" => ElementUnlockRules.Evolution,
            "wind-garden-v3" => ElementUnlockRules.ExpandedEvolution,
            "wind-garden-v2" => ElementUnlockRules.Evolution,
            "mist-terraces-v3" => ElementUnlockRules.ExpandedEvolution,
            "mist-terraces-v2" => ElementUnlockRules.Evolution,
            "moonlit-ruins-v3" => ElementUnlockRules.ExpandedEvolution,
            "moonlit-ruins-v2" => ElementUnlockRules.Evolution,
            "storm-pass-v3" => ElementUnlockRules.ExpandedEvolution,
            "storm-pass-v2" => ElementUnlockRules.Evolution,
            "sunken-archive-v3" => ElementUnlockRules.ExpandedEvolution,
            "sunken-archive-v2" => ElementUnlockRules.Evolution,
            "crimson-gate-v3" => ElementUnlockRules.ExpandedEvolution,
            "crimson-gate-v2" => ElementUnlockRules.Evolution,
            "last-seal-v3" => ElementUnlockRules.ExpandedEvolution,
            "last-seal-v2" => ElementUnlockRules.Evolution,
            _ => null
        };

        public static bool UsesEvolution(string id) => EvolutionFor(id) != null;

        internal static bool CanContinue(string saved, string requested)
        {
            var mission = MissionIndex(requested);
            if (mission < 0 || !UsesEvolution(requested)) return false;
            var versions = Missions[mission];
            return Array.IndexOf(versions, saved) >= Array.IndexOf(versions, requested);
        }

        public static int MissionCount => Missions.Length;
        public static int MaximumStars => MissionCount * BattleSimulation.MaximumVictoryStars;

        public static int MissionIndex(string contentId)
        {
            for (var index = 0; index < Missions.Length; index++)
                if (Array.IndexOf(Missions[index], contentId) >= 0)
                    return index;
            return -1;
        }

        public static int BestStars(int missionIndex, Func<string, int> readStars)
        {
            var best = 0;
            foreach (var version in Missions[missionIndex])
                best = Math.Max(best, readStars(version));
            return best;
        }
    }
}
