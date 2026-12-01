using UnityEngine;

namespace Veilward.Presentation
{
    public readonly struct AudioPreferences
    {
        public const string Prefix = "Veilward.Audio.v1.";
        public const string MasterKey = Prefix + "Master";
        public const string MusicKey = Prefix + "Music";
        public const string MuteKey = Prefix + "Mute";

        public const float DefaultMaster = 1f;
        public const float DefaultMusic = 0.70f;
        public const float MinimumDecibels = -80f;

        public AudioPreferences(float master, float music, bool muted)
        {
            Master = Sanitize(master, DefaultMaster);
            Music = Sanitize(music, DefaultMusic);
            Muted = muted;
        }

        public float Master { get; }
        public float Music { get; }
        public bool Muted { get; }

        public AudioPreferences WithMusic(float music) => new AudioPreferences(Master, music, Muted);
        public AudioPreferences WithMuted(bool muted) => new AudioPreferences(Master, Music, muted);
        public AudioPreferences WithMaster(float master) => new AudioPreferences(master, Music, Muted);

        public static AudioPreferences Load() => new AudioPreferences(
            PlayerPrefs.GetFloat(MasterKey, DefaultMaster),
            PlayerPrefs.GetFloat(MusicKey, DefaultMusic),
            PlayerPrefs.GetInt(MuteKey, 0) != 0);

        public void Save()
        {
            PlayerPrefs.SetFloat(MasterKey, Master);
            PlayerPrefs.SetFloat(MusicKey, Music);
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
