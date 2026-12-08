using System;
using System.IO;
using UnityEngine;
using Veilward.Infrastructure;

namespace Veilward.Presentation
{
    internal static class SwarmPlaytest
    {
        internal const string Argument = "-veilward-swarm";
        private const string AndroidExtra = "veilward_swarm";

        internal static bool Enabled { get; } = Debug.isDebugBuild && LaunchRequested();

        internal static string ProfilePath => GetProfilePath(UnityEngine.Application.persistentDataPath, Enabled);

        internal static string GetProfilePath(string root, bool enabled) =>
            enabled ? Path.Combine(root, WaveCheckpointCompatibility.ObservatorySwarmContentId) : root;

        internal static string NewGameContentId(BattleScenarioConfig scenario) =>
            Enabled && scenario.ScenarioContentId == WaveCheckpointCompatibility.ObservatoryContentId
                ? WaveCheckpointCompatibility.ObservatorySwarmContentId : scenario.NewGameContentId;

        private static bool LaunchRequested()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var intent = activity.Call<AndroidJavaObject>("getIntent");
            return intent.Call<bool>("getBooleanExtra", AndroidExtra, false);
#else
            return Array.IndexOf(Environment.GetCommandLineArgs(), Argument) >= 0;
#endif
        }
    }
}
