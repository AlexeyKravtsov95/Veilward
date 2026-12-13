using System;
using UnityEngine;
using Veilward.Domain;
using Veilward.Infrastructure;

namespace Veilward.Presentation
{
    [Serializable]
    internal sealed class CampaignMission
    {
        [SerializeField] private BattleScenarioConfig scenario;
        [SerializeField] private string titleKey;
        [SerializeField] private Vector2 mapPosition;

        public BattleScenarioConfig Scenario => scenario;
        public string DisplayKey => IsObservatory && SwarmPlaytest.Enabled ? "mission.observatory_swarm" : titleKey;
        public Vector2 MapPosition => mapPosition;
        public int MaximumStars => BattleSimulation.MaximumVictoryStars;
        public string LaunchContentId => SwarmPlaytest.NewGameContentId(scenario);
        private bool IsBridge => WaveCheckpointCompatibility.IsBridgeContent(scenario.ScenarioContentId);
        private bool IsObservatory => WaveCheckpointCompatibility.IsObservatoryContent(scenario.ScenarioContentId);

        public int BestStars(CampaignProgressStore progress) => progress.GetBestStars(LaunchContentId);

        public bool IsUnlocked(CampaignProgressStore progress, CampaignMission previous)
        {
            // Отметки CAMP-01 открывают миссии даже после смены версии баланса.
            if (IsBridge) return progress.IsBridgeUnlocked;
            if (IsObservatory)
                return SwarmPlaytest.Enabled || SwarmPlaytest.Comparison != null || progress.IsObservatoryUnlocked;
            return previous == null || progress.HasReleasedVictory(previous.Scenario.ScenarioContentId);
        }

        public bool Matches(string contentId)
        {
            // До нормализации выбираем карту по всем выпускам, включая промежуточные.
            var index = CampaignCatalog.MissionIndex(contentId);
            if (index >= 0) return index == CampaignCatalog.MissionIndex(scenario.ScenarioContentId);
            return contentId == scenario.ScenarioContentId || contentId == LaunchContentId ||
                (IsObservatory && WaveCheckpointCompatibility.IsObservatorySwarmContent(contentId));
        }
    }
}
