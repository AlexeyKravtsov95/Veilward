using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Veilward.Presentation
{
    /// <summary>
    /// Compact audio volume and mute settings panel supporting both modal mode (MainMenu)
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
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Text masterValue;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Text sfxValue;
        [SerializeField] private Button muteAllButton;
        [SerializeField] private Text muteAllLabel;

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
            RefreshLevel(masterSlider, masterValue, prefs.Master);
            RefreshLevel(volumeSlider, volumeValueText, prefs.Music, prefs.Muted);
            RefreshLevel(sfxSlider, sfxValue, prefs.Sfx);
            if (muteButtonLabel != null)
                muteButtonLabel.text = UiStrings.Get(prefs.Muted ? "audio.music_unmute" : "audio.music_mute");
            if (muteAllLabel != null)
                muteAllLabel.text = UiStrings.Get(prefs.AllMuted ? "audio.unmute_all" : "audio.mute_all");
        }

        private static void RefreshLevel(Slider slider, Text value, float level, bool muted = false)
        {
            if (slider != null) slider.SetValueWithoutNotify(level);
            if (value != null)
                value.text = muted ? UiStrings.Get("music.muted") :
                    UiStrings.Format("music.percent", Mathf.RoundToInt(level * 100f));
        }

        private void ToggleMuteAll()
        {
            if (!IsOpen) return;
            var prefs = CurrentPreferences();
            ApplyPreferences(prefs.WithAllMuted(!prefs.AllMuted));
        }

        private void SetMaster(float value)
        {
            if (!IsOpen) return;
            ApplyPreferences(CurrentPreferences().WithMaster(value));
            VeilwardMusicPlayer.Instance?.PlayEffect(SoundCue.Select);
        }

        private void SetSfx(float value)
        {
            if (!IsOpen) return;
            ApplyPreferences(CurrentPreferences().WithSfx(value));
            VeilwardMusicPlayer.Instance?.PlayEffect(SoundCue.Select);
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
            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(SetVolume);
            if (masterSlider != null) masterSlider.onValueChanged.AddListener(SetMaster);
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(SetSfx);
            if (muteAllButton != null) muteAllButton.onClick.AddListener(ToggleMuteAll);
        }

        private void UnwireListeners()
        {
            if (!_wired) return;
            _wired = false;
            if (openButton != null) openButton.onClick.RemoveListener(Open);
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
            if (muteButton != null) muteButton.onClick.RemoveListener(ToggleMute);
            if (volumeSlider != null) volumeSlider.onValueChanged.RemoveListener(SetVolume);
            if (masterSlider != null) masterSlider.onValueChanged.RemoveListener(SetMaster);
            if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(SetSfx);
            if (muteAllButton != null) muteAllButton.onClick.RemoveListener(ToggleMuteAll);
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
