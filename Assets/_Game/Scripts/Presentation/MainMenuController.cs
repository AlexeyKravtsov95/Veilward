using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Veilward.Application;
using Veilward.Domain;
using Veilward.Infrastructure;

namespace Veilward.Presentation
{
    public sealed class MainMenuController : MonoBehaviour
    {
        private const string BattleSceneName = "Battle";
        [SerializeField] private CampaignMission[] missions;
        [SerializeField] private UnityEngine.UI.Button continueButton;
        [SerializeField] private UnityEngine.UI.Text statusText;
        [SerializeField] private UnityEngine.UI.Button retryButton;
        [SerializeField] private CampaignMapView campaignMap;

        private bool _leaving;
        private bool _victoryImportPending;
        private WaveCheckpointStore _store;
        private WaveCheckpointEnvelope _availableCheckpoint;
        private static WaveCheckpointStore _finalMissionReturnStore;

        internal static void OpenFinalMissionOnLoad(WaveCheckpointStore store) => _finalMissionReturnStore = store;

        public static Func<WaveCheckpointStore> CheckpointStoreFactory { get; set; }
        internal CampaignMission FirstMission => missions[0];
        public UnityEngine.UI.Button ContinueButton => continueButton;
        public UnityEngine.UI.Text StatusText => statusText;

        private void Start()
        {
            ValidateReferences();
            var finalMissionReturnStore = _finalMissionReturnStore;
            _finalMissionReturnStore = null;
            var bridgeTrial = BridgeFlyerPlaytest.TakeLaunchPreset();
            if (bridgeTrial != null)
            {
                OpenBridgeFlyerComparison(bridgeTrial);
                return;
            }
            var comparison = SwarmPlaytest.ConsumeComparison();
            if (comparison != null)
            {
                OpenSwarmComparison(comparison, UnityEngine.Application.persistentDataPath);
                return;
            }
            _store ??= finalMissionReturnStore;
            campaignMap.Initialize(missions, StartMission);
            continueButton.onClick.AddListener(Continue);
            retryButton.onClick.AddListener(RefreshCheckpointStatus);
            UiStrings.LanguageChanged += RefreshCheckpointStatus;
            RefreshCheckpointStatus();
            if (finalMissionReturnStore != null)
                campaignMap.OpenAtMission(CampaignCatalog.MissionIndex(WaveCheckpointCompatibility.LastSealContentId));
        }

        internal void OpenBridgeFlyerComparison(BridgeFlyerPlaytest preset)
        {
            preset.Prepare();
            _leaving = true;
            SceneManager.LoadScene(BattleSceneName, LoadSceneMode.Single);
        }

        internal void OpenSwarmComparison(ObservatorySwarmComparison comparison, string profileRoot)
        {
            BattleSessionContext.SetContinue(comparison.CreateStore(profileRoot),
                comparison.CreateCheckpoint(MissionFor(WaveCheckpointCompatibility.ObservatoryContentId).Scenario));
            _leaving = true;
            SceneManager.LoadScene(BattleSceneName, LoadSceneMode.Single);
        }

        private void OnDestroy()
        {
            UiStrings.LanguageChanged -= RefreshCheckpointStatus;
            if (continueButton != null) continueButton.onClick.RemoveListener(Continue);
            if (retryButton != null) retryButton.onClick.RemoveListener(RefreshCheckpointStatus);
        }

        public void ConfigureStore(WaveCheckpointStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            if (missions?.Length > 0 && continueButton != null && statusText != null)
            {
                RefreshCheckpointStatus();
            }
        }

        public void RefreshCheckpointStatus()
        {
            ValidateReferences();
            EnsureStore();
            _availableCheckpoint = null;
            ShowRetry(false);
            var loaded = _store.TryLoadForMenu(ResolveContentId, CreateCheckpointSimulation, out var result);
            var progress = new CampaignProgressStore(_store.RootDirectory);
            _victoryImportPending = loaded && !TryImportSavedVictory(result.Envelope, progress);
            if (result.Status == WaveCheckpointLoadStatus.LoadedPrimary &&
                _store.TryLoadBackupForMenu(ResolveContentId, CreateCheckpointSimulation, out var backup))
                _victoryImportPending |= !TryImportSavedVictory(backup, progress);
            campaignMap?.Refresh(progress);
            if (_victoryImportPending)
            {
                continueButton.interactable = false;
                ShowRetry(true);
                statusText.text = UiStrings.Get("result.save.record_failed");
                return;
            }

            if (loaded)
            {
                var phase = result.Envelope.state.phase;
                if (phase == BattlePhase.Preparation || phase == BattlePhase.WaveComplete)
                {
                    _availableCheckpoint = result.Envelope;
                    continueButton.interactable = true;
                    var wave = result.Envelope.state.waveIndex + 1;
                    statusText.text = result.Status == WaveCheckpointLoadStatus.LoadedBackup
                        ? UiStrings.Format("campaign.save.backup", wave)
                        : UiStrings.Format("campaign.save.available", wave);
                    var mission = MissionFor(result.Envelope.scenarioContentId);
                    if (mission != missions[0])
                        statusText.text = UiStrings.Format("campaign.save.mission", UiStrings.Get(mission.DisplayKey), statusText.text);
                    if (result.Envelope.state.elementProgression.rulesId == "legacy-all-open-v1")
                        statusText.text = UiStrings.Format("campaign.save.earlier_rules", statusText.text);
                    return;
                }

                continueButton.interactable = false;
                statusText.text = UiStrings.Get("campaign.save.finished");
                return;
            }

            continueButton.interactable = false;
            ShowRetry(result.Status != WaveCheckpointLoadStatus.Missing);
            switch (result.Status)
            {
                case WaveCheckpointLoadStatus.Missing:
                    statusText.text = UiStrings.Get("campaign.save.missing");
                    break;
                case WaveCheckpointLoadStatus.Incompatible:
                    statusText.text = UiStrings.Get("campaign.save.incompatible");
                    break;
                case WaveCheckpointLoadStatus.Corrupt:
                    statusText.text = UiStrings.Get("campaign.save.corrupt");
                    break;
                default:
                    statusText.text = UiStrings.Get("campaign.save.io_error");
                    break;
            }
        }

        public bool PrepareNewGameSession() => PrepareNewGameSession(missions[0].Scenario);

        private CampaignMission MissionFor(string contentId)
        {
            foreach (var mission in missions)
                if (mission.Matches(contentId))
                    return mission;
            return missions[0];
        }

        private string ResolveContentId(string contentId) => MissionFor(contentId).LaunchContentId;

        private BattleSimulation CreateCheckpointSimulation(WaveCheckpointEnvelope checkpoint) =>
            MissionFor(checkpoint.scenarioContentId).Scenario.CreateSimulationForCheckpoint(checkpoint);

        private bool TryImportSavedVictory(WaveCheckpointEnvelope checkpoint, CampaignProgressStore progress)
        {
            var contentId = checkpoint.scenarioContentId;
            // У Святилища и Моста собственные отметки открытия кампании.
            if (checkpoint.state.phase != BattlePhase.Victory ||
                CampaignCatalog.MissionIndex(contentId) < 2 ||
                progress.GetBestStars(contentId) == BattleSimulation.MaximumVictoryStars) return true;

            var simulation = CreateCheckpointSimulation(checkpoint);
            simulation.RestoreCheckpoint(checkpoint.state);
            return progress.TryRecordVictory(contentId, simulation.VictoryStars);
        }

        private bool PrepareNewGameSession(BattleScenarioConfig selectedScenario)
        {
            ValidateReferences();
            EnsureStore();
            if (_victoryImportPending)
            {
                RefreshCheckpointStatus();
                if (_victoryImportPending) return false;
            }
            if (!_store.Delete(out var error))
            {
                statusText.text = UiStrings.Get("campaign.save.reset_failed");
                Debug.LogError(error);
                return false;
            }

            _availableCheckpoint = null;
            continueButton.interactable = false;
            ShowRetry(false);
            BattleSessionContext.SetNewGame(_store, SwarmPlaytest.NewGameContentId(selectedScenario));
            return true;
        }

        public bool PrepareContinueSession()
        {
            RefreshCheckpointStatus();
            if (_availableCheckpoint == null)
            {
                return false;
            }

            BattleSessionContext.SetContinue(_store, _availableCheckpoint);
            return true;
        }

        private bool StartMission(int index)
        {
            if (_leaving) return false;
            var mission = missions[index];
            var progress = new CampaignProgressStore(_store.RootDirectory);
            if (!mission.IsUnlocked(progress, index == 0 ? null : missions[index - 1]))
            {
                campaignMap.Refresh(progress);
                return false;
            }

            if (!PrepareNewGameSession(mission.Scenario)) return false;
            _leaving = true;
            SceneManager.LoadScene(BattleSceneName, LoadSceneMode.Single);
            return true;
        }

        public void Continue()
        {
            if (!_leaving && PrepareContinueSession())
            {
                _leaving = true;
                SceneManager.LoadScene(BattleSceneName, LoadSceneMode.Single);
            }
        }

        private void ShowRetry(bool visible)
        {
            if (retryButton == null) return;
            retryButton.gameObject.SetActive(visible);
            statusText.alignment = visible ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
        }

        private void EnsureStore()
        {
            if (_store == null)
            {
                _store = CheckpointStoreFactory?.Invoke() ??
                         new WaveCheckpointStore(SwarmPlaytest.ProfilePath);
            }
        }

        private void ValidateReferences()
        {
            if (missions == null || missions.Length == 0 || missions[0].Scenario == null || continueButton == null || statusText == null)
            {
                throw new InvalidOperationException("Main Menu campaign, Continue and status references are required.");
            }
        }
    }
}
