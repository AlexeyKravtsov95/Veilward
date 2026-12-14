using System;
using Veilward.Domain;

namespace Veilward.Infrastructure
{
    public static class WaveCheckpointCompatibility
    {
        public const string ProductionAbilityBossContentId = "eight-wave-ability-boss-v3";
        public const string LegacyBridgeContentId = "bridge-between-islands-v1";
        public const string BridgeContentId = "bridge-between-islands-v2";
        public const string ObservatoryContentId = "observatory-v1";
        public const string SanctuaryTowerUpgradeContentId = "eight-wave-ability-boss-v4";
        public const string BridgeTowerUpgradeContentId = "bridge-between-islands-v3";
        public const string ObservatoryTowerUpgradeContentId = "observatory-v2";
        public const string ObservatoryCampaignSwarmContentId = "observatory-v3";
        public const string WindGardenContentId = "wind-garden-v1";
        public const string MistTerracesContentId = "mist-terraces-v1";
        public const string MoonlitRuinsContentId = "moonlit-ruins-v1";
        public const string StormPassContentId = "storm-pass-v1";
        public const string SunkenArchiveContentId = "sunken-archive-v1";
        public const string CrimsonGateContentId = "crimson-gate-v1";
        public const string LastSealContentId = "last-seal-v1";
        public const string ObservatorySwarmContentId = "observatory-swarm-v1";
        public const string ObservatorySwarmV2ContentId = "observatory-swarm-v2";

        internal static bool IsObservatorySwarmContent(string id) =>
            id == ObservatorySwarmContentId || id == ObservatorySwarmV2ContentId;

        public static bool IsBridgeContent(string id) =>
            CampaignCatalog.MissionIndex(id) == 1;
        public static bool IsObservatoryContent(string id) =>
            IsObservatoryCampaignContent(id) || IsObservatorySwarmContent(id);
        internal static bool IsObservatoryCampaignContent(string id) =>
            CampaignCatalog.MissionIndex(id) == 2;
        public static bool IsSanctuaryWithTutorial(string id) =>
            id == ProductionAbilityBossContentId || id == SanctuaryTowerUpgradeContentId ||
            (CampaignCatalog.UsesEvolution(id) && CampaignCatalog.MissionIndex(id) == 0);

        internal static string WithTowerUpgrades(string id) => id switch
        {
            ProductionAbilityBossContentId => SanctuaryTowerUpgradeContentId,
            BridgeContentId => BridgeTowerUpgradeContentId,
            ObservatoryContentId => ObservatoryTowerUpgradeContentId,
            _ => id
        };

        private static string BeforeTowerUpgrades(string id) => id switch
        {
            SanctuaryTowerUpgradeContentId => ProductionAbilityBossContentId,
            BridgeTowerUpgradeContentId => BridgeContentId,
            ObservatoryTowerUpgradeContentId => ObservatoryContentId,
            _ => id
        };
        public const string BalancedAbilityBossContentId = "eight-wave-ability-boss-v2";
        public static bool IsAbilityBossContent(string id) =>
            id == AbilityBossContentId || id == BalancedAbilityBossContentId || IsSanctuaryWithTutorial(id);
        public const string AbilityBossContentId = "eight-wave-ability-boss-v1";
        public const string NativeContentId = "eight-wave-unlocks-v1";
        public const string LegacyEightWaveContentId = "eight-wave-v1";
        public const string LegacySingleWaveContentId = "legacy-single-wave-v1";
        internal const string SyntheticAbilityContentId = "synthetic-p24-ability-v1";

        internal static bool IsEarlierBossContent(string savedId, string requestedId) =>
            (savedId == AbilityBossContentId &&
                (requestedId == BalancedAbilityBossContentId || requestedId == ProductionAbilityBossContentId)) ||
            (savedId == BalancedAbilityBossContentId && requestedId == ProductionAbilityBossContentId);

        public static bool IsProductionContent(string id) => CampaignCatalog.MissionIndex(id) >= 0 ||
            id == LegacySingleWaveContentId;

        internal static bool IsPlayableContent(string id) => IsProductionContent(id) || IsObservatorySwarmContent(id);

        public static bool TryNormalize(WaveCheckpointEnvelope source, string requestedScenarioContentId,
            out WaveCheckpointEnvelope normalized, out string error) =>
            TryNormalize(source, requestedScenarioContentId, false, out normalized, out error);

        // Validator overload ограничен exact-ID; synthetic ability не попадает в production routing.
        internal static bool TryNormalize(WaveCheckpointEnvelope source, string requestedScenarioContentId,
            bool allowSynthetic, out WaveCheckpointEnvelope normalized, out string error)
        {
            normalized = null;
            error = "Checkpoint schema, content or rules are incompatible.";
            if (source?.state == null || source.schemaVersion < 1 || source.schemaVersion > WaveCheckpointStore.BlessingSchemaVersion ||
                string.IsNullOrWhiteSpace(source.scenarioContentId)) return false;
            var id = source.scenarioContentId;
            var offer = CampaignCatalog.OfferFor(id);
            if (offer == null ? source.schemaVersion > 4 || source.state.blessing != null :
                source.schemaVersion != 5 || !offer.Matches(source.state)) return false;
            var synthetic = allowSynthetic && (id == SyntheticAbilityContentId || id == "test-scenario-v1");
            if (!IsPlayableContent(id) && !synthetic) return false;
            var eightWave = (id == NativeContentId || id == LegacyEightWaveContentId) &&
                (IsAbilityBossContent(requestedScenarioContentId) || requestedScenarioContentId == NativeContentId || requestedScenarioContentId == LegacyEightWaveContentId);
            var priorRulesId = BeforeTowerUpgrades(requestedScenarioContentId);
            var historicalBoss = IsEarlierBossContent(id, priorRulesId);
            var historicalBridge = id == LegacyBridgeContentId && priorRulesId == BridgeContentId;
            var historicalObservatory = requestedScenarioContentId == ObservatoryCampaignSwarmContentId &&
                (id == ObservatoryContentId || id == ObservatoryTowerUpgradeContentId);
            var compatibleMission = CampaignCatalog.CanContinue(id, requestedScenarioContentId);
            if (!compatibleMission && id != requestedScenarioContentId && id != priorRulesId && !eightWave && !historicalBoss &&
                !historicalBridge && !historicalObservatory)
                return false;
            var evolution = CampaignCatalog.UsesEvolution(id);
            var usesAbility = evolution || id == SyntheticAbilityContentId || IsAbilityBossContent(id) || IsBridgeContent(id) ||
                IsObservatoryContent(id) || id == WindGardenContentId || id == MistTerracesContentId ||
                id == MoonlitRuinsContentId || id == StormPassContentId || id == SunkenArchiveContentId ||
                id == CrimsonGateContentId || id == LastSealContentId;
            var native = id == NativeContentId || usesAbility;
            if (native && source.schemaVersion < (usesAbility ? 4 : 3)) return false;
            var progression = source.state.elementProgression;
            if (source.schemaVersion >= 3 && (progression == null ||
                progression.rulesId != (evolution ? CampaignCatalog.EvolutionFor(id).EvolutionId : native ? "wave-unlocks-v1" : "legacy-all-open-v1"))) return false;
            if (source.state.towers != null && CampaignCatalog.EvolutionFor(id) != ElementUnlockRules.ExpandedEvolution)
                foreach (var tower in source.state.towers)
                    if (tower?.towerTypeId is "wildfire" or "magma") return false;
            // Не стирать повреждённую source progression при добавлении legacy defaults.
            if (source.schemaVersion < 3 && progression != null && !IsLegacy(progression)) return false;
            if (source.schemaVersion == 1 && source.state.towers != null)
                foreach (var tower in source.state.towers)
                    if (tower != null && !string.IsNullOrEmpty(tower.towerTypeId) && tower.towerTypeId != "test-tower") return false;
            var ability = source.state.ability;
            if (source.schemaVersion >= 4)
            {
                if (ability == null || ability.RulesId != (usesAbility ? "rift-seal-v1" : "ability-disabled-v1") ||
                    ability.AbilityId != (usesAbility ? "rift-seal" : "none")) return false;
                if (!usesAbility && (ability.CooldownRemainingTicks != 0 || ability.NextCastSequence != 1)) return false;
            }
            else if (ability != null && (ability.RulesId != "ability-disabled-v1" || ability.AbilityId != "none" ||
                ability.CooldownRemainingTicks != 0 || ability.NextCastSequence != 1)) return false;
            var state = source.state.DeepCopy(source.schemaVersion == 1);
            if (source.schemaVersion < 3) state.elementProgression = ElementProgressionCheckpoint.CreateLegacy();
            if (source.schemaVersion < 4) state.ability = AbilityCheckpoint.Disabled();
            normalized = new WaveCheckpointEnvelope { schemaVersion = WaveCheckpointStore.SchemaFor(id), scenarioContentId = id, state = state };
            error = null;
            return true;
        }
        private static bool IsLegacy(ElementProgressionCheckpoint p)
        {
            if (p.rulesId != "legacy-all-open-v1" || p.startResonanceId != "legacy" || p.pendingChoiceId != "none" ||
                p.choicesEarned != 0 || p.choicesSpent != 0 || p.spentChoices == null || p.spentChoices.Length != 0 ||
                p.unlockedElementIds == null || p.unlockedElementIds.Length != 4) return false;
            var ids = new[] { "flame", "tide", "gale", "stone" };
            for (var i = 0; i < ids.Length; i++) if (p.unlockedElementIds[i] != ids[i]) return false;
            return true;
        }
    }
}
