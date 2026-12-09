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
    }
}
