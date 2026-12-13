using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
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
    public sealed class CampaignMapPlayModeTests
    {
        private string _root;
        private WaveCheckpointStore _store;
        private UiLanguage _previousLanguage;
        private static CampaignMapView View => CampaignMenuTestUi.View;
        private static MainMenuController Menu => Object.FindFirstObjectByType<MainMenuController>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _previousLanguage = UiStrings.Language;
            UiStrings.SetLanguage(UiLanguage.English);
            _root = Path.Combine(Path.GetTempPath(), "veilward-campaign-map-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _store = new WaveCheckpointStore(_root);
            MainMenuController.CheckpointStoreFactory = () => _store;
            BattleSessionContext.Clear();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            UiStrings.SetLanguage(_previousLanguage);
            MainMenuController.CheckpointStoreFactory = null;
            BattleSessionContext.Clear();
            yield return SceneManager.LoadSceneAsync("Battle");
            Directory.Delete(_root, recursive: true);
        }

        [UnityTest]
        public IEnumerator CleanProfile_CampaignBackAndEscapeKeepMenuAndCheckpointIntact()
        {
            Assert.That(Menu.ContinueButton.interactable, Is.False);
            Assert.That(View.MenuStars.text, Is.EqualTo("Best across versions · 0 / 30"));
            Click(View.CampaignButton);
            yield return null;
            Assert.That(View.IsOpen, Is.True);
            Assert.That(GameObject.Find("Campaign Pages"), Is.Null, "Pagination must be removed.");
            Assert.That(View.MapStars.text, Is.EqualTo("0 / 30"));
            Assert.That(View.IllustrationButtonLabel.text, Is.EqualTo("Illustration · 0 / 6 ★"));
            Assert.That(View.IllustrationButton.interactable, Is.False);
            Click(View.IllustrationButton);
            Assert.That(View.IsIllustrationOpen, Is.False);
            AssertAllTenNodesVisible();
            AssertSnakeOrdering();
            Assert.That(View.Node(0).IsSelected, Is.True);
            Assert.That(View.Node(0).IsNumberVisible, Is.True);
            Assert.That(View.Node(0).ShowsStars, Is.True);
            for (var index = 1; index < CampaignCatalog.MissionCount; index++)
            {
                Assert.That(View.Node(index).IsLocked, Is.True, $"mission {index + 1}");
                Assert.That(View.Node(index).IsNumberVisible, Is.True, $"locked mission {index + 1} number");
                Assert.That(View.Node(index).ShowsStars, Is.False, $"locked mission {index + 1} stars");
            }
            Assert.That(View.StartButton.interactable, Is.True);
            Click(View.Node(1).Button);
            Assert.That(View.Node(0).IsSelected, Is.True);
            Assert.That(View.MissionTitle.text, Is.EqualTo("Sanctuary"));
            Assert.That(View.MissionNumber.text, Is.EqualTo("Mission 1"));
            Assert.That(View.MissionRecord.text, Is.EqualTo("No record yet"));
            Click(View.BackButton);
            yield return null;
            Assert.That(View.IsOpen, Is.False);

            Click(View.CampaignButton);
            yield return null;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                yield return null;
                yield return null;
                Assert.That(View.IsOpen, Is.False);
                Assert.That(View.CampaignButton.gameObject.activeInHierarchy, Is.True);
                Assert.That(File.Exists(_store.PrimaryPath), Is.False);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator CurrentRecordsAndLegacyCheckpoint_MapIsReadOnlyAndContinueRestoresOldRules()
        {
            var progress = new CampaignProgressStore(_root);
            Assert.That(progress.TryUnlockBridge(), Is.True);
            Assert.That(progress.TryRecordVictory(CampaignCatalog.Latest(WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId), 3), Is.True);
            Assert.That(progress.TryRecordVictory(CampaignCatalog.Latest(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId), 2), Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId, 3), Is.True);

            var legacy = Menu.FirstMission.Scenario.CreateHistoricalAllOpenSimulation();
            var checkpoint = new WaveCheckpointEnvelope
            {
                schemaVersion = 2,
                scenarioContentId = WaveCheckpointCompatibility.LegacyEightWaveContentId,
                state = legacy.ExportCheckpoint()
            };
            File.WriteAllText(_store.PrimaryPath, WaveCheckpointJson.Serialize(checkpoint));
            File.Copy(_store.PrimaryPath, _store.BackupPath);
            var durable = File.ReadAllBytes(_store.PrimaryPath);
            Menu.RefreshCheckpointStatus();
            Assert.That(Menu.ContinueButton.interactable, Is.True);
            Assert.That(View.MenuStars.text, Is.EqualTo("Best across versions · 8 / 30"));
            Assert.That(View.MapStars.text, Is.EqualTo("8 / 30"));

            Click(View.CampaignButton);
            yield return null;
            Click(View.Node(1).Button);
            Assert.That(View.Node(1).IsSelected, Is.True);
            Assert.That(View.Node(0).IsSelected, Is.False);
            Assert.That(View.Node(2).IsLocked, Is.True);
            Assert.That(View.Node(2).BestStars, Is.Zero, "The node displays the current version.");
            Assert.That(View.Node(3).IsLocked, Is.False, "The fourth mission uses the recorded v2 victory.");
            Assert.That(View.MissionTitle.text, Is.EqualTo("Bridge Between Islands"));
            Assert.That(View.MissionNumber.text, Is.EqualTo("Mission 2"));
            Assert.That(View.MissionRecord.text, Is.EqualTo("Best · 2 / 3"));
            Click(View.BackButton);
            yield return null;
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(durable));
            Assert.That(File.ReadAllBytes(_store.BackupPath), Is.EqualTo(durable));
            Click(Menu.ContinueButton);
            yield return null;
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            Assert.That(battle.Simulation.State.ElementProgression.RulesId, Is.EqualTo("legacy-all-open-v1"));
            Assert.That(battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(WaveCheckpointJson.Deserialize(File.ReadAllText(_store.PrimaryPath)).scenarioContentId,
                Is.EqualTo(WaveCheckpointCompatibility.LegacyEightWaveContentId));
        }

        [UnityTest]
        public IEnumerator WindGardenMap_ReleasedObservatoryRecordUnlocksFourthNode()
        {
            var progress = new CampaignProgressStore(_root);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.ObservatorySwarmV2ContentId, 3), Is.True);
            Menu.RefreshCheckpointStatus();
            Assert.That(View.Node(3).IsLocked, Is.True);

            Assert.That(progress.TryUnlockObservatory(), Is.True);
            File.WriteAllText(Path.Combine(_root, "campaign-stars-v1-observatory-v2"), "3");
            File.WriteAllText(Path.Combine(_root, "campaign-stars-v1-observatory-v3"), "2");
            File.WriteAllText(Path.Combine(_root, "campaign-stars-v1-eight-wave-ability-boss-v4"), "3");
            Menu.RefreshCheckpointStatus();
            Assert.That(View.Node(3).IsLocked, Is.False);
            Assert.That(View.Node(2).BestStars, Is.Zero, "A new version starts with its own record.");
            Assert.That(progress.GetBestStars("observatory-v3"), Is.EqualTo(2));
            Assert.That(View.MenuStars.text, Is.EqualTo("Best across versions · 6 / 30"));
            Assert.That(View.MapStars.text, Is.EqualTo("6 / 30"));
            Assert.That(View.IllustrationButton.interactable, Is.True);
            Click(View.CampaignButton);
            yield return null;
            Click(View.Node(3).Button);
            Assert.That(View.MissionTitle.text, Is.EqualTo("Wind Garden"));
            Assert.That(View.MissionNumber.text, Is.EqualTo("Mission 4"));
        }

        [UnityTest]
        public IEnumerator MoonlitRuinsMap_UsesSavedTerracesVictoryAndRendersAllTenNodes()
        {
            Assert.That(View.Node(4).IsLocked && View.Node(5).IsLocked, Is.True);
            var progress = new CampaignProgressStore(_root);
            Assert.That(progress.TryUnlockBridge(), Is.True);
            Assert.That(progress.TryUnlockObservatory(), Is.True);
            var ids = new[]
            {
                CampaignCatalog.Latest(WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId),
                CampaignCatalog.Latest(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId),
                CampaignCatalog.Latest(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId),
                CampaignCatalog.Latest(WaveCheckpointCompatibility.WindGardenContentId)
            };
            for (var index = 0; index < ids.Length; index++)
                File.WriteAllText(Path.Combine(_root, "campaign-stars-v1-" + ids[index]), "3");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Assert.That(View.Node(4).IsLocked, Is.False);
            Assert.That(View.Node(5).IsLocked, Is.True);
            for (var index = 0; index < ids.Length; index++)
                Assert.That(View.Node(index).BestStars, Is.EqualTo(3));

            File.WriteAllText(Path.Combine(_root, "campaign-stars-v1-" +
                CampaignCatalog.Latest(WaveCheckpointCompatibility.MistTerracesContentId)), "3");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Assert.That(View.Node(4).BestStars, Is.EqualTo(3));
            Assert.That(View.Node(5).IsLocked, Is.False);
            Assert.That(View.MenuStars.text, Is.EqualTo("Best across versions · 15 / 30"));
            Assert.That(View.MapStars.text, Is.EqualTo("15 / 30"));

            Assert.That(progress.TryRecordVictory(CampaignCatalog.Latest(WaveCheckpointCompatibility.MoonlitRuinsContentId), 3), Is.True);
            Menu.RefreshCheckpointStatus();
            Assert.That(View.Node(5).BestStars, Is.EqualTo(3));
            Assert.That(View.MenuStars.text, Is.EqualTo("Best across versions · 18 / 30"));
            Assert.That(View.MapStars.text, Is.EqualTo("18 / 30"));
            Click(View.CampaignButton);
            yield return null;
            AssertAllTenNodesVisible();
        }

        [UnityTest]
        public IEnumerator CampaignMap_SingleScreenShowsAllTenNodesAndUnlocksFinalFromExistingRecord()
        {
            Click(View.CampaignButton);
            yield return null;
            AssertAllTenNodesVisible();
            AssertSnakeOrdering();
            Assert.That(View.Node(6).IsLocked, Is.True);
            Assert.That(View.Node(7).IsLocked, Is.True);
            Assert.That(View.Node(8).IsLocked, Is.True);
            Assert.That(View.Node(9).IsLocked, Is.True);

            var progress = new CampaignProgressStore(_root);
            Assert.That(progress.TryRecordVictory(CampaignCatalog.Latest(WaveCheckpointCompatibility.MistTerracesContentId), 3), Is.True);
            Assert.That(progress.TryRecordVictory(CampaignCatalog.Latest(WaveCheckpointCompatibility.MoonlitRuinsContentId), 3), Is.True);
            Menu.RefreshCheckpointStatus();
            Assert.That(View.IllustrationButton.interactable, Is.True);
            Click(View.Node(5).Button);
            Assert.That(View.Node(5).IsSelected, Is.True);
            Click(View.Node(6).Button);
            Assert.That(View.Node(6).IsSelected, Is.True);
            Assert.That(View.MissionTitle.text, Is.EqualTo("Storm Pass"));
            Assert.That(View.MissionNumber.text, Is.EqualTo("Mission 7"));
            Assert.That(View.StartButton.interactable, Is.True);
            Assert.That(View.Node(7).IsLocked, Is.True);
            Click(View.Node(7).Button);
            Assert.That(View.Node(6).IsSelected, Is.True);

            Assert.That(progress.TryRecordVictory(CampaignCatalog.Latest(WaveCheckpointCompatibility.StormPassContentId), 3), Is.True);
            Menu.RefreshCheckpointStatus();
            Assert.That(View.Node(7).IsLocked, Is.False);
            Click(View.Node(7).Button);
            Assert.That(View.Node(7).IsSelected, Is.True);
            Assert.That(View.Node(8).IsLocked, Is.True);

            Assert.That(progress.TryRecordVictory(CampaignCatalog.Latest(WaveCheckpointCompatibility.SunkenArchiveContentId), 3), Is.True);
            Menu.RefreshCheckpointStatus();
            Assert.That(View.Node(8).IsLocked, Is.False);
            Click(View.Node(8).Button);
            Assert.That(View.Node(8).IsSelected, Is.True);
            Assert.That(View.Node(9).IsLocked, Is.True);

            File.WriteAllText(Path.Combine(_root, "campaign-stars-v1-" + CampaignCatalog.Latest(WaveCheckpointCompatibility.CrimsonGateContentId)), "3");
            Menu.RefreshCheckpointStatus();
            Assert.That(View.Node(9).IsLocked, Is.False);
            Click(View.Node(9).Button);
            Assert.That(View.Node(9).IsSelected, Is.True);
            Assert.That(View.MissionTitle.text, Is.EqualTo("The Last Seal"));
            Assert.That(View.MissionNumber.text, Is.EqualTo("Mission 10"));

            Click(View.IllustrationButton);
            yield return null;
            Assert.That(View.IsIllustrationOpen, Is.True);
            Click(View.CloseIllustrationButton);
            yield return null;
            AssertAllTenNodesVisible();
            Assert.That(View.Node(9).IsSelected, Is.True);
            Assert.That(File.Exists(_store.PrimaryPath), Is.False);
            Click(View.BackButton);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ExistingSixStarsUnlockIllustrationWhenTheMenuLoads()
        {
            const string sanctuary = WaveCheckpointCompatibility.ProductionAbilityBossContentId;
            const string observatory = WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId;
            var oldRecord = Path.Combine(_root, "campaign-stars-v1-" + sanctuary);
            var marker = Path.Combine(_root, "campaign-reward-lantern-shrine-v1");
            File.WriteAllText(oldRecord, "3");
            File.WriteAllText(Path.Combine(_root, "campaign-stars-v1-" + observatory), "3");
            Assert.That(File.Exists(marker), Is.False);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;

            Assert.That(File.Exists(marker), Is.True);
            Assert.That(File.ReadAllText(oldRecord), Is.EqualTo("3"));
            Assert.That(View.MenuStars.text, Is.EqualTo("Best across versions · 6 / 30"));
            Assert.That(View.MapStars.text, Is.EqualTo("6 / 30"));
            Assert.That(View.Node(0).BestStars, Is.Zero);
            Assert.That(Menu.ContinueButton.interactable, Is.False);
            Click(View.CampaignButton);
            yield return null;
            Click(View.IllustrationButton);
            yield return null;
            Assert.That(View.IsIllustrationOpen, Is.True);
            Assert.That(View.StartButton.gameObject.activeInHierarchy, Is.False);
            var artwork = View.CloseIllustrationButton.transform.parent.Find("Lantern Shrine Artwork").GetComponent<Image>();
            Assert.That(artwork.sprite.name, Is.EqualTo("MenuBackdrop"));
            Assert.That(artwork.preserveAspect, Is.True);

            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                yield return null;
                yield return null;
                Assert.That(View.IsIllustrationOpen, Is.False);
                Assert.That(View.IsOpen, Is.True);
                Assert.That(View.Node(0).IsSelected, Is.True);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator FiveToSixOpensIllustrationAndReturnsToTheSelectedMission()
        {
            var progress = new CampaignProgressStore(_root);
            Assert.That(progress.TryUnlockObservatory(), Is.True);
            Assert.That(progress.TryRecordVictory(CampaignCatalog.Latest(WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId), 1), Is.True);
            Assert.That(progress.TryRecordVictory(CampaignCatalog.Latest(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId), 1), Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId, 3), Is.True);
            Assert.That(progress.TryRecordVictory(CampaignCatalog.Latest(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId), 2), Is.True);
            Menu.RefreshCheckpointStatus();
            Assert.That(View.IllustrationButtonLabel.text, Is.EqualTo("Illustration · 5 / 6 ★"));
            Assert.That(View.IllustrationButton.interactable, Is.False);

            Assert.That(progress.TryRecordVictory(CampaignCatalog.Latest(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId), 2), Is.True);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Assert.That(View.IllustrationButton.interactable, Is.True);
            Assert.That(View.IllustrationButtonLabel.text, Is.EqualTo("Illustration"));
            Assert.That(View.MenuStars.text, Is.EqualTo("Best across versions · 6 / 30"));
            Assert.That(View.MapStars.text, Is.EqualTo("6 / 30"));

            Click(View.CampaignButton);
            yield return null;
            Click(View.Node(2).Button);
            Assert.That(View.MissionRecord.text, Is.EqualTo("Best · 2 / 3"));
            Click(View.IllustrationButton);
            yield return null;
            Assert.That(View.IsIllustrationOpen, Is.True);
            Click(View.CloseIllustrationButton);
            yield return null;
            Assert.That(View.IsOpen && !View.IsIllustrationOpen, Is.True);
            Assert.That(View.Node(2).IsSelected, Is.True);
        }

        [UnityTest]
        public IEnumerator StartAndReplayPreserveRecordsAndPostVictorySelectsTargetNode()
        {
            var progress = new CampaignProgressStore(_root);
            Assert.That(progress.TryUnlockObservatory(), Is.True);
            Assert.That(progress.TryRecordVictory(CampaignCatalog.Latest(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId), 2), Is.True);
            Menu.RefreshCheckpointStatus();
            Click(View.CampaignButton);
            yield return null;
            Click(View.Node(2).Button);
            Assert.That(View.MissionTitle.text, Is.EqualTo("Observatory"));
            Assert.That(View.MissionRecord.text, Is.EqualTo("Best · 2 / 3"));
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu"));

            // Повторный запуск пройденной миссии сохраняет рекорд и защищён от двойного тапа.
            var start = View.StartButton;
            Click(start);
            start.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Battle"));
            Assert.That(WaveCheckpointJson.Deserialize(File.ReadAllText(_store.PrimaryPath)).scenarioContentId,
                Is.EqualTo(CampaignCatalog.Latest(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId)));
            Assert.That(progress.GetBestStars(CampaignCatalog.Latest(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId)), Is.EqualTo(2));

            // После победы в финальной миссии возврат открывает карту сразу на десятом узле.
            Assert.That(progress.TryRecordVictory(CampaignCatalog.Latest(WaveCheckpointCompatibility.CrimsonGateContentId), 3), Is.True);
            Assert.That(progress.TryRecordVictory(CampaignCatalog.Latest(WaveCheckpointCompatibility.LastSealContentId), 3), Is.True);
            MainMenuController.OpenFinalMissionOnLoad(_store);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Assert.That(View.IsOpen, Is.True);
            Assert.That(View.Node(9).IsSelected, Is.True);
            Assert.That(View.MissionTitle.text, Is.EqualTo("The Last Seal"));
            Assert.That(View.MissionNumber.text, Is.EqualTo("Mission 10"));
            Assert.That(View.MissionRecord.text, Is.EqualTo("Best · 3 / 3"));
        }

        [UnityTest]
        public IEnumerator SingleScreenMap_CleanAndProgressedProfiles_ValidateLayoutTargetsAndCaptureMatrix()
        {
            var captureDir = Environment.GetEnvironmentVariable("VEILWARD_CAMP_MAP_V2_CAPTURE_DIR");
            var runFullAspects = !string.IsNullOrEmpty(captureDir);
#if UNITY_EDITOR
            if (runFullAspects)
            {
                Directory.CreateDirectory(captureDir);
                try { yield return CampaignMenuTestUi.AtGameViewSizes(aspect => VerifyProfilesAtAspect(aspect, captureDir)); }
                finally { UiStrings.SetLanguage(UiLanguage.English); }
                yield break;
            }
#endif
            try { yield return VerifyProfilesAtAspect("default", null); }
            finally { UiStrings.SetLanguage(UiLanguage.English); }
        }

        private IEnumerator VerifyProfilesAtAspect(string aspect, string captureDir)
        {
            // 1. Чистый профиль: 0 / 30, выбрано Святилище, 2–10 закрыты с видимыми номерами и замками.
            ClearProgressDirectory();
            Menu.RefreshCheckpointStatus();
            foreach (var language in new[] { UiLanguage.Russian, UiLanguage.English })
            {
                UiStrings.SetLanguage(language);
                var locale = language == UiLanguage.Russian ? "ru" : "en";
                yield return VerifyMapState(aspect, locale, "clean", selectedIndex: 0, expectIllustrationUnlocked: false, captureDir);
            }

            // 2. Профиль с прогрессом по макету (11 / 30): 1=3★, 2=2★, 3=3★, 4=3★, 5=открыта и выбрана, 6–10 закрыты.
            var progress = new CampaignProgressStore(_root);
            Assert.That(progress.TryUnlockBridge(), Is.True);
            Assert.That(progress.TryUnlockObservatory(), Is.True);
            Assert.That(progress.TryRecordVictory(CampaignCatalog.Latest(WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId), 3), Is.True);
            Assert.That(progress.TryRecordVictory(CampaignCatalog.Latest(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId), 2), Is.True);
            Assert.That(progress.TryRecordVictory(CampaignCatalog.Latest(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId), 3), Is.True);
            Assert.That(progress.TryRecordVictory(CampaignCatalog.Latest(WaveCheckpointCompatibility.WindGardenContentId), 3), Is.True);
            Menu.RefreshCheckpointStatus();
            Assert.That(View.MapStars.text, Is.EqualTo("11 / 30"));

            foreach (var language in new[] { UiLanguage.Russian, UiLanguage.English })
            {
                UiStrings.SetLanguage(language);
                var locale = language == UiLanguage.Russian ? "ru" : "en";
                yield return VerifyMapState(aspect, locale, "progress", selectedIndex: 4, expectIllustrationUnlocked: true, captureDir);
            }

            // 3. Полное прохождение (30 / 30): проверяем нижний ряд звёзд (6–10) против нижней панели.
            Assert.That(progress.TryRecordVictory(CampaignCatalog.Latest(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId), 3), Is.True);
            foreach (var id in new[]
                     {
                         CampaignCatalog.Latest(WaveCheckpointCompatibility.MistTerracesContentId),
                         CampaignCatalog.Latest(WaveCheckpointCompatibility.MoonlitRuinsContentId),
                         CampaignCatalog.Latest(WaveCheckpointCompatibility.StormPassContentId),
                         CampaignCatalog.Latest(WaveCheckpointCompatibility.SunkenArchiveContentId),
                         CampaignCatalog.Latest(WaveCheckpointCompatibility.CrimsonGateContentId),
                         CampaignCatalog.Latest(WaveCheckpointCompatibility.LastSealContentId)
                     })
                Assert.That(progress.TryRecordVictory(id, 3), Is.True);
            Menu.RefreshCheckpointStatus();
            Assert.That(View.MapStars.text, Is.EqualTo("30 / 30"));

            foreach (var language in new[] { UiLanguage.Russian, UiLanguage.English })
            {
                UiStrings.SetLanguage(language);
                var locale = language == UiLanguage.Russian ? "ru" : "en";
                yield return VerifyMapState(aspect, locale, "completed", selectedIndex: 9, expectIllustrationUnlocked: true, captureDir);
            }
        }

        private IEnumerator VerifyMapState(string aspect, string locale, string stateTag, int selectedIndex,
            bool expectIllustrationUnlocked, string captureDir)
        {
            if (View.IsOpen) Click(View.BackButton);
            yield return null;
            Assert.That(View.MenuStars.preferredWidth, Is.LessThanOrEqualTo(View.MenuStars.rectTransform.rect.width + 0.5f),
                $"MenuStars overflow at {aspect}-{locale}-{stateTag}");

            Click(View.CampaignButton, .15f);
            yield return null;
            AssertAllTenNodesVisible();
            AssertSnakeOrdering();
            Click(View.Node(selectedIndex).Button, .15f);
            yield return null;
            Assert.That(View.Node(selectedIndex).IsSelected, Is.True, $"{aspect}-{locale}-{stateTag}");
            Assert.That(View.IllustrationButton.interactable, Is.EqualTo(expectIllustrationUnlocked));

            var allTargets = new Button[CampaignCatalog.MissionCount + 3];
            allTargets[0] = View.BackButton;
            allTargets[1] = View.IllustrationButton;
            allTargets[2] = View.StartButton;
            for (var i = 0; i < CampaignCatalog.MissionCount; i++)
                allTargets[3 + i] = View.Node(i).Button;
            VerifyTargets(allTargets);

            Canvas.ForceUpdateCanvases();
            AssertLayoutIntegrity($"{aspect}-{locale}-{stateTag}");

            if (!string.IsNullOrEmpty(captureDir))
            {
                yield return Capture(captureDir, $"{aspect}-{locale}-{stateTag}");
                yield return null;
            }

            if (stateTag == "progress" && !string.IsNullOrEmpty(captureDir) &&
                ((aspect == "20x9" && locale == "ru") || (aspect == "16x10" && locale == "en")))
            {
                Click(View.IllustrationButton);
                yield return null;
                VerifyTargets(View.CloseIllustrationButton);
                yield return Capture(captureDir, $"{aspect}-{locale}-illustration");
                yield return null;
                Click(View.CloseIllustrationButton);
                yield return null;
                Assert.That(View.Node(selectedIndex).IsSelected, Is.True);
            }

            Click(View.BackButton);
            yield return null;
        }

        private static void AssertAllTenNodesVisible()
        {
            Assert.That(View.MissionCount, Is.EqualTo(CampaignCatalog.MissionCount));
            for (var index = 0; index < CampaignCatalog.MissionCount; index++)
                Assert.That(View.Node(index).gameObject.activeInHierarchy, Is.True, $"mission {index + 1}");
        }

        private static void AssertSnakeOrdering()
        {
            Canvas.ForceUpdateCanvases();
            var centers = new Vector2[CampaignCatalog.MissionCount];
            for (var i = 0; i < CampaignCatalog.MissionCount; i++)
            {
                var rect = (RectTransform)View.Node(i).transform;
                centers[i] = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            }
            for (var i = 1; i < 5; i++)
                Assert.That(centers[i].x, Is.GreaterThan(centers[i - 1].x), $"Top row order {i} -> {i + 1}");
            for (var i = 6; i < 10; i++)
                Assert.That(centers[i].x, Is.LessThan(centers[i - 1].x), $"Bottom row order {i} -> {i + 1}");
            for (var i = 0; i < 5; i++)
                Assert.That(centers[i].y, Is.GreaterThan(centers[5 + i].y), $"Upper row above lower row col {i + 1}");
        }

        private static void AssertLayoutIntegrity(string context)
        {
            var topBar = (RectTransform)GameObject.Find("Campaign Top Bar").transform;
            var bottomBar = (RectTransform)GameObject.Find("Campaign Bottom Bar").transform;
            var topRect = ScreenBounds(topBar, topBar.rect.size);
            var bottomRect = ScreenBounds(bottomBar, bottomBar.rect.size);

            Assert.That(View.MapStars.preferredWidth, Is.LessThanOrEqualTo(View.MapStars.rectTransform.rect.width + 0.5f),
                $"MapStars overflow at {context}");
            Assert.That(View.MissionTitle.preferredWidth, Is.LessThanOrEqualTo(View.MissionTitle.rectTransform.rect.width + 0.5f),
                $"MissionTitle overflow at {context}");
            Assert.That(View.IllustrationButtonLabel.preferredWidth,
                Is.LessThanOrEqualTo(View.IllustrationButtonLabel.rectTransform.rect.width + 0.5f),
                $"Illustration label overflow at {context}");

            var detailsRect = ScreenBounds((RectTransform)View.MissionTitle.transform.parent,
                ((RectTransform)View.MissionTitle.transform.parent).rect.size);
            var illustrationRect = ScreenBounds((RectTransform)View.IllustrationButton.transform,
                ((RectTransform)View.IllustrationButton.transform).rect.size);
            var startRect = ScreenBounds((RectTransform)View.StartButton.transform,
                ((RectTransform)View.StartButton.transform).rect.size);
            Assert.That(detailsRect.Overlaps(illustrationRect), Is.False, $"MissionDetails overlaps Illustration at {context}");
            Assert.That(illustrationRect.Overlaps(startRect), Is.False, $"Illustration overlaps Start at {context}");

            var nodeRects = new Rect[CampaignCatalog.MissionCount];
            var nodeCenters = new Vector2[CampaignCatalog.MissionCount];
            var expectedFontSize = View.Node(0).NumberLabel.fontSize;
            var minDigitHeight = float.PositiveInfinity;
            var maxDigitHeight = float.NegativeInfinity;
            for (var i = 0; i < CampaignCatalog.MissionCount; i++)
            {
                var node = View.Node(i);
                var rect = (RectTransform)node.transform;
                nodeRects[i] = ScreenBounds(rect, rect.rect.size);
                nodeCenters[i] = nodeRects[i].center;
                Assert.That(node.IsNumberVisible, Is.True, $"Node {i + 1} number hidden at {context}");
                Assert.That(nodeRects[i].Overlaps(topRect), Is.False, $"Node {i + 1} overlaps Top Bar at {context}");
                Assert.That(nodeRects[i].Overlaps(bottomRect), Is.False, $"Node {i + 1} overlaps Bottom Bar at {context}");

                var label = node.NumberLabel;
                Assert.That(label.fontStyle, Is.Not.EqualTo(FontStyle.Italic).And.Not.EqualTo(FontStyle.BoldAndItalic),
                    $"Node {i + 1} must use upright digits at {context}");
                Assert.That(label.font.name, Does.Not.Contain("Italic").IgnoreCase,
                    $"Node {i + 1} must use upright lining font at {context}");
                Assert.That(label.fontSize, Is.EqualTo(expectedFontSize), $"Node {i + 1} fontSize at {context}");
                Assert.That(Vector2.Distance(label.rectTransform.anchoredPosition, node.MedallionTransform.anchoredPosition),
                    Is.LessThanOrEqualTo(0.01f), $"Node {i + 1} label anchor center at {context}");

                var centering = node.NumberCentering;
                Assert.That(centering, Is.Not.Null, $"Node {i + 1} missing OpticalTextCentering at {context}");
                Assert.That(centering.HasCenteredBounds, Is.True, $"Node {i + 1} centered bounds not populated at {context}");
                var bounds = centering.LastCenteredBounds;
                Assert.That(Mathf.Abs(bounds.center.x), Is.LessThanOrEqualTo(0.1f),
                    $"Node {i + 1} horizontal optical center offset at {context}");
                Assert.That(Mathf.Abs(bounds.center.y), Is.LessThanOrEqualTo(0.1f),
                    $"Node {i + 1} vertical optical center offset at {context}");
                Assert.That(bounds.width, Is.LessThanOrEqualTo(22.5f),
                    $"Node {i + 1} width must stay cleanly inside medallion inner disc at {context}");
                Assert.That(bounds.height, Is.GreaterThan(8f).And.LessThanOrEqualTo(16.5f),
                    $"Node {i + 1} height out of medallion range at {context}");
                if (bounds.height < minDigitHeight) minDigitHeight = bounds.height;
                if (bounds.height > maxDigitHeight) maxDigitHeight = bounds.height;
            }

            Assert.That(maxDigitHeight - minDigitHeight, Is.LessThanOrEqualTo(0.75f),
                $"All mission numbers 1-10 must have uniform lining height at {context} (min={minDigitHeight:F2}, max={maxDigitHeight:F2})");

            for (var i = 0; i < CampaignCatalog.MissionCount; i++)
                for (var j = i + 1; j < CampaignCatalog.MissionCount; j++)
                    Assert.That(nodeRects[i].Overlaps(nodeRects[j]), Is.False, $"Node {i + 1} overlaps Node {j + 1} at {context}");

            // Проверяем однозначную принадлежность звёзд своему узлу и отсутствие пересечения с панелями.
            for (var i = 0; i < CampaignCatalog.MissionCount; i++)
            {
                var node = View.Node(i);
                if (!node.ShowsStars) continue;
                var starsRect = ScreenBounds(node.StarsTransform, node.StarsTransform.rect.size);
                Assert.That(starsRect.center.y, Is.LessThan(nodeCenters[i].y), $"Node {i + 1} stars must be below node at {context}");
                Assert.That(starsRect.Overlaps(bottomRect), Is.False, $"Node {i + 1} stars overlap Bottom Bar at {context}");
                Assert.That(starsRect.Overlaps(topRect), Is.False, $"Node {i + 1} stars overlap Top Bar at {context}");

                var ownDistance = Vector2.Distance(starsRect.center, nodeCenters[i]);
                for (var other = 0; other < CampaignCatalog.MissionCount; other++)
                {
                    if (other == i) continue;
                    var otherDistance = Vector2.Distance(starsRect.center, nodeCenters[other]);
                    Assert.That(ownDistance, Is.LessThan(otherDistance * 0.6f),
                        $"Node {i + 1} stars ambiguous against Node {other + 1} at {context}");
                }
            }
        }

        private void ClearProgressDirectory()
        {
            foreach (var file in Directory.GetFiles(_root))
                File.Delete(file);
        }

        private static Rect ScreenBounds(RectTransform element, Vector2 size)
        {
            var center = element.rect.center;
            var min = RectTransformUtility.WorldToScreenPoint(null, element.TransformPoint(center - size * .5f));
            var max = RectTransformUtility.WorldToScreenPoint(null, element.TransformPoint(center + size * .5f));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static IEnumerator Capture(string output, string name)
        {
            yield return new WaitForEndOfFrame();
            var screen = ScreenCapture.CaptureScreenshotAsTexture();
            Assert.That((screen.width, screen.height), Is.EqualTo((Screen.width, Screen.height)));
            File.WriteAllBytes(Path.Combine(output, name + ".png"), screen.EncodeToPNG());
            Object.Destroy(screen);
        }

        private static void Click(Button button, float horizontal = .5f)
        {
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)button.transform;
            var local = new Vector2(Mathf.Lerp(rect.rect.xMin, rect.rect.xMax, horizontal), rect.rect.center.y);
            var pointer = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(local))
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.That(hits, Is.Not.Empty, $"{button.name} at {pointer.position}, depth={button.targetGraphic.depth}");
            Assert.That(hits[0].gameObject, Is.EqualTo(button.gameObject), button.name);
            ExecuteEvents.Execute(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        private static void VerifyTargets(params Button[] buttons)
        {
            var canvas = buttons[0].GetComponentInParent<Canvas>();
            var fitter = canvas.GetComponent<BattleHudSafeArea>();
            var screen = new Vector2(Screen.width, Screen.height);
            var inset = new Rect(screen.x * .055f, screen.y * .05f, screen.x * .89f, screen.y * .93f);
            var apply = typeof(BattleHudSafeArea).GetMethod("ApplySafeArea", BindingFlags.Instance | BindingFlags.NonPublic);
            var corners = new Vector3[4];
            try
            {
                apply.Invoke(fitter, new object[] { inset, screen, 1f });
                Canvas.ForceUpdateCanvases();
                foreach (var button in buttons)
                {
                    ((RectTransform)button.transform).GetWorldCorners(corners);
                    var min = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
                    var max = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
                    Assert.That(inset.Contains(min) && inset.Contains(max), Is.True, button.name);
                    Assert.That(Mathf.Min(max.x - min.x, max.y - min.y) / canvas.scaleFactor,
                        Is.GreaterThanOrEqualTo(44), button.name);
                }
            }
            finally
            {
                apply.Invoke(fitter, new object[] { Screen.safeArea, screen, 1f });
                Canvas.ForceUpdateCanvases();
            }
        }
    }
}
