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

        public AudioMixerGroup MusicGroup => musicGroup;
        public AudioClip MenuMusic => menuMusic;
        public AudioClip BattleMusic => battleMusic;

        public AudioClip ClipFor(MusicTrack track) => track == MusicTrack.Battle ? battleMusic : menuMusic;
    }
}
