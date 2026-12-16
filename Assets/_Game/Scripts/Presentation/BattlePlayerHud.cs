using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Veilward.Domain;
using Veilward.Infrastructure;

namespace Veilward.Presentation
{
    public sealed class BattlePlayerHud : MonoBehaviour
    {
        private const float RatingDetailsExtraHeight = 46f;
        [SerializeField] private BattleSceneController battle;
        [SerializeField] private BattlePlacementController placement;
        [SerializeField] private BattlePauseController pause;
        [SerializeField] private AbilityController ability;
        [SerializeField] private ElementChoiceController choice;
        [SerializeField] private EnemyInspectorController inspector;
        [SerializeField] private BattleCheckpointController checkpoints;
        [SerializeField] private Text heart, gold, wave, phase, resultTitle, resultDetails, resultSave, saveStatus, pauseSave;
        [SerializeField] private Button startWave, nextWave, retrySave, resultMenu, choiceMenu;
        [SerializeField] private Button resultRetry;
        [SerializeField] private Button resultNextMission;
        [SerializeField] private Button speedButton;
        [SerializeField] private Text speedLabel;
        [SerializeField] private Button tutorialButton, reactionsButton, closeReactionsButton;
        [SerializeField] private GameObject pauseDialog, reactionsDialog;
        [SerializeField] private GameObject result, saveWarning, diagnostics;

        private BattlePhase _shownPhase = (BattlePhase)(-1);
        private int _heart = -1, _gold = -1, _wave = -1, _waveCount = -1, _kills = -1;
        private bool _ratingLayout;
        private float _unratedPanelY;
        private UiLanguage? _resultLanguage;
        private int? _resultCampaignStars;
        private bool _showsFinalSaveError;
        private BlessingPanel _blessings;
        private WaveDefinition _previewWave;
        private UiLanguage _previewLanguage;
        private string _previewText;

        private void OnEnable()
        {
            resultMenu.onClick.AddListener(HandleResultMenu);
            if (resultRetry != null) resultRetry.onClick.AddListener(HandleResultRetry);
            if (resultNextMission != null) resultNextMission.onClick.AddListener(battle.StartNextMission);
            choiceMenu.onClick.AddListener(battle.ReturnToMenu);
            speedButton.onClick.AddListener(ToggleSpeed);
            if (tutorialButton != null) tutorialButton.onClick.AddListener(ManageTutorial);
            if (reactionsButton != null) reactionsButton.onClick.AddListener(OpenReactions);
            if (closeReactionsButton != null) closeReactionsButton.onClick.AddListener(CloseReactions);
        }

        private void OnDisable()
        {
            resultMenu.onClick.RemoveListener(HandleResultMenu);
            if (resultRetry != null) resultRetry.onClick.RemoveListener(HandleResultRetry);
            if (resultNextMission != null) resultNextMission.onClick.RemoveListener(battle.StartNextMission);
            choiceMenu.onClick.RemoveListener(battle.ReturnToMenu);
            speedButton.onClick.RemoveListener(ToggleSpeed);
            if (tutorialButton != null) tutorialButton.onClick.RemoveListener(ManageTutorial);
            if (reactionsButton != null) reactionsButton.onClick.RemoveListener(OpenReactions);
            if (closeReactionsButton != null) closeReactionsButton.onClick.RemoveListener(CloseReactions);
        }

        private void HandleResultMenu()
        {
            if (_showsFinalSaveError) battle.LeaveFinalVictoryUnsaved();
            else battle.ReturnToMenu();
        }

        private void HandleResultRetry()
        {
            if (_showsFinalSaveError) battle.RetryFinalVictorySave();
            else battle.RetryBattle();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (keyboard.f3Key.wasPressedThisFrame)
                diagnostics.SetActive(!diagnostics.activeSelf);
#endif
            if (!keyboard.escapeKey.wasPressedThisFrame) return;
            HandleBackAction();
        }

        public bool HandleBackAction()
        {
            if (battle == null || pause == null) return false;
            if (battle.IsPaused)
            {
                if (reactionsDialog != null && reactionsDialog.activeSelf)
                {
                    CloseReactions();
                    return true;
                }
                return pause.Resume();
            }

            if (result != null && result.activeSelf)
            {
                return false;
            }

            switch (battle.ActiveModalOwner)
            {
                case BattleInputOwner.Ability:
                    ability.CancelPreview();
                    return true;
                case BattleInputOwner.ElementChoice:
                    if (choice != null && !string.IsNullOrEmpty(choice.PreviewOptionId))
                    {
                        choice.CancelSelection();
                        return true;
                    }
                    pause.Pause();
                    return true;
                case BattleInputOwner.Inspector:
                    inspector.Close();
                    return true;
                case BattleInputOwner.Sell:
                    placement.CancelSellConfirmation();
                    return true;
                case BattleInputOwner.Placement:
                    placement.CancelSelection();
                    return true;
                default:
                    pause.Pause();
                    return true;
            }
        }

        private void LateUpdate()
        {
            var state = battle.Simulation?.State;
            if (state == null) return;
            var trialComplete = battle.BridgeTrialComplete;
            var terminal = trialComplete || state.Phase == BattlePhase.Victory || state.Phase == BattlePhase.Defeat;
            RefreshSpeed();
            if (battle.IsPaused) RefreshTutorialAction();
            else if (reactionsDialog != null && reactionsDialog.activeSelf) CloseReactions();
            var changedPhase = _shownPhase != state.Phase;
            if (terminal && changedPhase)
            {
                placement.ClearSelection();
                inspector.ClearSelection();
            }

            var choosing = battle.ActiveModalOwner == BattleInputOwner.Blessing;
            if (choosing || battle.Simulation.ActiveBlessing != null)
                _blessings ??= placement.CreateBlessingPanel(checkpoints, pause);
            _blessings?.Refresh();
            var pendingChoice = battle.ActiveModalOwner == BattleInputOwner.ElementChoice;
            var canRetry = !battle.IsPaused && battle.CanAcceptInput(BattleInputOwner.ElementChoice);
            var failedSave = !checkpoints.LastSaveSucceeded;
            startWave.gameObject.SetActive(state.Phase == BattlePhase.Preparation);
            nextWave.gameObject.SetActive(state.Phase == BattlePhase.WaveComplete && !trialComplete && !choosing);
            var showResult = terminal && !battle.IsPaused;
            var resultReopened = showResult && !result.activeSelf;
            result.SetActive(showResult);
            SetNextMissionVisible(battle.OffersNextMission);
            SetRatingVisible(state.Phase == BattlePhase.Victory);
            saveWarning.SetActive(failedSave && !battle.IsPaused && !choosing);
            if (failedSave)
            {
                var rect = (RectTransform)saveWarning.transform;
                var belowStrip = !terminal && !pendingChoice && placement.ShowsBuildDrawer && placement.BuildDrawerAtTop;
                var warnOnLeft = belowStrip && placement.SelectedCellOnRight;
                PositionSaveWarning(rect, belowStrip, warnOnLeft, pendingChoice || terminal,
                    battle.OpeningFoxBanner != null && battle.OpeningFoxBanner.IsVisible);
            }
            retrySave.interactable = failedSave && canRetry;
            SetText(saveStatus, canRetry ? UiStrings.Get("battle.save.warning") :
                pendingChoice ? UiStrings.Get("battle.save.choose_element") : UiStrings.Get("battle.save.close_card"));
            SetText(pauseSave, UiStrings.Get(battle.IsBridgeTrial ? "diagnostics.save.disabled" :
                failedSave ? "pause.save.warning" : "pause.save.continue"));
            var finalSaveError = battle.FinalVictorySaveFailed;
            SetText(resultSave, finalSaveError ? UiStrings.Get("result.final.unsaved") :
                battle.CampaignSaveErrorKey is string campaignError ? UiStrings.Get(campaignError) :
                battle.NextMissionResetFailed ? UiStrings.Get("result.save.reset_failed") :
                failedSave ? UiStrings.Get("result.save.failed") : string.Empty);

            if (_heart != state.BaseHealth)
            {
                _heart = state.BaseHealth;
                heart.text = _heart.ToString();
                heart.color = _heart <= 5 ? new Color32(244, 151, 131, 255) : new Color32(245, 233, 209, 255);
            }
            if (_gold != state.Gold) { _gold = state.Gold; gold.text = _gold.ToString(); }
            if (_wave != state.WaveIndex || _waveCount != state.WaveCount)
            {
                _wave = state.WaveIndex;
                _waveCount = state.WaveCount;
                wave.fontSize = _waveCount >= 10 ? 19 : 22;
                wave.text = UiStrings.Format("battle.wave.counter", _wave + 1, _waveCount);
            }
            if (changedPhase)
                _shownPhase = state.Phase;
            var preview = state.Phase == BattlePhase.Preparation && state.WaveIndex > 0 &&
                !battle.IsPaused && battle.ActiveModalOwner == BattleInputOwner.None &&
                CampaignCatalog.ScheduleFor(battle.Simulation.Blessings?.ContentId) != null;
            SetText(phase, preview ? Preview(battle.Simulation.Waves[state.WaveIndex]) : state.Phase switch
            {
                BattlePhase.Preparation when !battle.IsPaused && battle.ActiveModalOwner == BattleInputOwner.None
                    => UiStrings.Get("battle.phase.place"),
                BattlePhase.Preparation => UiStrings.Get("battle.phase.preparation"),
                BattlePhase.Combat => UiStrings.Get("battle.phase.combat"),
                BattlePhase.WaveComplete => UiStrings.Get("battle.phase.wave_complete"),
                BattlePhase.Victory => UiStrings.Get("battle.victory"),
                _ => UiStrings.Get("battle.defeat")
            });
            if (!preview && _previewWave != null)
            {
                _previewWave = null;
                phase.fontSize = 20;
                ((RectTransform)phase.transform.parent).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 40);
            }
            if (!terminal) return;
            var won = state.Phase == BattlePhase.Victory;
            var changedLanguage = _resultLanguage != UiStrings.Language;
            var campaignStars = battle.CompletedCampaignStars;
            var changedCampaign = _resultCampaignStars != campaignStars;
            if (showResult && battle.WonCampaignFinal &&
                (resultReopened || changedPhase || changedLanguage || _showsFinalSaveError != finalSaveError))
            {
                _showsFinalSaveError = finalSaveError;
                SetText(resultMenu.GetComponentInChildren<Text>(), UiStrings.Get(finalSaveError
                    ? "result.final.leave_unsaved" : "campaign.final.map"));
                if (resultRetry != null)
                    SetText(resultRetry.GetComponentInChildren<Text>(), UiStrings.Get(finalSaveError
                        ? "result.final.retry_save" : "action.retry"));
            }
            if (changedPhase || changedLanguage || changedCampaign || _kills != state.Kills)
            {
                _kills = state.Kills;
                resultTitle.text = UiStrings.Get(campaignStars.HasValue ? "campaign.completed" :
                    trialComplete ? "battle.phase.wave_complete" : won ? "battle.victory" : "battle.defeat");
                if (campaignStars.HasValue) resultTitle.fontSize = 30;
                resultTitle.color = won || trialComplete ? new Color32(39, 77, 66, 255) : new Color32(127, 48, 55, 255);
            }
            if (changedPhase || changedLanguage || changedCampaign || !ReferenceEquals(_resultState, state) ||
                _resultHeart != _heart || _resultGold != _gold || _resultKills != _kills)
            {
                _resultState = state;
                _resultLanguage = UiStrings.Language;
                _resultCampaignStars = campaignStars;
                _resultHeart = _heart;
                _resultGold = _gold;
                _resultKills = _kills;
                var headline = trialComplete ? UiStrings.Get("mission.bridge_flyer_trial") :
                    won ? UiStrings.Format("result.rating", battle.Simulation.VictoryStars) : UiStrings.Get("result.defeat.reason");
                var details = UiStrings.Format("result.details", headline, _wave + 1, _waveCount, _kills, _heart, _gold);
                resultDetails.text = campaignStars is int total
                    ? details + "\n" + UiStrings.Format("campaign.final.stars", total, CampaignCatalog.MaximumStars)
                    : won ? details + "\n" + UiStrings.Get("result.rating.rules") : details;
            }
        }

        private void SetRatingVisible(bool visible)
        {
            if (_ratingLayout == visible) return;
            _ratingLayout = visible;
            var height = visible ? RatingDetailsExtraHeight : -RatingDetailsExtraHeight;
            var details = resultDetails.rectTransform;
            details.sizeDelta += new Vector2(0, height);
            resultSave.rectTransform.anchoredPosition -= new Vector2(0, height);
            var panel = (RectTransform)details.parent;
            var position = panel.anchoredPosition;
            if (visible) _unratedPanelY = position.y;
            position.y = visible ? 0f : _unratedPanelY;
            panel.anchoredPosition = position;
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, panel.rect.height + height);
        }

        internal void SetNextMissionVisible(bool visible)
        {
            if (resultNextMission == null || resultNextMission.gameObject.activeSelf == visible) return;
            var panel = (RectTransform)resultNextMission.transform.parent;
            var rowHeight = ((RectTransform)resultNextMission.transform).rect.height + 6f;
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                panel.rect.height + (visible ? rowHeight : -rowHeight));
            resultNextMission.gameObject.SetActive(visible);
        }

        // В подготовке показываем группы в порядке первого появления. Повторные пачки
        // одного типа важны для выбора момента Печати. Состав пересчитывается только при смене волны или языка.
        private string Preview(WaveDefinition definition)
        {
            if (_previewWave == definition && _previewLanguage == UiStrings.Language) return _previewText;
            _previewWave = definition;
            _previewLanguage = UiStrings.Language;
            var groups = definition.Groups.OrderBy(g => g.FirstSpawnTick).Select(g =>
            {
                var key = g.Enemy.Id.Value switch
                {
                    "shade" => "wave.shade",
                    BattleScenarioConfig.ArmoredShadeId => "wave.armored",
                    BattleScenarioConfig.SwarmId => "wave.swarm",
                    BattleScenarioConfig.FlyerId => "wave.flyer",
                    BossHudController.BossId => "wave.warden",
                    _ => throw new System.ArgumentException("Unknown campaign enemy.")
                };
                return UiStrings.Get(key) + (g.Count == 1 ? "" : " ×" + g.Count);
            }).ToArray();
            phase.fontSize = groups.Length == 1 ? 18 : 13;
            ((RectTransform)phase.transform.parent).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, groups.Length == 1 ? 40 : 52);
            _previewText = groups.Length switch
            {
                1 => groups[0],
                2 => string.Join("\n", groups),
                3 => groups[0] + " · " + groups[1] + "\n" + groups[2],
                _ => groups[0] + " · " + groups[1] + "\n" + groups[2] + " · " + groups[3]
            };
            return _previewText;
        }

        private void ToggleSpeed()
        {
            battle.TryToggleBattleSpeed();
            RefreshSpeed();
        }

        private void RefreshSpeed()
        {
            speedButton.gameObject.SetActive(battle.IsBattleSpeedAvailable);
            speedButton.interactable = battle.CanToggleBattleSpeed;
            var fast = battle.BattleSpeed == 2;
            speedLabel.text = fast ? UiStrings.Get("battle.speed.fast") : UiStrings.Get("battle.speed.normal");
            speedLabel.color = fast ? new Color32(127, 48, 55, 255) : new Color32(57, 37, 43, 255);
        }

        private void RefreshTutorialAction()
        {
            if (tutorialButton == null) return;
            var tutorial = battle.OpeningFoxBanner;
            var available = tutorial != null && tutorial.CanManageTutorial;
            tutorialButton.gameObject.SetActive(available);
            if (!available) return;
            var key = tutorial.IsTutorialInProgress ? "tutorial.skip" :
                tutorial.IsGuiding ? "tutorial.hide" : "tutorial.replay";
            SetText(tutorialButton.GetComponentInChildren<Text>(), UiStrings.Get(key));
        }

        private void ManageTutorial()
        {
            battle.OpeningFoxBanner.ManageTutorial();
            RefreshTutorialAction();
        }

        private void OpenReactions()
        {
            if (!battle.IsPaused) return;
            pauseDialog.SetActive(false);
            reactionsDialog.SetActive(true);
        }

        private void CloseReactions()
        {
            reactionsDialog.SetActive(false);
            pauseDialog.SetActive(true);
        }

        internal static void PositionSaveWarning(RectTransform rect, bool belowStrip, bool warnOnLeft,
            bool modal, bool openingFoxVisible)
        {
            var (anchor, offset) = (belowStrip, modal, openingFoxVisible) switch
            {
                (true, _, _) => (warnOnLeft ? Vector2.zero : Vector2.right, new Vector2(warnOnLeft ? 10 : -10, 8)),
                (_, true, _) => (Vector2.one, new Vector2(-10, -6)),
                (_, _, true) => (Vector2.up, new Vector2(10, -126)),
                _ => (Vector2.one, new Vector2(-82, -78))
            };
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = offset;
        }

        private BattleState _resultState;
        private int _resultHeart, _resultGold, _resultKills;

        private static void SetText(Text view, string value)
        {
            if (view.text != value) view.text = value;
        }
    }
}
