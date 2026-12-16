using System;
using System.Collections;
using System.Reflection;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Veilward.Presentation;
using Object = UnityEngine.Object;

namespace Veilward.Tests.PlayMode
{
    internal static class CampaignMenuTestUi
    {
        public static CampaignMapView View => Object.FindFirstObjectByType<CampaignMapView>();

        public static void Open()
        {
            if (!View.IsOpen) View.CampaignButton.onClick.Invoke();
            Assert.That(View.IsOpen, Is.True);
        }

        public static void Start(int mission = 0)
        {
            Open();
            var view = View;
            Assert.That(view.Node(mission).Button.interactable, Is.True);
            view.Node(mission).Button.onClick.Invoke();
            Assert.That(view.Node(mission).IsSelected, Is.True);
            view.StartButton.onClick.Invoke();
        }

        public static void ReplaceFirstMission(MainMenuController menu, BattleScenarioConfig config) =>
            typeof(CampaignMission).GetField("scenario", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).SetValue(menu.FirstMission, config);

#if UNITY_EDITOR
        public static IEnumerator AtGameViewSizes(Func<string, IEnumerator> test,
            params (string, int, int)[] profiles)
        {
            var editor = typeof(UnityEditor.Editor).Assembly;
            var sizes = editor.GetType("UnityEditor.GameViewSizes");
            var instance = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizes)
                .GetProperty("instance").GetValue(null);
            var group = sizes.GetMethod("GetGroup").Invoke(instance, new[] { sizes.GetProperty("currentGroupType").GetValue(instance) });
            var groupType = group.GetType();
            var fixedResolution = Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
            var view = UnityEditor.EditorWindow.GetWindow(editor.GetType("UnityEditor.GameView"));
            var selection = view.GetType().GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var prior = selection.GetValue(view);
            try
            {
                if (profiles.Length == 0) profiles = new[] { ("20x9", 1600, 720), ("16x10", 1600, 1000) };
                foreach (var (aspect, width, height) in profiles)
                {
                    var index = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null);
                    var size = Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"), fixedResolution,
                        width, height, $"Veilward {aspect}");
                    groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
                    try
                    {
                        selection.SetValue(view, index);
                        view.Focus();
                        for (var frame = 0; frame < 60 && (Screen.width != width || Screen.height != height); frame++)
                            yield return null;
                        Assert.That((Screen.width, Screen.height), Is.EqualTo((width, height)));
                        yield return test(aspect);
                    }
                    finally
                    {
                        selection.SetValue(view, prior);
                        groupType.GetMethod("RemoveCustomSize").Invoke(group, new object[] { index });
                    }
                }
            }
            finally { selection.SetValue(view, prior); }
        }
#endif

        public static IEnumerator Capture(string path, string name, Vector3? cropTarget = null, int width = 0, int height = 0)
        {
            if (string.IsNullOrEmpty(path)) yield break;
            yield return null;
            yield return new WaitForEndOfFrame();
            Directory.CreateDirectory(path);
            var screen = ScreenCapture.CaptureScreenshotAsTexture();
            if (cropTarget.HasValue)
            {
                var point = Camera.main.WorldToScreenPoint(cropTarget.Value);
                var x = Mathf.Clamp(Mathf.RoundToInt(point.x) - width / 2, 0, screen.width - width);
                var y = Mathf.Clamp(Mathf.RoundToInt(point.y) - height / 2, 0, screen.height - height);
                var crop = new Texture2D(width, height, TextureFormat.RGB24, false);
                crop.SetPixels(screen.GetPixels(x, y, width, height));
                crop.Apply();
                File.WriteAllBytes(Path.Combine(path, name + ".png"), crop.EncodeToPNG());
                Object.Destroy(crop);
            }
            else File.WriteAllBytes(Path.Combine(path, name + ".png"), screen.EncodeToPNG());
            Object.Destroy(screen);
        }
    }
}
