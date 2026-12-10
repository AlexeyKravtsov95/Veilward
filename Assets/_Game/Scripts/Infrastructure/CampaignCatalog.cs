using System;
using Veilward.Domain;
using static Veilward.Infrastructure.WaveCheckpointCompatibility;

namespace Veilward.Infrastructure
{
    internal static class CampaignCatalog
    {
        private static readonly string[][] Missions =
        {
            new[] { SanctuaryTowerUpgradeContentId, ProductionAbilityBossContentId, BalancedAbilityBossContentId,
                AbilityBossContentId, NativeContentId, LegacyEightWaveContentId },
            new[] { BridgeTowerUpgradeContentId, BridgeContentId, LegacyBridgeContentId },
            new[] { ObservatoryCampaignSwarmContentId, ObservatoryTowerUpgradeContentId, ObservatoryContentId },
            new[] { WindGardenContentId },
            new[] { MistTerracesContentId },
            new[] { MoonlitRuinsContentId },
            new[] { StormPassContentId },
            new[] { SunkenArchiveContentId },
            new[] { CrimsonGateContentId },
            new[] { LastSealContentId }
        };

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
