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
        private const string ComparisonArgument = "-veilward-swarm-ab";
        private const string ComparisonAndroidExtra = "veilward_swarm_ab";
        private static bool _comparisonOpened;

        internal static bool Enabled { get; } = Debug.isDebugBuild && LaunchRequested();
        internal static ObservatorySwarmComparison Comparison { get; } =
            Debug.isDebugBuild ? ObservatorySwarmComparison.Parse(ReadComparisonArgument()) : null;

        internal static string ProfilePath => Comparison?.CreateStore(UnityEngine.Application.persistentDataPath).RootDirectory
            ?? GetProfilePath(UnityEngine.Application.persistentDataPath, Enabled);

        internal static string GetProfilePath(string root, bool enabled) =>
            enabled ? Path.Combine(root, WaveCheckpointCompatibility.ObservatorySwarmContentId) : root;

        internal static string NewGameContentId(BattleScenarioConfig scenario) =>
            scenario.ScenarioContentId == WaveCheckpointCompatibility.ObservatoryContentId
                ? Comparison?.ContentId ?? (Enabled ? WaveCheckpointCompatibility.ObservatorySwarmContentId : scenario.NewGameContentId)
                : scenario.NewGameContentId;

        internal static ObservatorySwarmComparison ConsumeComparison()
        {
            if (_comparisonOpened || Comparison == null) return null;
            _comparisonOpened = true;
            return Comparison;
        }

        private static string ReadComparisonArgument()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var intent = activity.Call<AndroidJavaObject>("getIntent");
            return intent.Call<string>("getStringExtra", ComparisonAndroidExtra);
#else
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, ComparisonArgument);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
#endif
        }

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
