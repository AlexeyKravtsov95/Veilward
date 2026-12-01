using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine.Rendering;
using Veilward.Editor;

namespace Veilward.Tests.EditMode
{
    public sealed class AndroidBuildTests
    {
        [Test]
        public void And1_05_SavedProjectMatchesAndroidProductionContract()
        {
            AndroidBuild.ValidateProject();
            CollectionAssert.AreEqual(
                new[]
                {
                    "Assets/_Game/Scenes/Bootstrap.unity",
                    "Assets/_Game/Scenes/MainMenu.unity",
                    "Assets/_Game/Scenes/Battle.unity"
                },
                AndroidBuild.BuildScenes());
            Assert.That(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android), Is.EqualTo("com.veilward.spiritdefense"));
            Assert.That(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android), Is.EqualTo(ScriptingImplementation.IL2CPP));
            Assert.That(PlayerSettings.Android.targetArchitectures, Is.EqualTo(AndroidArchitecture.ARM64));
            Assert.That(PlayerSettings.Android.minSdkVersion, Is.EqualTo(AndroidSdkVersions.AndroidApiLevel29));
            Assert.That(PlayerSettings.Android.targetSdkVersion, Is.EqualTo(AndroidSdkVersions.AndroidApiLevel36));
            Assert.That(PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android), Is.False);
            CollectionAssert.AreEqual(
                new[] { GraphicsDeviceType.OpenGLES3 },
                PlayerSettings.GetGraphicsAPIs(BuildTarget.Android));
            Assert.That(PlayerSettings.allowedAutorotateToPortrait, Is.False);
            Assert.That(PlayerSettings.allowedAutorotateToPortraitUpsideDown, Is.False);
            Assert.That(PlayerSettings.allowedAutorotateToLandscapeLeft, Is.True);
            Assert.That(PlayerSettings.allowedAutorotateToLandscapeRight, Is.True);
            Assert.That(string.Equals(PlayerSettings.Android.appCategory.ToString(), "Game", StringComparison.OrdinalIgnoreCase), Is.True);
            Assert.That(PlayerSettings.Android.useCustomKeystore, Is.False);
            Assert.That(AndroidBuild.ApkFileName("0.1.0", 1), Is.EqualTo("veilward-0.1.0-vc1.apk"));
        }

        [Test]
        public void And1_06_IosContractRemainsUnchanged()
        {
            AndroidBuild.ValidateIosContractUnchanged();
            IosBuild.ValidateProject();
            Assert.That(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS), Is.EqualTo("com.veilward.spiritdefense"));
            Assert.That(PlayerSettings.iOS.targetOSVersionString, Is.EqualTo("17.0"));
            Assert.That(PlayerSettings.GetScriptingBackend(NamedBuildTarget.iOS), Is.EqualTo(ScriptingImplementation.IL2CPP));
            Assert.That(PlayerSettings.GetGraphicsAPIs(BuildTarget.iOS).Contains(GraphicsDeviceType.Metal), Is.True);
            Assert.That(PlayerSettings.iOS.appleDeveloperTeamID, Is.Empty);
            Assert.That(PlayerSettings.iOS.appleEnableAutomaticSigning, Is.False);
        }

        [TestCase("0.1.0", "1", 1)]
        [TestCase("1.2.3", "42", 42)]
        [TestCase("9999.99.99", "999999999", 999999999)]
        public void And1_01_AcceptsExplicitVersionAndVersionCode(string version, string versionCode, int expectedCode)
        {
            Assert.That(AndroidBuild.ValidateVersion(version, versionCode), Is.EqualTo(expectedCode));
        }

        [TestCase(null, "1")]
        [TestCase("1.0", "1")]
        [TestCase("1.0.0\n", "1")]
        [TestCase("../0.1.0", "1")]
        [TestCase("0.1.0", null)]
        [TestCase("0.1.0", "0")]
        [TestCase("0.1.0", "01")]
        [TestCase("0.1.0", "-1")]
        [TestCase("0.1.0", "1000000000")]
        [TestCase("0.1.0", "1\n")]
        public void And1_01_RejectsInvalidVersionAndVersionCode(string version, string versionCode)
        {
            Assert.Throws<ArgumentException>(() => AndroidBuild.ValidateVersion(version, versionCode));
        }
    }
}
