using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Veilward.Application;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;
using Object = UnityEngine.Object;

namespace Veilward.Tests.PlayMode
{
    public sealed class SanctuaryTemplePlayModeTests
    {
        private string _profile;
        private UiLanguage _language;

        [SetUp]
        public void SetUp()
        {
            _language = UiStrings.Language;
            UiStrings.SetLanguage(UiLanguage.Russian);
            _profile = Path.Combine(Path.GetTempPath(), "veilward-temple-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_profile);
            MainMenuController.CheckpointStoreFactory = () => new WaveCheckpointStore(_profile);
            BattleSessionContext.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            MainMenuController.CheckpointStoreFactory = null;
            BattleSessionContext.Clear();
            UiStrings.SetLanguage(_language);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            Directory.Delete(_profile, recursive: true);
        }

        [UnityTest]
        public IEnumerator Sanctuary_MapToBattle_EndsAtTheHeartAndPulsesOnLeak()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_TEMPLE_CAPTURE_DIR");
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(output) && Environment.GetEnvironmentVariable("VEILWARD_TEMPLE_CAPTURE_PROFILES") == "1")
            {
                yield return CampaignMenuTestUi.AtGameViewSizes(aspect => RunSanctuary(Path.Combine(output, aspect)));
                yield break;
            }
#endif
            yield return RunSanctuary(output);
        }

        private static IEnumerator RunSanctuary(string output)
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Open();
            Assert.That(CampaignMenuTestUi.View.Node(0).IsSelected, Is.True);
            var mapCrystal = GameObject.Find("Sanctuary Map Crystal").GetComponent<Image>();
            Assert.That(mapCrystal.raycastTarget, Is.False);
            Assert.That(CampaignMenuTestUi.View.Node(0).transform.Find("Mission Name Plate").gameObject.activeSelf, Is.False);
            yield return CampaignMenuTestUi.Capture(output, "01-campaign");

            CampaignMenuTestUi.View.NextPageButton.onClick.Invoke();
            Assert.That(mapCrystal.gameObject.activeSelf, Is.False);
            CampaignMenuTestUi.View.PreviousPageButton.onClick.Invoke();
            Assert.That(mapCrystal.gameObject.activeSelf, Is.True);
            var crystal = mapCrystal.sprite;
            CampaignMenuTestUi.Start();
            yield return null;
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var pause = battle.GetComponent<BattlePauseController>();
            pause.OnApplicationFocus(true);
            if (pause.CanResume) pause.Resume();

            var simulation = battle.Simulation;
            Assert.That(simulation.Path.Points, Is.EqualTo(new[]
            {
                new GridCoordinate(-5, -2), new GridCoordinate(0, -2),
                new GridCoordinate(0, 2), new GridCoordinate(5, 2)
            }));
            Assert.That(battle.SealHeart.transform.position, Is.EqualTo(new Vector3(5, 0, 2)));
            Assert.That(battle.SealHeart.CrystalTransform.Find("Crystal").GetComponent<SpriteRenderer>().sprite,
                Is.SameAs(crystal));
            Assert.That(battle.SealHeart.transform.Find("Sanctuary Temple").gameObject.activeInHierarchy, Is.True);
            Assert.That(battle.SealHeart.transform.Find("Sanctuary Stairs").gameObject.activeSelf, Is.False);
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(20));
            Assert.That(simulation.State.Gold, Is.EqualTo(150));
            Assert.That(battle.ChooseElement(new ChooseElementCommand(
                simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            yield return null;
            yield return CampaignMenuTestUi.Capture(output, "02-battle-preparation");

            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            battle.enabled = false;
            battle.FreezePresentationClock();
            battle.AdvanceFrame(0);
            const float step = 1f / SimulationTiming.TicksPerSecond;
            var approach = simulation.Path.TotalLength - 1.15f;
            for (var tick = 0; tick < 1800 && !simulation.State.Enemies.Any(enemy => enemy.DistanceAlongPath >= approach); tick++)
                battle.AdvanceFrame(step);
            Assert.That(simulation.State.Enemies.Any(enemy => enemy.DistanceAlongPath >= approach), Is.True);
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(20));
            yield return CampaignMenuTestUi.Capture(output, "03-battle");
            yield return CampaignMenuTestUi.Capture(output, "04-road-join", new Vector3(4.5f, 0.8f, 2), 350, 290);

            var clip = Environment.GetEnvironmentVariable("VEILWARD_TEMPLE_CLIP_DIR");
            var frame = 0;
            for (var tick = 0; tick < 1800 && simulation.State.BaseHealth == 20; tick++)
            {
                if (!string.IsNullOrEmpty(clip) && tick % 2 == 0)
                    yield return CampaignMenuTestUi.Capture(clip, $"frame-{frame++:000}");
                battle.AdvanceFrame(step);
            }
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(19));
            Assert.That(battle.SealHeart.LeakPulseCount, Is.EqualTo(1));
            Assert.That(battle.SealHeart.IsLeakPulseActive, Is.True);
            for (var tick = 0; tick < 5; tick++)
            {
                if (!string.IsNullOrEmpty(clip) && tick % 2 == 0)
                    yield return CampaignMenuTestUi.Capture(clip, $"frame-{frame++:000}");
                battle.AdvanceFrame(step);
            }
            yield return CampaignMenuTestUi.Capture(output, "05-leak");
            if (!string.IsNullOrEmpty(clip))
                for (var i = 0; i < 17; i++)
                {
                    yield return CampaignMenuTestUi.Capture(clip, $"frame-{frame++:000}");
                    battle.AdvanceFrame(step);
                    battle.AdvanceFrame(step);
                }
        }

        [UnityTest]
        public IEnumerator Sanctuary_TowerCanBeBuiltBesideTheTemple()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Start();
            yield return null;
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var pause = battle.GetComponent<BattlePauseController>();
            pause.OnApplicationFocus(true);
            if (pause.CanResume) pause.Resume();

            Assert.That(battle.ChooseElement(new ChooseElementCommand(
                battle.Simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            yield return null;
            var cell = new GridCoordinate(5, 1);
            Assert.That(battle.PlaceTower(new TowerDefinitionId("flame"), cell).Success, Is.True);
            yield return null;
            var tower = battle.Simulation.State.Towers.Single();
            Assert.That(tower.Coordinate, Is.EqualTo(cell));
            Assert.That(battle.transform.Find($"Tower {tower.Id.Value}").position, Is.EqualTo(battle.GetCellCenter(cell)));
            yield return CampaignMenuTestUi.Capture(Environment.GetEnvironmentVariable("VEILWARD_TEMPLE_CAPTURE_DIR"), "07-neighbor-tower");
        }

        [UnityTest]
        public IEnumerator Bridge_RetainsItsOwnHeartAndTempleDoesNotCarryOver()
        {
            Assert.That(new CampaignProgressStore(_profile).TryUnlockBridge(), Is.True);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Start(1);
            yield return null;
            yield return null;

            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var heart = battle.SealHeart.transform;
            Assert.That(heart.Find("Sanctuary Temple"), Is.Null);
            Assert.That(heart.Find("Sanctuary Stairs").gameObject.activeInHierarchy, Is.True);
            Assert.That(battle.Simulation.State.BaseHealth, Is.EqualTo(12));
            yield return CampaignMenuTestUi.Capture(Environment.GetEnvironmentVariable("VEILWARD_TEMPLE_CAPTURE_DIR"), "06-bridge-control");
        }
    }
}
