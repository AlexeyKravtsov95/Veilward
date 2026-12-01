using System;
using UnityEngine;
using UnityEngine.UI;

namespace Veilward.Presentation
{
    public sealed class BattlePauseController : MonoBehaviour
    {
        [SerializeField] private BattleSceneController battle;
        [SerializeField] private BattlePlacementController placement;
        [SerializeField] private GameObject pauseOverlay;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button resumeButton;

        private bool _isPaused;
        private bool _applicationPaused;
        private bool _hasFocus = true;

        public bool IsPaused => _isPaused;
        public bool CanResume => _isPaused && !_applicationPaused && _hasFocus;

        private void Start()
        {
            ValidateReference(battle, nameof(battle));
            ValidateReference(placement, nameof(placement));
            ValidateReference(pauseOverlay, nameof(pauseOverlay));
            ValidateReference(pauseButton, nameof(pauseButton));
            ValidateReference(resumeButton, nameof(resumeButton));
            pauseButton.onClick.AddListener(Pause);
            resumeButton.onClick.AddListener(HandleResumeClicked);
            VeilwardMusicPlayer.Instance?.SetGameplayPaused(_isPaused);
            RefreshUi();
        }

        private void Update()
        {
            RefreshUi();
        }

        private void OnDestroy()
        {
            if (pauseButton != null)
            {
                pauseButton.onClick.RemoveListener(Pause);
            }

            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveListener(HandleResumeClicked);
            }
        }

        public void Pause()
        {
            if (_isPaused)
            {
                return;
            }

            _isPaused = true;
            VeilwardMusicPlayer.Instance?.SetGameplayPaused(true);
            if (battle != null) battle.FreezePresentationClock();
            if (placement != null)
            {
                placement.ClearSelection();
            }

            if (battle != null)
            {
                var choice = battle.GetComponent<ElementChoiceController>();
                if (choice != null) { choice.ClearPreview(); choice.Refresh(); }
                var inspector = battle.GetComponent<EnemyInspectorController>();
                if (inspector != null) inspector.ClearSelection();
            }
            RefreshUi();
        }

        public bool Resume()
        {
            if (!CanResume)
            {
                return false;
            }

            _isPaused = false;
            VeilwardMusicPlayer.Instance?.SetGameplayPaused(false);
            if (battle != null) battle.FreezePresentationClock();
            if (placement != null)
            {
                placement.SuppressPointerForCurrentFrame();
            }

            RefreshUi();
            return true;
        }

        public void OnApplicationPause(bool paused)
        {
            _applicationPaused = paused;
            if (paused)
            {
                Pause();
            }
            else
            {
                RefreshUi();
            }
        }

        public void OnApplicationFocus(bool focused)
        {
            _hasFocus = focused;
            if (!focused)
            {
                Pause();
            }
            else
            {
                RefreshUi();
            }
        }

        private void HandleResumeClicked()
        {
            Resume();
        }

        private void RefreshUi()
        {
            if (pauseOverlay != null)
            {
                pauseOverlay.SetActive(_isPaused);
            }

            if (pauseButton != null)
            {
                pauseButton.interactable = !_isPaused;
            }

            if (resumeButton != null)
            {
                resumeButton.interactable = CanResume;
            }
        }

        private static void ValidateReference(UnityEngine.Object value, string name)
        {
            if (value == null)
            {
                throw new InvalidOperationException($"Battle pause reference is required: {name}.");
            }
        }
    }
}
