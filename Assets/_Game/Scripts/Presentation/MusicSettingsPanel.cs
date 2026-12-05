using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Veilward.Presentation
{
    /// <summary>
    /// Compact Music volume & mute settings panel supporting both modal mode (MainMenu)
    /// and inline mode (Battle Pause Dialog). Persists via AudioPreferences (outside checkpoints).
    /// </summary>
    public sealed class MusicSettingsPanel : MonoBehaviour
    {
        [SerializeField] private GameObject overlay;
        [SerializeField] private CanvasGroup underlyingActions;
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Text volumeValueText;
        [SerializeField] private Button muteButton;
        [SerializeField] private Text muteButtonLabel;

        private bool _dirty;
        private bool _wired;

        public bool IsModalMode => overlay != null;
        public bool IsOpen => IsModalMode ? overlay.activeSelf : gameObject.activeInHierarchy;
        public Slider VolumeSlider => volumeSlider;
        public Button MuteButton => muteButton;
        public Button OpenButton => openButton;
        public Button CloseButton => closeButton;

        private void Awake()
        {
            WireListeners();
        }

        private void OnEnable()
        {
            WireListeners();
            if (VeilwardMusicPlayer.Instance != null)
            {
                VeilwardMusicPlayer.Instance.PreferencesChanged += HandleExternalPreferencesChanged;
            }

            RefreshUi();
        }

        private void OnDisable()
        {
            if (VeilwardMusicPlayer.Instance != null)
            {
                VeilwardMusicPlayer.Instance.PreferencesChanged -= HandleExternalPreferencesChanged;
            }

            FlushIfDirty();
        }

        private void OnDestroy()
        {
            FlushIfDirty();
            UnwireListeners();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                FlushIfDirty();
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                FlushIfDirty();
            }
        }

        private void Update()
        {
            if (!IsModalMode || !IsOpen) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                HandleBackAction();
            }
        }

        public bool HandleBackAction()
        {
            if (!IsModalMode || !IsOpen) return false;
            Close();
            return true;
        }

        public void Open()
        {
            if (!IsModalMode || IsOpen) return;
            if (openButton != null && !openButton.IsInteractable()) return;

            RefreshUi();
            overlay.SetActive(true);
            if (underlyingActions != null)
            {
                underlyingActions.interactable = false;
                underlyingActions.blocksRaycasts = false;
            }

            SelectControl(closeButton);
        }

        public void Close()
        {
            if (!IsModalMode || !IsOpen) return;
            overlay.SetActive(false);
            if (underlyingActions != null)
            {
                underlyingActions.interactable = true;
                underlyingActions.blocksRaycasts = true;
            }

            FlushIfDirty();
            if (openButton != null && openButton.isActiveAndEnabled)
            {
                SelectControl(openButton);
            }
        }

        public void ToggleMute()
        {
            if (!IsOpen) return;
            var current = CurrentPreferences();
            ApplyPreferences(current.WithMuted(!current.Muted));
        }

        public void SetVolume(float linear)
        {
            if (!IsOpen) return;
            var current = CurrentPreferences();
            ApplyPreferences(current.WithMusic(linear));
        }

        public void RefreshUi()
        {
            var prefs = CurrentPreferences();
            if (volumeSlider != null)
            {
                volumeSlider.SetValueWithoutNotify(prefs.Music);
            }

            if (volumeValueText != null)
            {
                volumeValueText.text = prefs.Muted ? UiStrings.Get("music.muted") :
                    UiStrings.Format("music.percent", Mathf.RoundToInt(prefs.Music * 100f));
            }

            if (muteButtonLabel != null)
            {
                muteButtonLabel.text = UiStrings.Get(prefs.Muted ? "music.unmute" : "music.mute");
            }
        }

        private void HandleSliderChanged(float value)
        {
            SetVolume(value);
        }

        private void HandleExternalPreferencesChanged(AudioPreferences _)
        {
            RefreshUi();
        }

        private void ApplyPreferences(AudioPreferences value)
        {
            if (VeilwardMusicPlayer.Instance != null)
            {
                VeilwardMusicPlayer.Instance.SetPreferences(value, save: false);
            }
            else
            {
                value.Save();
            }

            _dirty = true;
            RefreshUi();
        }

        private AudioPreferences CurrentPreferences() =>
            VeilwardMusicPlayer.Instance != null
                ? VeilwardMusicPlayer.Instance.Preferences
                : AudioPreferences.Load();

        private void FlushIfDirty()
        {
            if (!_dirty) return;
            _dirty = false;
            if (VeilwardMusicPlayer.Instance != null)
            {
                VeilwardMusicPlayer.Instance.SavePreferences();
            }
            else
            {
                AudioPreferences.Load().Save();
            }
        }

        private void WireListeners()
        {
            if (_wired) return;
            _wired = true;
            if (openButton != null) openButton.onClick.AddListener(Open);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (muteButton != null) muteButton.onClick.AddListener(ToggleMute);
            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(HandleSliderChanged);
        }

        private void UnwireListeners()
        {
            if (!_wired) return;
            _wired = false;
            if (openButton != null) openButton.onClick.RemoveListener(Open);
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
            if (muteButton != null) muteButton.onClick.RemoveListener(ToggleMute);
            if (volumeSlider != null) volumeSlider.onValueChanged.RemoveListener(HandleSliderChanged);
        }

        private static void SelectControl(Selectable target)
        {
            if (target != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(target.gameObject);
            }
        }
    }
}
