using System;
using UnityEngine;
using UnityEngine.Audio;

namespace Veilward.Presentation
{
    /// <summary>
    /// Single persistent music owner across MainMenu and Battle with at most 2 AudioSources
    /// for smooth equal-power crossfades, pause/background freezing, 2x invariance, and result ducking.
    /// </summary>
    [DefaultExecutionOrder(-120)]
    public sealed class VeilwardMusicPlayer : MonoBehaviour
    {
        public const int MaxMusicSources = 2;
        public const float CrossfadeSeconds = 0.75f;
        public const float ResultDuckGain = 0.32f;
        public const float ResultDuckFadeSeconds = 1.0f;

        [SerializeField] private VeilwardMusicCatalog catalog;
        [SerializeField] private MusicTrack sceneTrack = MusicTrack.Menu;

        private static VeilwardMusicPlayer _instance;

        private readonly AudioSource[] _sources = new AudioSource[MaxMusicSources];
        private AudioPreferences _preferences;
        private int _activeIndex;
        private int _fadingOutIndex = -1;
        private MusicTrack _currentTrack;
        private bool _hasTrack;
        private bool _isCrossfading;
        private float _crossfadeElapsed;

        private bool _gameplayPaused;
        private bool _applicationPaused;
        private bool _hasFocus = true;
        private bool _sourcesPaused;

        private bool _resultDucked;
        private float _duckGain = 1f;

        public static VeilwardMusicPlayer Instance => _instance;
        public VeilwardMusicCatalog Catalog => catalog;
        public MusicTrack CurrentTrack => _currentTrack;
        public AudioPreferences Preferences => _preferences;
        public bool IsGameplayPaused => _gameplayPaused;
        public bool IsEffectivelyPaused => _gameplayPaused || _applicationPaused || !_hasFocus;
        public bool IsResultDucked => _resultDucked;
        public float CurrentDuckGain => _duckGain;
        public int SourceCount => _sources[0] != null && _sources[1] != null ? MaxMusicSources : 0;
        public AudioSource ActiveSource => _sources[_activeIndex];
        public AudioSource SecondarySource => _sources[1 - _activeIndex];

        public event Action<AudioPreferences> PreferencesChanged;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                _instance.HandleSceneTransfer(catalog, sceneTrack);
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            _instance = this;
            if (UnityEngine.Application.isPlaying)
            {
                DontDestroyOnLoad(gameObject);
            }

            EnsureSources();
            _preferences = AudioPreferences.Load();
            ApplyPreferencesToMixerAndSources();
            BeginTrack(sceneTrack, immediate: true);
        }

        private void OnEnable()
        {
            if (_instance != this) return;
            ApplyPreferencesToMixerAndSources();
            SynchronizePauseState();
        }

        private void Update()
        {
            if (_instance != this || _sources[0] == null) return;

            EnforceSourceInvariants();

            if (IsEffectivelyPaused)
            {
                SynchronizePauseState();
                return;
            }

            SynchronizePauseState();

            var unscaledDelta = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (unscaledDelta <= 0f)
            {
                ApplySourceVolumes();
                return;
            }

            if (_isCrossfading)
            {
                _crossfadeElapsed += unscaledDelta;
                if (_crossfadeElapsed >= CrossfadeSeconds)
                {
                    _isCrossfading = false;
                    _crossfadeElapsed = CrossfadeSeconds;
                    if (_fadingOutIndex >= 0)
                    {
                        StopSource(_sources[_fadingOutIndex]);
                        _fadingOutIndex = -1;
                    }
                }
            }

            var targetDuck = _resultDucked ? ResultDuckGain : 1f;
            if (!Mathf.Approximately(_duckGain, targetDuck))
            {
                var step = (1f - ResultDuckGain) * (unscaledDelta / ResultDuckFadeSeconds);
                _duckGain = Mathf.MoveTowards(_duckGain, targetDuck, step);
            }

            ApplySourceVolumes();
        }

        private void OnDestroy()
        {
            if (_instance != this) return;
            for (var i = 0; i < _sources.Length; i++)
            {
                if (_sources[i] != null)
                {
                    _sources[i].Stop();
                }
            }

            _instance = null;
        }

        public void SetPreferences(AudioPreferences value, bool save = false)
        {
            _preferences = value;
            ApplyPreferencesToMixerAndSources();
            if (save)
            {
                _preferences.Save();
            }

            PreferencesChanged?.Invoke(_preferences);
        }

        public void SavePreferences()
        {
            _preferences.Save();
        }

        public void SetGameplayPaused(bool paused)
        {
            if (_gameplayPaused == paused) return;
            _gameplayPaused = paused;
            SynchronizePauseState();
        }

        public void SetResultDucking(bool ducked)
        {
            _resultDucked = ducked;
        }

        public void OnApplicationPause(bool paused)
        {
            _applicationPaused = paused;
            SynchronizePauseState();
        }

        public void OnApplicationFocus(bool focused)
        {
            _hasFocus = focused;
            SynchronizePauseState();
        }

        public void RequestTrack(MusicTrack track, bool restartIfSame = false)
        {
            if (_sources[0] == null) EnsureSources();
            if (_hasTrack && _currentTrack == track && !restartIfSame)
            {
                if (_sources[_activeIndex] != null && !_sources[_activeIndex].isPlaying && !IsEffectivelyPaused)
                {
                    _sources[_activeIndex].Play();
                }

                return;
            }

            BeginTrack(track, immediate: !_hasTrack);
        }

        private void HandleSceneTransfer(VeilwardMusicCatalog incomingCatalog, MusicTrack targetTrack)
        {
            if (incomingCatalog != null && catalog == null)
            {
                catalog = incomingCatalog;
                EnsureSources();
            }

            // Leaving a paused or terminal Battle scene always resets gameplay pause and result ducking.
            _gameplayPaused = false;
            _resultDucked = false;
            if (targetTrack == MusicTrack.Menu)
            {
                _duckGain = 1f;
            }

            ApplyPreferencesToMixerAndSources();
            SynchronizePauseState();

            if (_hasTrack && _currentTrack == targetTrack)
            {
                // Returning or reloading the same track keeps single owner without duplicate sources.
                _duckGain = 1f;
                ApplySourceVolumes();
                return;
            }

            BeginTrack(targetTrack, immediate: false);
        }

        private void BeginTrack(MusicTrack track, bool immediate)
        {
            EnsureSources();
            if (catalog == null) return;

            var clip = catalog.ClipFor(track);
            if (clip == null) return;

            _currentTrack = track;
            _hasTrack = true;

            if (immediate || _sources[_activeIndex].clip == null)
            {
                StopSource(_sources[0]);
                StopSource(_sources[1]);
                _activeIndex = 0;
                _fadingOutIndex = -1;
                _isCrossfading = false;
                _crossfadeElapsed = CrossfadeSeconds;

                var primary = _sources[_activeIndex];
                ConfigureSourceForClip(primary, clip, _duckGain);
                if (!IsEffectivelyPaused)
                {
                    primary.Play();
                    _sourcesPaused = false;
                }
                else
                {
                    primary.Play();
                    primary.Pause();
                    _sourcesPaused = true;
                }

                return;
            }

            var outgoingIndex = _activeIndex;
            var incomingIndex = 1 - _activeIndex;
            StopSource(_sources[incomingIndex]);

            _activeIndex = incomingIndex;
            _fadingOutIndex = outgoingIndex;
            _isCrossfading = true;
            _crossfadeElapsed = 0f;

            var incoming = _sources[incomingIndex];
            ConfigureSourceForClip(incoming, clip, 0f);
            if (!IsEffectivelyPaused)
            {
                incoming.Play();
                _sourcesPaused = false;
            }
            else
            {
                incoming.Play();
                incoming.Pause();
                _sourcesPaused = true;
            }

            ApplySourceVolumes();
        }

        private void EnsureSources()
        {
            var existing = GetComponents<AudioSource>();
            for (var i = 0; i < MaxMusicSources; i++)
            {
                var source = i < existing.Length ? existing[i] : gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0f;
                source.pitch = 1f;
                source.ignoreListenerPause = false;
                if (catalog != null && catalog.MusicGroup != null)
                {
                    source.outputAudioMixerGroup = catalog.MusicGroup;
                }

                _sources[i] = source;
            }

            // Destroy any unexpected extra AudioSource components on this owner so <= 2 always holds.
            for (var i = MaxMusicSources; i < existing.Length; i++)
            {
                if (UnityEngine.Application.isPlaying) Destroy(existing[i]);
                else DestroyImmediate(existing[i]);
            }
        }

        private void ConfigureSourceForClip(AudioSource source, AudioClip clip, float initialVolume)
        {
            source.clip = clip;
            source.loop = true;
            source.pitch = 1f;
            source.spatialBlend = 0f;
            source.time = 0f;
            source.volume = Mathf.Clamp01(initialVolume);
            if (catalog != null && catalog.MusicGroup != null)
            {
                source.outputAudioMixerGroup = catalog.MusicGroup;
            }

            source.mute = ShouldMuteSources();
        }

        private void EnforceSourceInvariants()
        {
            for (var i = 0; i < _sources.Length; i++)
            {
                var source = _sources[i];
                if (source == null) continue;
                if (!Mathf.Approximately(source.pitch, 1f)) source.pitch = 1f;
                if (!source.loop) source.loop = true;
            }
        }

        private void SynchronizePauseState()
        {
            var shouldPause = IsEffectivelyPaused;
            if (shouldPause == _sourcesPaused) return;
            _sourcesPaused = shouldPause;

            for (var i = 0; i < _sources.Length; i++)
            {
                var source = _sources[i];
                if (source == null || source.clip == null) continue;
                if (shouldPause)
                {
                    if (source.isPlaying) source.Pause();
                }
                else
                {
                    if (i == _activeIndex || (i == _fadingOutIndex && _isCrossfading))
                    {
                        source.UnPause();
                        if (!source.isPlaying) source.Play();
                    }
                }
            }
        }

        private void ApplyPreferencesToMixerAndSources()
        {
            var muted = ShouldMuteSources();
            if (catalog != null && catalog.MusicGroup != null && catalog.MusicGroup.audioMixer != null)
            {
                var mixer = catalog.MusicGroup.audioMixer;
                var masterLinear = _preferences.Muted ? 0f : _preferences.Master;
                var musicLinear = muted ? 0f : _preferences.Music;
                mixer.SetFloat(VeilwardMusicCatalog.MasterVolumeParameter, AudioPreferences.ToDecibels(masterLinear));
                mixer.SetFloat(VeilwardMusicCatalog.MusicVolumeParameter, AudioPreferences.ToDecibels(musicLinear));
            }

            for (var i = 0; i < _sources.Length; i++)
            {
                if (_sources[i] != null)
                {
                    _sources[i].mute = muted;
                }
            }

            ApplySourceVolumes();
        }

        private void ApplySourceVolumes()
        {
            var active = _sources[_activeIndex];
            if (active == null) return;

            if (_isCrossfading && _fadingOutIndex >= 0 && _sources[_fadingOutIndex] != null)
            {
                var t = Mathf.Clamp01(_crossfadeElapsed / CrossfadeSeconds);
                // Equal-power crossfade prevents volume dip or sum spike at midpoint.
                var inGain = Mathf.Sin(t * Mathf.PI * 0.5f);
                var outGain = Mathf.Cos(t * Mathf.PI * 0.5f);
                active.volume = Mathf.Clamp01(inGain * _duckGain);
                _sources[_fadingOutIndex].volume = Mathf.Clamp01(outGain * _duckGain);
            }
            else
            {
                active.volume = Mathf.Clamp01(_duckGain);
                var other = _sources[1 - _activeIndex];
                if (other != null) other.volume = 0f;
            }
        }

        private bool ShouldMuteSources() =>
            _preferences.Muted || _preferences.Master <= 0.0001f || _preferences.Music <= 0.0001f;

        private static void StopSource(AudioSource source)
        {
            if (source == null) return;
            source.Stop();
            source.clip = null;
            source.volume = 0f;
        }
    }
}
