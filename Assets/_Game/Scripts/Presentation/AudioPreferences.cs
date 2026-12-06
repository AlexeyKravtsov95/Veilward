using UnityEngine;

namespace Veilward.Presentation
{
    public readonly struct AudioPreferences
    {
        public const string Prefix = "Veilward.Audio.v1.";
        public const string MasterKey = Prefix + "Master";
        public const string MusicKey = Prefix + "Music";
        public const string SfxKey = Prefix + "Sfx";
        public const string MuteAllKey = Prefix + "MuteAll";
        public const string MuteKey = Prefix + "Mute";

        public const float DefaultMaster = 1f;
        public const float DefaultMusic = 0.70f;
        public const float DefaultSfx = .82f;
        public const float MinimumDecibels = -80f;

        public AudioPreferences(float master, float music, bool muted, float sfx = DefaultSfx, bool allMuted = false)
        {
            Master = Sanitize(master, DefaultMaster);
            Music = Sanitize(music, DefaultMusic);
            Muted = muted;
            Sfx = Sanitize(sfx, DefaultSfx);
            AllMuted = allMuted;
        }

        public float Master { get; }
        public float Music { get; }
        public bool Muted { get; }
        public float Sfx { get; }
        public bool AllMuted { get; }

        public AudioPreferences WithMusic(float music) => new AudioPreferences(Master, music, Muted, Sfx, AllMuted);
        public AudioPreferences WithMuted(bool muted) => new AudioPreferences(Master, Music, muted, Sfx, AllMuted);
        public AudioPreferences WithMaster(float master) => new AudioPreferences(master, Music, Muted, Sfx, AllMuted);
        public AudioPreferences WithSfx(float sfx) => new AudioPreferences(Master, Music, Muted, sfx, AllMuted);
        public AudioPreferences WithAllMuted(bool muted) => new AudioPreferences(Master, Music, Muted, Sfx, muted);

        public static AudioPreferences Load() => new AudioPreferences(
            PlayerPrefs.GetFloat(MasterKey, DefaultMaster),
            PlayerPrefs.GetFloat(MusicKey, DefaultMusic),
            PlayerPrefs.GetInt(MuteKey, 0) != 0,
            PlayerPrefs.GetFloat(SfxKey, DefaultSfx),
            PlayerPrefs.GetInt(MuteAllKey, 0) != 0);

        public void Save()
        {
            PlayerPrefs.SetFloat(MasterKey, Master);
            PlayerPrefs.SetFloat(MusicKey, Music);
            PlayerPrefs.SetFloat(SfxKey, Sfx);
            PlayerPrefs.SetInt(MuteAllKey, AllMuted ? 1 : 0);
            PlayerPrefs.SetInt(MuteKey, Muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static float ToDecibels(float linear)
        {
            if (float.IsNaN(linear) || float.IsInfinity(linear) || linear <= 0.0001f)
            {
                return MinimumDecibels;
            }

            var clamped = Mathf.Clamp01(linear);
            return Mathf.Clamp(20f * Mathf.Log10(clamped), MinimumDecibels, 0f);
        }

        private static float Sanitize(float value, float fallback) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp01(value);
    }
}
