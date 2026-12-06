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
        private readonly float[] _sourceGains = new float[MaxMusicSources];
        private AudioPreferences _preferences;
        private GameplaySound _effects;
        private int _activeIndex;
        private int _fadingOutIndex = -1;
        private MusicTrack _currentTrack;
        private bool _hasTrack;
        private bool _isCrossfading;
        private float _crossfadeElapsed;
        private float _fadeInStartGain;
        private float _fadeOutStartGain;

        private bool _mixerReady;
        private bool _mixerDirty = true;
        private bool _loggedMixerApplyFailure;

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
        public bool IsCrossfading => _isCrossfading;
        public bool IsMixerSynchronized => _mixerReady && !_mixerDirty;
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
            EnsureEffects();
            _preferences = AudioPreferences.Load();
            _mixerReady = false;
            _mixerDirty = true;
            ApplySourceMuteAndVolumes();
        }

        private void OnEnable()
        {
            if (_instance != this) return;
            AudioSettings.OnAudioConfigurationChanged -= HandleAudioConfigurationChanged;
            AudioSettings.OnAudioConfigurationChanged += HandleAudioConfigurationChanged;
            _mixerDirty = true;
            ApplySourceMuteAndVolumes();
            SynchronizePauseState();
        }

        private void OnDisable()
        {
            if (_instance != this) return;
            AudioSettings.OnAudioConfigurationChanged -= HandleAudioConfigurationChanged;
            ClearEffects();
        }

        private void Start()
        {
            if (_instance != this) return;
            _mixerReady = true;
            TryApplyMixerParameters();
            if (!_hasTrack)
            {
                BeginTrack(sceneTrack, immediate: true);
            }
        }

        private void Update()
        {
            if (_instance != this || _sources[0] == null) return;

            if (_mixerReady && _mixerDirty)
            {
                TryApplyMixerParameters();
            }

            EnforceSourceInvariants();
            _effects?.Advance(Time.unscaledTimeAsDouble, Time.unscaledDeltaTime);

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
                        _sourceGains[_fadingOutIndex] = 0f;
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
            AudioSettings.OnAudioConfigurationChanged -= HandleAudioConfigurationChanged;
            for (var i = 0; i < _sources.Length; i++)
            {
                if (_sources[i] != null)
                {
                    _sources[i].Stop();
                }

                _sourceGains[i] = 0f;
            }

            _instance = null;
        }

        public void SetPreferences(AudioPreferences value, bool save = false)
        {
            _preferences = value;
            if (ShouldMuteEffects()) ClearEffects();
            _mixerDirty = true;
            ApplySourceMuteAndVolumes();
            if (_mixerReady)
            {
                TryApplyMixerParameters();
            }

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

        internal void PlayEffect(SoundCue cue, float pan = 0f, bool alternate = false, bool restartHeart = false)
        {
            if (_effects == null || !isActiveAndEnabled || ShouldMuteEffects() || _applicationPaused || !_hasFocus ||
                (_gameplayPaused && cue != SoundCue.Select)) return;

            _effects.Play(cue, catalog.ClipFor(cue, alternate), pan, Time.unscaledTimeAsDouble, restartHeart);
        }

        internal void ClearEffects() => _effects?.Stop();

        private void EnsureEffects()
        {
            if (_effects == null && catalog != null && catalog.SfxGroup != null)
                _effects = new GameplaySound(transform, catalog.SfxGroup);
        }

        private bool ShouldMuteEffects() =>
            _preferences.AllMuted || _preferences.Master <= .0001f || _preferences.Sfx <= .0001f;

        public void SetGameplayPaused(bool paused)
        {
            if (_gameplayPaused == paused) return;
            _gameplayPaused = paused;
            if (paused) ClearEffects();
            SynchronizePauseState();
        }

        public void SetResultDucking(bool ducked)
        {
            _resultDucked = ducked;
        }

        public void OnApplicationPause(bool paused)
        {
            _applicationPaused = paused;
            if (paused) ClearEffects();
            SynchronizePauseState();
        }

        public void OnApplicationFocus(bool focused)
        {
            _hasFocus = focused;
            if (!focused) ClearEffects();
            SynchronizePauseState();
        }

        internal void NotifyAudioConfigurationChangedForTests(bool deviceWasChanged) =>
            HandleAudioConfigurationChanged(deviceWasChanged);

        private void HandleAudioConfigurationChanged(bool deviceWasChanged)
        {
            if (_instance != this) return;
            ClearEffects();
            _mixerDirty = true;
            ApplySourceMuteAndVolumes();
            if (_mixerReady)
            {
                TryApplyMixerParameters();
            }

            if (!_hasTrack || _sources[0] == null) return;

            if (IsEffectivelyPaused)
            {
                _sourcesPaused = true;
                for (var i = 0; i < _sources.Length; i++)
                {
                    if (_sources[i] != null && _sources[i].isPlaying)
                    {
                        _sources[i].Pause();
                    }
                }

                return;
            }

            _sourcesPaused = false;
            ResumeSourceAfterAudioReset(_sources[_activeIndex]);
            if (_isCrossfading && _fadingOutIndex >= 0 && _fadingOutIndex < _sources.Length)
            {
                ResumeSourceAfterAudioReset(_sources[_fadingOutIndex]);
            }
        }

        private static void ResumeSourceAfterAudioReset(AudioSource source)
        {
            if (source == null || source.clip == null || source.isPlaying) return;
            source.UnPause();
            if (!source.isPlaying)
            {
                source.Play();
            }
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

            BeginTrack(track, immediate: !_hasTrack, restartIfSame: restartIfSame);
        }

        private void HandleSceneTransfer(VeilwardMusicCatalog incomingCatalog, MusicTrack targetTrack)
        {
            if (incomingCatalog != null && catalog == null)
            {
                catalog = incomingCatalog;
                EnsureSources();
                EnsureEffects();
            }

            ClearEffects();

            // Leaving a paused or terminal Battle scene releases gameplay pause and clears the ducking
            // target, while keeping the current effective gain continuous across the crossfade.
            _gameplayPaused = false;
            _resultDucked = false;
            // Defer AudioMixer.SetFloat to Start/Update; never invoke SetFloat during scene Awake.
            _mixerDirty = true;

            ApplySourceMuteAndVolumes();
            SynchronizePauseState();

            if (!_hasTrack)
            {
                sceneTrack = targetTrack;
                if (_mixerReady)
                {
                    BeginTrack(targetTrack, immediate: true);
                }

                return;
            }

            if (_currentTrack == targetTrack)
            {
                // Returning or reloading the same track keeps single owner without duplicate sources
                // and lets _duckGain ramp smoothly back to 1.0 in Update().
                if (_sources[_activeIndex] != null && !_sources[_activeIndex].isPlaying && !IsEffectivelyPaused)
                {
                    _sources[_activeIndex].Play();
                }

                return;
            }

            BeginTrack(targetTrack, immediate: false);
        }

        private void BeginTrack(MusicTrack track, bool immediate, bool restartIfSame = false)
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
                _sourceGains[0] = 0f;
                _sourceGains[1] = 0f;
                _activeIndex = 0;
                _fadingOutIndex = -1;
                _isCrossfading = false;
                _crossfadeElapsed = CrossfadeSeconds;
                _fadeInStartGain = 0f;
                _fadeOutStartGain = 0f;

                var primary = _sources[_activeIndex];
                var initialGain = Mathf.Clamp01(_duckGain);
                _sourceGains[_activeIndex] = initialGain;
                ConfigureSourceForClip(primary, clip, initialGain);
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
            var incoming = _sources[incomingIndex];
            var canReuseIncoming = !restartIfSame &&
                incoming != null &&
                incoming.clip == clip &&
                (incoming.isPlaying || _sourcesPaused);

            // Preserve each source's current effective gain so ducked exits and mid-crossfade
            // reversals stay continuous without volume jumps or premature cuts.
            _fadeOutStartGain = Mathf.Clamp01(_sourceGains[outgoingIndex]);
            _fadeInStartGain = canReuseIncoming ? Mathf.Clamp01(_sourceGains[incomingIndex]) : 0f;

            _activeIndex = incomingIndex;
            _fadingOutIndex = outgoingIndex;
            _isCrossfading = true;
            _crossfadeElapsed = 0f;

            if (canReuseIncoming)
            {
                incoming.loop = true;
                incoming.pitch = 1f;
                incoming.spatialBlend = 0f;
                if (catalog != null && catalog.MusicGroup != null)
                {
                    incoming.outputAudioMixerGroup = catalog.MusicGroup;
                }

                incoming.mute = ShouldMuteMusic();
                if (!IsEffectivelyPaused)
                {
                    if (!incoming.isPlaying)
                    {
                        incoming.UnPause();
                        if (!incoming.isPlaying) incoming.Play();
                    }

                    _sourcesPaused = false;
                }
                else
                {
                    if (incoming.isPlaying) incoming.Pause();
                    _sourcesPaused = true;
                }
            }
            else
            {
                StopSource(incoming);
                _sourceGains[incomingIndex] = 0f;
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

            source.mute = ShouldMuteMusic();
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

        private bool TryApplyMixerParameters()
        {
            if (!_mixerReady)
            {
                _mixerDirty = true;
                return false;
            }

            if (catalog == null || catalog.MusicGroup == null || catalog.MusicGroup.audioMixer == null)
            {
                _mixerDirty = false;
                return false;
            }

            var mixer = catalog.MusicGroup.audioMixer;
            var masterOk = mixer.SetFloat(
                VeilwardMusicCatalog.MasterVolumeParameter,
                AudioPreferences.ToDecibels(_preferences.AllMuted ? 0f : _preferences.Master));
            var musicLinear = ShouldMuteMusic() ? 0f : _preferences.Music;
            var musicOk = mixer.SetFloat(
                VeilwardMusicCatalog.MusicVolumeParameter,
                AudioPreferences.ToDecibels(musicLinear));

            var sfxOk = mixer.SetFloat(
                VeilwardMusicCatalog.SfxVolumeParameter,
                AudioPreferences.ToDecibels(_preferences.Sfx));

            _mixerDirty = !(masterOk && musicOk && sfxOk);
            if (_mixerDirty)
            {
                if (!_loggedMixerApplyFailure)
                {
                    _loggedMixerApplyFailure = true;
                    Debug.LogWarning(
                        $"VeilwardMusicPlayer: AudioMixer.SetFloat failed (MasterVolume={masterOk}, MusicVolume={musicOk}, SfxVolume={sfxOk}).");
                }
            }
            else
            {
                _loggedMixerApplyFailure = false;
            }

            return !_mixerDirty;
        }

        private void ApplySourceMuteAndVolumes()
        {
            var muted = ShouldMuteMusic();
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
                // Equal-power crossfade starting from each source's preserved effective gain prevents
                // volume dips/spikes on normal transitions, ducked exits, and mid-crossfade reversals.
                var inCurve = Mathf.Sin(t * Mathf.PI * 0.5f);
                var outCurve = Mathf.Cos(t * Mathf.PI * 0.5f);
                var inGain = Mathf.Clamp01(Mathf.Lerp(_fadeInStartGain, _duckGain, inCurve));
                var outGain = Mathf.Clamp01(_fadeOutStartGain * outCurve);
                _sourceGains[_activeIndex] = inGain;
                _sourceGains[_fadingOutIndex] = outGain;
                active.volume = inGain;
                _sources[_fadingOutIndex].volume = outGain;
            }
            else
            {
                var gain = Mathf.Clamp01(_duckGain);
                _sourceGains[_activeIndex] = gain;
                active.volume = gain;
                var otherIndex = 1 - _activeIndex;
                _sourceGains[otherIndex] = 0f;
                if (_sources[otherIndex] != null)
                {
                    _sources[otherIndex].volume = 0f;
                }
            }
        }

        private bool ShouldMuteMusic() => _preferences.AllMuted || _preferences.Master <= .0001f ||
            _preferences.Muted || _preferences.Music <= .0001f;

        private static void StopSource(AudioSource source)
        {
            if (source == null) return;
            source.Stop();
            source.clip = null;
            source.volume = 0f;
        }
    }
}
