using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Veilward.Presentation;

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
