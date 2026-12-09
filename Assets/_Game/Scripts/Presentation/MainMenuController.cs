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
        [SerializeField] private BattleScenarioConfig scenario;
        [SerializeField] private BattleScenarioConfig bridgeScenario;
        [SerializeField] private BattleScenarioConfig observatoryScenario;
        [SerializeField] private UnityEngine.UI.Button newGameButton;
        [SerializeField] private UnityEngine.UI.Button bridgeButton;
        [SerializeField] private UnityEngine.UI.Button observatoryButton;
        [SerializeField] private UnityEngine.UI.Button continueButton;
        [SerializeField] private UnityEngine.UI.Text statusText;

        [SerializeField] private UnityEngine.UI.Button retryButton;

        private bool _leaving;
        private WaveCheckpointStore _store;
        private WaveCheckpointEnvelope _availableCheckpoint;

        public static Func<WaveCheckpointStore> CheckpointStoreFactory { get; set; }
        public UnityEngine.UI.Button NewGameButton => newGameButton;
        public UnityEngine.UI.Button BridgeButton => bridgeButton;
        public UnityEngine.UI.Button ObservatoryButton => observatoryButton;
        public UnityEngine.UI.Button ContinueButton => continueButton;
        public UnityEngine.UI.Text StatusText => statusText;

        private void Start()
        {
            ValidateReferences();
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
            newGameButton.onClick.AddListener(StartNewGame);
            if (bridgeButton != null) bridgeButton.onClick.AddListener(StartBridge);
            if (observatoryButton != null) observatoryButton.onClick.AddListener(StartObservatory);
            continueButton.onClick.AddListener(Continue);
            if (retryButton != null) retryButton.onClick.AddListener(RefreshCheckpointStatus);
            UiStrings.LanguageChanged += RefreshCheckpointStatus;
            RefreshCheckpointStatus();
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
                comparison.CreateCheckpoint(observatoryScenario));
            _leaving = true;
            SceneManager.LoadScene(BattleSceneName, LoadSceneMode.Single);
        }

        private void OnDestroy()
        {
            UiStrings.LanguageChanged -= RefreshCheckpointStatus;
            if (newGameButton != null)
            {
                newGameButton.onClick.RemoveListener(StartNewGame);
            }

            if (continueButton != null)
            {
                continueButton.onClick.RemoveListener(Continue);
            }
            if (retryButton != null) retryButton.onClick.RemoveListener(RefreshCheckpointStatus);
            if (bridgeButton != null) bridgeButton.onClick.RemoveListener(StartBridge);
            if (observatoryButton != null) observatoryButton.onClick.RemoveListener(StartObservatory);
        }

        public void ConfigureStore(WaveCheckpointStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            if (scenario != null && continueButton != null && statusText != null)
            {
                RefreshCheckpointStatus();
            }
        }

        public void RefreshCheckpointStatus()
        {
            ValidateReferences();
            EnsureStore();
            var progress = new CampaignProgressStore(_store.RootDirectory);
            SetMissionAccess(newGameButton, scenario, progress, true, "mission.sanctuary");
            SetMissionAccess(bridgeButton, bridgeScenario, progress, progress.IsBridgeUnlocked,
                "mission.bridge", "mission.sanctuary");
            SetMissionAccess(observatoryButton, observatoryScenario, progress,
                SwarmPlaytest.Enabled || SwarmPlaytest.Comparison != null || progress.IsObservatoryUnlocked,
                ObservatoryMissionKey, "mission.bridge");
            _availableCheckpoint = null;
            ShowRetry(false);
            var loaded = _store.TryLoadForMenu(
                id => SwarmPlaytest.NewGameContentId(ScenarioFor(id)),
                envelope => ScenarioFor(envelope.scenarioContentId).CreateSimulationForCheckpoint(envelope),
                out var result);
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
                    if (WaveCheckpointCompatibility.IsBridgeContent(result.Envelope.scenarioContentId))
                        statusText.text = UiStrings.Format("campaign.save.mission", UiStrings.Get("mission.bridge"), statusText.text);
                    else if (WaveCheckpointCompatibility.IsObservatoryContent(result.Envelope.scenarioContentId))
                        statusText.text = UiStrings.Format("campaign.save.mission", UiStrings.Get(ObservatoryMissionKey), statusText.text);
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

        public bool PrepareNewGameSession() => PrepareNewGameSession(scenario);

        private BattleScenarioConfig ScenarioFor(string contentId)
        {
            if (WaveCheckpointCompatibility.IsObservatoryContent(contentId)) return observatoryScenario ?? scenario;
            return WaveCheckpointCompatibility.IsBridgeContent(contentId) ? bridgeScenario ?? scenario : scenario;
        }

        private bool PrepareNewGameSession(BattleScenarioConfig selectedScenario)
        {
            ValidateReferences();
            EnsureStore();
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

        public void StartNewGame() => StartNewGame(scenario);

        private void StartBridge()
        {
            if (!_leaving && new CampaignProgressStore(_store.RootDirectory).IsBridgeUnlocked)
                StartNewGame(bridgeScenario);
        }

        private void StartObservatory()
        {
            if (!_leaving && (SwarmPlaytest.Enabled || SwarmPlaytest.Comparison != null ||
                             new CampaignProgressStore(_store.RootDirectory).IsObservatoryUnlocked))
                StartNewGame(observatoryScenario);
        }

        private static string ObservatoryMissionKey =>
            SwarmPlaytest.Enabled ? "mission.observatory_swarm" : "mission.observatory";

        private static void SetMissionAccess(UnityEngine.UI.Button button, BattleScenarioConfig config,
            CampaignProgressStore progress, bool unlocked, string missionKey, string prerequisiteKey = null)
        {
            if (button == null) return;
            button.interactable = unlocked && config != null;
            var mission = UiStrings.Get(missionKey);
            if (!button.interactable)
            {
                SetButtonText(button, UiStrings.Format("campaign.mission.locked", mission, UiStrings.Get(prerequisiteKey)));
                return;
            }

            var best = progress.GetBestStars(SwarmPlaytest.NewGameContentId(config));
            SetButtonText(button, best > 0
                ? UiStrings.Format("campaign.mission.best", mission, best)
                : UiStrings.Format("campaign.mission.available", mission));
        }

        private static void SetButtonText(UnityEngine.UI.Button button, string value)
        {
            var label = button.GetComponentInChildren<UnityEngine.UI.Text>();
            if (label != null) label.text = value;
        }

        private void StartNewGame(BattleScenarioConfig selectedScenario)
        {
            if (!_leaving && selectedScenario != null && PrepareNewGameSession(selectedScenario))
            {
                _leaving = true;
                SceneManager.LoadScene(BattleSceneName, LoadSceneMode.Single);
            }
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
            if (scenario == null || newGameButton == null || continueButton == null || statusText == null)
            {
                throw new InvalidOperationException("Main Menu scenario, buttons and status references are required.");
            }
        }
    }
}
