using UnityEngine;
using UnityEngine.Audio;

namespace Veilward.Presentation
{
    internal enum SoundCue
    {
        FlameShot, TideShot, GaleShot, StoneShot, SteamShot, StormShot,
        SteamBurst, StormChain, SealCast, SealHit, BossSpawn, BossDeath, BossLeak,
        WaveStart, WaveEnd, Victory, Defeat, Build, Upgrade, Sell, Select, HeartDamage
    }

    internal sealed class GameplaySound
    {
        internal const int CombatVoiceCount = 4;
        internal const int VoiceCount = 10;
        internal const int UiVoice = 7;

        private const int SealVoice = 4;
        private const int BossVoice = 5;
        private const int SignalVoice = 6;
        private const int SealHitVoice = 8;
        private const int HeartVoice = 9;
        private const float CriticalCombatGain = .42f;
        private const float CombatReleaseSeconds = .16f;
        private const double HeartInterval = .12;
        private const double TowerInterval = .22;
        private const double ReactionInterval = .18;

        private readonly AudioSource[] _voices = new AudioSource[VoiceCount];
        private readonly SoundCue[] _playing = new SoundCue[CombatVoiceCount];
        private readonly double[] _ends = new double[CombatVoiceCount];
        private readonly double[] _next = new double[(int)SoundCue.HeartDamage + 1];
        private double _combatDuckedUntil;
        private float _combatGain = 1f;

        internal GameplaySound(Transform owner, AudioMixerGroup group)
        {
            var root = new GameObject("SFX Voices").transform;
            root.SetParent(owner, false);
            for (var index = 0; index < _voices.Length; index++)
            {
                var voice = root.gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0f;
                voice.outputAudioMixerGroup = group;
                voice.priority = index < CombatVoiceCount ? 160 : 96;
                _voices[index] = voice;
            }
        }

        internal void Play(SoundCue cue, AudioClip clip, float pan, double now, bool restartHeart = false)
        {
            if (clip == null || (now < _next[(int)cue] && !restartHeart)) return;

            var slot = cue switch
            {
                <= SoundCue.StormChain => FindCombatVoice(cue, now),
                SoundCue.SealCast => SealVoice,
                SoundCue.SealHit => SealHitVoice,
                SoundCue.HeartDamage => HeartVoice,
                <= SoundCue.BossLeak => BossVoice,
                <= SoundCue.Defeat => SignalVoice,
                _ => UiVoice
            };
            if (slot < 0) return;

            var voice = _voices[slot];
            if (cue == SoundCue.Select && voice.isPlaying) return;
            Recycle(voice);
            voice.clip = clip;
            voice.panStereo = pan;
            voice.volume = GainFor(cue) * (slot < CombatVoiceCount ? _combatGain : 1f);
            voice.Play();

            if (slot < CombatVoiceCount)
            {
                _playing[slot] = cue;
                _ends[slot] = now + clip.length;
                _next[(int)cue] = now + (cue <= SoundCue.StormShot ? TowerInterval : ReactionInterval);
            }
            if (cue == SoundCue.Select) _next[(int)cue] = now + .3;
            if (cue == SoundCue.HeartDamage) _next[(int)cue] = now + HeartInterval;

            if (cue is SoundCue.SealCast or SoundCue.SealHit or SoundCue.HeartDamage)
            {
                _combatDuckedUntil = System.Math.Max(_combatDuckedUntil, now + clip.length);
                SetCombatGain(CriticalCombatGain, now);
            }
        }

        internal void Advance(double now, float unscaledDelta)
        {
            if (_combatGain < 1f && now >= _combatDuckedUntil)
                SetCombatGain(Mathf.MoveTowards(_combatGain, 1f, unscaledDelta / CombatReleaseSeconds), now);
        }

        private void SetCombatGain(float gain, double now)
        {
            if (_combatGain == gain) return;
            _combatGain = gain;
            for (var i = 0; i < CombatVoiceCount; i++)
            {
                if (_ends[i] > now) _voices[i].volume = GainFor(_playing[i]) * gain;
            }
        }

        private static float GainFor(SoundCue cue) => cue switch
        {
            SoundCue.SteamShot or SoundCue.StormShot => .11f,
            <= SoundCue.StormShot => .16f,
            <= SoundCue.StormChain => .22f,
            SoundCue.SealCast => .40f,
            SoundCue.SealHit => .47f,
            SoundCue.HeartDamage => .47f,
            <= SoundCue.BossLeak => .44f,
            SoundCue.Victory or SoundCue.Defeat => .43f,
            <= SoundCue.WaveEnd => .31f,
            SoundCue.Select => .18f,
            _ => .32f
        };

        internal void Stop()
        {
            foreach (var voice in _voices) Recycle(voice);
            System.Array.Clear(_ends, 0, _ends.Length);
            System.Array.Clear(_next, 0, _next.Length);
            _combatDuckedUntil = 0;
            _combatGain = 1f;
        }

        private int FindCombatVoice(SoundCue cue, double now)
        {
            var idle = -1;
            var replace = -1;
            var reaction = cue > SoundCue.StormShot;
            for (var i = 0; i < CombatVoiceCount; i++)
            {
                if (_ends[i] <= now)
                {
                    if (idle == -1) idle = i;
                    continue;
                }

                if (_playing[i] == cue) return -1;
                if (reaction && _playing[i] <= SoundCue.StormShot &&
                    (replace == -1 || _ends[i] < _ends[replace]))
                    replace = i;
            }
            return idle >= 0 ? idle : replace;
        }

        private static void Recycle(AudioSource voice)
        {
            voice.Stop();
            voice.clip = null;
            voice.loop = false;
            voice.pitch = 1f;
            voice.panStereo = 0f;
            voice.volume = 0f;
        }
    }
}
