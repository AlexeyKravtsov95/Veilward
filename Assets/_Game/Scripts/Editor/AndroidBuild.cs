using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using Veilward.Presentation;

namespace Veilward.Editor
{
    public static class AndroidBuild
    {
        public const string ExpectedUnityVersion = "6000.3.28f1";
        public const string ExpectedApplicationId = "com.veilward.spiritdefense";
        public const string ExpectedContentId = "eight-wave-ability-boss-v4";
        public const string ExpectedScenarioPath = "Assets/_Game/Configs/EightWaveAbilityBossV3.asset";
        public const AndroidSdkVersions ExpectedMinSdk = AndroidSdkVersions.AndroidApiLevel29;
        public const AndroidSdkVersions ExpectedTargetSdk = AndroidSdkVersions.AndroidApiLevel36;
        public const GraphicsDeviceType ExpectedGraphicsApi = GraphicsDeviceType.OpenGLES3;

        private static readonly string[] Scenes =
        {
            "Assets/_Game/Scenes/Bootstrap.unity",
            "Assets/_Game/Scenes/MainMenu.unity",
            "Assets/_Game/Scenes/Battle.unity"
        };

        public static string[] BuildScenes() => (string[])Scenes.Clone();

        public static int ValidateVersion(string version, string versionCode)
        {
            if (version == null || !Regex.IsMatch(version, @"\A[0-9]{1,4}\.[0-9]{1,2}\.[0-9]{1,2}\z") ||
                versionCode == null || !Regex.IsMatch(versionCode, @"\A[1-9][0-9]{0,8}\z") ||
                !int.TryParse(versionCode, out var parsed) || parsed <= 0)
            {
                throw new ArgumentException("Explicit version (major.minor.patch) and versionCode (1..999999999) required.");
            }

            return parsed;
        }

        public static void ValidateProject()
        {
            if (UnityEngine.Application.unityVersion != ExpectedUnityVersion)
                throw new InvalidOperationException($"Unity {ExpectedUnityVersion} required.");

            if (!EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).SequenceEqual(Scenes))
                throw new InvalidOperationException("Enabled scenes must be Bootstrap, MainMenu, Battle in that order.");

            var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(ExpectedScenarioPath);
            if (config == null || config.NewGameContentId != ExpectedContentId)
                throw new InvalidOperationException("Production content v4 required.");
            config.CreateSessionSimulation(config.NewGameContentId);

            var errors = BattleAssetValidator.ValidateSavedMainMenu()
                .Concat(BattleAssetValidator.ValidateSavedBattle())
                .ToArray();
            if (errors.Length > 0)
                throw new InvalidOperationException(string.Join("\n", errors));

            if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) != ExpectedApplicationId)
                throw new InvalidOperationException($"Android application identifier must be {ExpectedApplicationId}.");

            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP)
                throw new InvalidOperationException("Android scripting backend must be IL2CPP.");

            if (PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
                throw new InvalidOperationException("Android target architectures must be ARM64 only.");

            if (PlayerSettings.Android.minSdkVersion != ExpectedMinSdk)
                throw new InvalidOperationException($"Android minSdkVersion must be {(int)ExpectedMinSdk}.");

            if (PlayerSettings.Android.targetSdkVersion != ExpectedTargetSdk)
                throw new InvalidOperationException($"Android targetSdkVersion must be {(int)ExpectedTargetSdk}.");

            if (PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android))
                throw new InvalidOperationException("Android graphics APIs must be explicit (not automatic).");

            var apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            if (apis == null || apis.Length != 1 || apis[0] != ExpectedGraphicsApi)
                throw new InvalidOperationException($"Android graphics API baseline must be [{ExpectedGraphicsApi}].");

            if (PlayerSettings.allowedAutorotateToPortrait ||
                PlayerSettings.allowedAutorotateToPortraitUpsideDown ||
                !PlayerSettings.allowedAutorotateToLandscapeLeft ||
                !PlayerSettings.allowedAutorotateToLandscapeRight)
                throw new InvalidOperationException("Both LandscapeLeft and LandscapeRight orientations (without portrait) are required.");

            if (!string.Equals(PlayerSettings.Android.appCategory.ToString(), "Game", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Android app category must be Game (actual: {PlayerSettings.Android.appCategory}).");

            if (PlayerSettings.Android.useCustomKeystore)
                throw new InvalidOperationException("ANDROID.1 local APK builds must not commit or require a custom release keystore.");

            ValidateIosContractUnchanged();
        }

        public static void ValidateIosContractUnchanged()
        {
            if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS) != ExpectedApplicationId)
                throw new InvalidOperationException("iOS application identifier contract changed unexpectedly.");
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.iOS) != ScriptingImplementation.IL2CPP)
                throw new InvalidOperationException("iOS scripting backend contract changed unexpectedly.");
            if (PlayerSettings.iOS.targetOSVersionString != "17.0")
                throw new InvalidOperationException("iOS target OS version contract changed unexpectedly.");
            var iosApis = PlayerSettings.GetGraphicsAPIs(BuildTarget.iOS);
            if (iosApis == null || !iosApis.Contains(GraphicsDeviceType.Metal))
                throw new InvalidOperationException("iOS Metal graphics API contract changed unexpectedly.");
            if (!string.IsNullOrEmpty(PlayerSettings.iOS.appleDeveloperTeamID) || PlayerSettings.iOS.appleEnableAutomaticSigning)
                throw new InvalidOperationException("iOS signing settings must remain empty in repository.");
        }

        public static string ApkFileName(string version, int versionCode) => $"veilward-{version}-vc{versionCode}.apk";

        public static void Export()
        {
            var exitCode = 1;
            try
            {
                var version = Environment.GetEnvironmentVariable("VEILWARD_ANDROID_VERSION");
                var versionCodeRaw = Environment.GetEnvironmentVariable("VEILWARD_ANDROID_VERSION_CODE");
                var output = Environment.GetEnvironmentVariable("VEILWARD_ANDROID_OUTPUT");
                var source = Environment.GetEnvironmentVariable("VEILWARD_SOURCE_SHA");
                var development = string.Equals(
                    Environment.GetEnvironmentVariable("VEILWARD_ANDROID_DEVELOPMENT"),
                    "1",
                    StringComparison.Ordinal);

                var versionCode = ValidateVersion(version, versionCodeRaw);
                if (string.IsNullOrEmpty(output) || string.IsNullOrEmpty(source) || !Regex.IsMatch(source, @"\A[0-9a-f]{40}\z"))
                    throw new ArgumentException("Use Scripts/export-android.py for output/source provenance.");

                ValidateProject();

                if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                    throw new InvalidOperationException("Android Build Support is required.");

                Build(output, version, versionCode, source, development);
                exitCode = 0;
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }

            EditorApplication.Exit(exitCode);
        }

        private static void Build(string output, string version, int versionCode, string source, bool development)
        {
            var target = NamedBuildTarget.Android;
            var oldVersion = PlayerSettings.bundleVersion;
            var oldVersionCode = PlayerSettings.Android.bundleVersionCode;
            var oldAppId = PlayerSettings.GetApplicationIdentifier(target);
            var oldBackend = PlayerSettings.GetScriptingBackend(target);
            var oldArch = PlayerSettings.Android.targetArchitectures;
            var oldMinSdk = PlayerSettings.Android.minSdkVersion;
            var oldTargetSdk = PlayerSettings.Android.targetSdkVersion;
            var oldApis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            var oldAutomatic = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android);
            var oldCustomKeystore = PlayerSettings.Android.useCustomKeystore;
            var oldOrientation = PlayerSettings.defaultInterfaceOrientation;
            var oldPortrait = PlayerSettings.allowedAutorotateToPortrait;
            var oldPortraitUpsideDown = PlayerSettings.allowedAutorotateToPortraitUpsideDown;
            var oldLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeLeft;
            var oldLandscapeRight = PlayerSettings.allowedAutorotateToLandscapeRight;
            var oldBuildAppBundle = EditorUserBuildSettings.buildAppBundle;
            var oldAndroidBuildSystem = EditorUserBuildSettings.androidBuildSystem;

            try
            {
                Directory.CreateDirectory(output);

                PlayerSettings.bundleVersion = version;
                PlayerSettings.Android.bundleVersionCode = versionCode;
                PlayerSettings.SetApplicationIdentifier(target, ExpectedApplicationId);
                PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.Android.minSdkVersion = ExpectedMinSdk;
                PlayerSettings.Android.targetSdkVersion = ExpectedTargetSdk;
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { ExpectedGraphicsApi });
                PlayerSettings.Android.useCustomKeystore = false;
                // Emit sensorLandscape (screenOrientation=6) in AndroidManifest while keeping ProjectSettings/iOS untouched.
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
                PlayerSettings.allowedAutorotateToPortrait = false;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                PlayerSettings.allowedAutorotateToLandscapeLeft = true;
                PlayerSettings.allowedAutorotateToLandscapeRight = true;
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;

                var apkName = ApkFileName(version, versionCode);
                var apkPath = Path.Combine(output, apkName);
                var buildOptions = BuildOptions.StrictMode;
                if (development) buildOptions |= BuildOptions.Development;

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = BuildScenes(),
                    locationPathName = apkPath,
                    target = BuildTarget.Android,
                    options = buildOptions
                });

                if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0)
                    throw new InvalidOperationException($"Android APK build failed: {report.summary.result}; errors={report.summary.totalErrors}");

                if (!File.Exists(apkPath))
                    throw new InvalidOperationException("Android APK build reported success but APK file is missing.");

                var fileInfo = new FileInfo(apkPath);
                var apkSha256 = ComputeSha256(apkPath);
                var receipt = JsonUtility.ToJson(new Receipt
                {
                    sourceSHA = source,
                    version = version,
                    versionCode = versionCode,
                    applicationId = ExpectedApplicationId,
                    unityVersion = UnityEngine.Application.unityVersion,
                    minSdk = (int)ExpectedMinSdk,
                    targetSdk = (int)ExpectedTargetSdk,
                    abi = "arm64-v8a",
                    targetArchitectures = AndroidArchitecture.ARM64.ToString(),
                    scriptingBackend = ScriptingImplementation.IL2CPP.ToString(),
                    graphicsApis = new[] { ExpectedGraphicsApi.ToString() },
                    scenes = BuildScenes(),
                    contentId = ExpectedContentId,
                    scenarioPath = ExpectedScenarioPath,
                    signingMode = "debug-local",
                    developmentBuild = development,
                    apkFileName = apkName,
                    apkSizeBytes = fileInfo.Length,
                    apkSha256 = apkSha256,
                    warnings = report.summary.totalWarnings,
                    profile = "production",
                    purpose = "ANDROID.1 local APK build"
                }, true);

                File.WriteAllText(Path.Combine(output, "veilward-android-build.json"), receipt + "\n");
            }
            finally
            {
                EditorUserBuildSettings.androidBuildSystem = oldAndroidBuildSystem;
                EditorUserBuildSettings.buildAppBundle = oldBuildAppBundle;
                PlayerSettings.allowedAutorotateToLandscapeRight = oldLandscapeRight;
                PlayerSettings.allowedAutorotateToLandscapeLeft = oldLandscapeLeft;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown = oldPortraitUpsideDown;
                PlayerSettings.allowedAutorotateToPortrait = oldPortrait;
                PlayerSettings.defaultInterfaceOrientation = oldOrientation;
                PlayerSettings.Android.useCustomKeystore = oldCustomKeystore;
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, oldApis);
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, oldAutomatic);
                PlayerSettings.Android.targetSdkVersion = oldTargetSdk;
                PlayerSettings.Android.minSdkVersion = oldMinSdk;
                PlayerSettings.Android.targetArchitectures = oldArch;
                PlayerSettings.SetScriptingBackend(target, oldBackend);
                PlayerSettings.SetApplicationIdentifier(target, oldAppId);
                PlayerSettings.Android.bundleVersionCode = oldVersionCode;
                PlayerSettings.bundleVersion = oldVersion;
            }
        }

        private static string ComputeSha256(string path)
        {
            using var stream = File.OpenRead(path);
            using var sha = SHA256.Create();
            var hash = sha.ComputeHash(stream);
            return BitConverter.ToString(hash).Replace("-", string.Empty).ToLowerInvariant();
        }

        [Serializable]
        private sealed class Receipt
        {
            public string sourceSHA;
            public string version;
            public int versionCode;
            public string applicationId;
            public string unityVersion;
            public int minSdk;
            public int targetSdk;
            public string abi;
            public string targetArchitectures;
            public string scriptingBackend;
            public string[] graphicsApis;
            public string[] scenes;
            public string contentId;
            public string scenarioPath;
            public string signingMode;
            public bool developmentBuild;
            public string apkFileName;
            public long apkSizeBytes;
            public string apkSha256;
            public int warnings;
            public string profile;
            public string purpose;
        }
    }
}
