using UnityEngine;
using UnityEngine.Audio;

namespace Veilward.Presentation
{
    public enum MusicTrack
    {
        Menu = 0,
        Battle = 1
    }

    public sealed class VeilwardMusicCatalog : ScriptableObject
    {
        public const string MasterVolumeParameter = "MasterVolume";
        public const string MusicVolumeParameter = "MusicVolume";
        public const string SfxVolumeParameter = "SfxVolume";

        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioClip menuMusic;
        [SerializeField] private AudioClip battleMusic;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioClip[] effects;
        [SerializeField] private AudioClip[] alternateShots;

        public AudioMixerGroup MusicGroup => musicGroup;
        public AudioMixerGroup SfxGroup => sfxGroup;

        internal AudioClip ClipFor(SoundCue cue, bool alternate)
        {
            var index = (int)cue;
            if (alternate && alternateShots != null && index < alternateShots.Length)
                return alternateShots[index];
            return effects != null && index < effects.Length ? effects[index] : null;
        }

        public AudioClip MenuMusic => menuMusic;
        public AudioClip BattleMusic => battleMusic;

        public AudioClip ClipFor(MusicTrack track) => track == MusicTrack.Battle ? battleMusic : menuMusic;
    }
}
