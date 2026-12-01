using UnityEngine;

namespace Veilward.Presentation
{
    /// <summary>
    /// Centralized user-facing labels for music settings, prepared for EN/RU localization (#50).
    /// </summary>
    public static class MusicUiStrings
    {
        public const string MusicButtonLabel = "Music";
        public const string MusicTitle = "Music";
        public const string VolumeLabel = "Volume";
        public const string MuteLabel = "Mute";
        public const string UnmuteLabel = "Unmute";
        public const string MutedState = "Muted";
        public const string CloseLabel = "Close";

        public static string FormatVolume(AudioPreferences preferences) =>
            preferences.Muted ? MutedState : $"{Mathf.RoundToInt(preferences.Music * 100f)}%";
    }
}
