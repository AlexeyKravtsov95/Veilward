using System;
using Veilward.Domain;
using static Veilward.Infrastructure.WaveCheckpointCompatibility;

namespace Veilward.Infrastructure
{
    internal static class CampaignCatalog
    {
        private static readonly string[][] Missions =
        {
            new[] { "eight-wave-ability-boss-v5", SanctuaryTowerUpgradeContentId, ProductionAbilityBossContentId, BalancedAbilityBossContentId,
                AbilityBossContentId, NativeContentId, LegacyEightWaveContentId },
            new[] { "bridge-between-islands-v4", BridgeTowerUpgradeContentId, BridgeContentId, LegacyBridgeContentId },
            new[] { "observatory-v4", ObservatoryCampaignSwarmContentId, ObservatoryTowerUpgradeContentId, ObservatoryContentId },
            new[] { "wind-garden-v2", WindGardenContentId },
            new[] { "mist-terraces-v2", MistTerracesContentId },
            new[] { "moonlit-ruins-v2", MoonlitRuinsContentId },
            new[] { "storm-pass-v2", StormPassContentId },
            new[] { "sunken-archive-v2", SunkenArchiveContentId },
            new[] { "crimson-gate-v2", CrimsonGateContentId },
            new[] { "last-seal-v2", LastSealContentId }
        };

        // Первый ID — выпуск с эволюцией, второй — предшествующий ему баланс.
        public static string Latest(string id)
        {
            var index = MissionIndex(id);
            return index < 0 ? id : Missions[index][0];
        }

        public static bool UsesEvolution(string id)
        {
            var index = MissionIndex(id);
            return index >= 0 && Missions[index][0] == id;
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
