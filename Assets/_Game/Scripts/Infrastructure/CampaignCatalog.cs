using System;
using Veilward.Domain;
using static Veilward.Infrastructure.WaveCheckpointCompatibility;

namespace Veilward.Infrastructure
{
    internal static class CampaignCatalog
    {
        private static readonly string[][] Missions =
        {
            new[] { CampaignSchedule.Sanctuary.ContentId, "eight-wave-ability-boss-v8", "eight-wave-ability-boss-v7", "eight-wave-ability-boss-v6", "eight-wave-ability-boss-v5", SanctuaryTowerUpgradeContentId, ProductionAbilityBossContentId, BalancedAbilityBossContentId,
                AbilityBossContentId, NativeContentId, LegacyEightWaveContentId },
            new[] { CampaignSchedule.Bridge.ContentId, "bridge-between-islands-v7", "bridge-between-islands-v6", "bridge-between-islands-v5", "bridge-between-islands-v4", BridgeTowerUpgradeContentId, BridgeContentId, LegacyBridgeContentId },
            new[] { CampaignSchedule.Observatory.ContentId, "observatory-v7", "observatory-v6", "observatory-v5", "observatory-v4", ObservatoryCampaignSwarmContentId, ObservatoryTowerUpgradeContentId, ObservatoryContentId },
            new[] { CampaignSchedule.Garden.ContentId, "wind-garden-v5", "wind-garden-v4", "wind-garden-v3", "wind-garden-v2", WindGardenContentId },
            new[] { CampaignSchedule.Terraces.ContentId, "mist-terraces-v5", "mist-terraces-v4", "mist-terraces-v3", "mist-terraces-v2", MistTerracesContentId },
            new[] { CampaignSchedule.Ruins.ContentId, "moonlit-ruins-v5", "moonlit-ruins-v4", "moonlit-ruins-v3", "moonlit-ruins-v2", MoonlitRuinsContentId },
            new[] { CampaignSchedule.Pass.ContentId, "storm-pass-v5", "storm-pass-v4", "storm-pass-v3", "storm-pass-v2", StormPassContentId },
            new[] { CampaignSchedule.Archive.ContentId, "sunken-archive-v5", "sunken-archive-v4", "sunken-archive-v3", "sunken-archive-v2", SunkenArchiveContentId },
            new[] { CampaignSchedule.Gate.ContentId, "crimson-gate-v5", "crimson-gate-v4", "crimson-gate-v3", "crimson-gate-v2", CrimsonGateContentId },
            new[] { CampaignSchedule.Seal.ContentId, "last-seal-v5", "last-seal-v4", "last-seal-v3", "last-seal-v2", LastSealContentId }
        };

        // Порядок определяет выпуск для старта. Способности сохранения заданы его ID.
        public static string Latest(string id)
        {
            var index = MissionIndex(id);
            return index < 0 ? id : Missions[index][0];
        }

        // Правила и маска привязаны к ID, в том числе для двух предыдущих выпусков.
        private static readonly (BlessingRules Previous, BlessingRules Grid, BlessingRules Paced, CampaignSchedule Schedule)[] Offers =
        {
            Release("eight-wave-ability-boss-v7", "eight-wave-ability-boss-v8", 4, CampaignSchedule.Sanctuary, 4,
                Blessing.Gift, Blessing.Sight, Blessing.Pact),
            Release("bridge-between-islands-v6", "bridge-between-islands-v7", 3, CampaignSchedule.Bridge, 4,
                Blessing.Gift, Blessing.Breach, Blessing.Seal),
            Release("observatory-v6", "observatory-v7", 3, CampaignSchedule.Observatory, 4,
                Blessing.Sight, Blessing.Pact, Blessing.Seal),
            Release("wind-garden-v4", "wind-garden-v5", 3, CampaignSchedule.Garden, 4,
                Blessing.Gift, Blessing.Pact, Blessing.Breach),
            Release("mist-terraces-v4", "mist-terraces-v5", 3, CampaignSchedule.Terraces, 4,
                Blessing.Sight, Blessing.Breach, Blessing.Seal),
            Release("moonlit-ruins-v4", "moonlit-ruins-v5", 3, CampaignSchedule.Ruins, 4,
                Blessing.Gift, Blessing.Pact, Blessing.Resolve),
            Release("storm-pass-v4", "storm-pass-v5", 3, CampaignSchedule.Pass, 5,
                Blessing.Sight, Blessing.Seal, Blessing.Breach),
            Release("sunken-archive-v4", "sunken-archive-v5", 3, CampaignSchedule.Archive, 5,
                Blessing.Pact, Blessing.Breach, Blessing.Seal),
            Release("crimson-gate-v4", "crimson-gate-v5", 3, CampaignSchedule.Gate, 5,
                Blessing.Gift, Blessing.Seal, Blessing.Breach),
            Release("last-seal-v4", "last-seal-v5", 3, CampaignSchedule.Seal, 5,
                Blessing.Sight, Blessing.Breach, Blessing.Resolve)
        };

        private static (BlessingRules, BlessingRules, BlessingRules, CampaignSchedule) Release(
            string previousId, string gridId, int wave, CampaignSchedule schedule, int pacedWave,
            string first, string second, string third) =>
            (new BlessingRules(previousId, wave, first, second, third),
             new BlessingRules(gridId, wave, first, second, third),
             new BlessingRules(schedule.ContentId, pacedWave, first, second, third), schedule);

        internal static CampaignSchedule ScheduleFor(string id)
        {
            foreach (var offer in Offers)
                if (offer.Paced.ContentId == id) return offer.Schedule;
            return null;
        }

        internal static bool UsesCampaignGrid(string id)
        {
            foreach (var offer in Offers)
                if (offer.Grid.ContentId == id || offer.Paced.ContentId == id) return true;
            return false;
        }

        internal static BlessingRules OfferFor(string id)
        {
            foreach (var offer in Offers)
            {
                if (offer.Paced.ContentId == id) return offer.Paced;
                if (offer.Grid.ContentId == id) return offer.Grid;
                if (offer.Previous.ContentId == id) return offer.Previous;
            }
            return null;
        }

        internal static ElementUnlockRules EvolutionFor(string id) =>
            OfferFor(id) != null ? ElementUnlockRules.ExpandedEvolution : id switch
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
