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
            Assert.That(View.MenuStars.text, Is.EqualTo("Best across versions · 0 / 27"));
            Click(View.CampaignButton);
            yield return null;
            Assert.That(View.IsOpen, Is.True);
            Assert.That(View.IllustrationButtonLabel.text, Is.EqualTo("Illustration · 0 / 6 ★"));
            Assert.That(View.IllustrationButton.interactable, Is.False);
            Click(View.IllustrationButton);
            Assert.That(View.IsIllustrationOpen, Is.False);
            Assert.That(View.Node(0).IsSelected, Is.True);
            for (var index = 1; index < CampaignCatalog.MissionCount; index++)
                Assert.That(View.Node(index).IsLocked, Is.True, $"mission {index + 1}");
            Assert.That(View.StartButton.interactable, Is.True);
            Click(View.Node(1).Button);
            Assert.That(View.Node(0).IsSelected, Is.True);
            Assert.That(View.MissionTitle.text, Is.EqualTo("Sanctuary"));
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
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId, 3), Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId, 2), Is.True);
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
            Assert.That(View.MenuStars.text, Is.EqualTo("Best across versions · 8 / 27"));

            var output = Environment.GetEnvironmentVariable("VEILWARD_CAMP_MAP_CAPTURE_DIR");
#if UNITY_EDITOR
            if (!string.IsNullOrWhiteSpace(output))
                yield return CaptureMatrix(output);
#endif

            Click(View.CampaignButton);
            yield return null;
            Click(View.Node(1).Button);
            Assert.That(View.Node(1).IsSelected, Is.True);
            Assert.That(View.Node(0).IsSelected, Is.False);
            Assert.That(View.Node(2).IsLocked, Is.True);
            Assert.That(View.Node(2).BestStars, Is.Zero, "The node displays the current version.");
            Assert.That(View.Node(3).IsLocked, Is.False, "The fourth mission uses the recorded v2 victory.");
            Assert.That(View.MissionTitle.text, Is.EqualTo("Bridge Between Islands"));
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
            Assert.That(View.Node(2).BestStars, Is.EqualTo(2));
            Assert.That(View.MenuStars.text, Is.EqualTo("Best across versions · 6 / 27"));
            Assert.That(View.IllustrationButton.interactable, Is.True);
#if UNITY_EDITOR
            var output = Environment.GetEnvironmentVariable("VEILWARD_WIND_GARDEN_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(output)) yield return CaptureMatrix(output, selectedMission: 3);
#endif
            Click(View.CampaignButton);
            yield return null;
            Click(View.Node(3).Button);
            Assert.That(View.MissionTitle.text, Is.EqualTo("Wind Garden"));
        }

        [UnityTest]
        public IEnumerator MoonlitRuinsMap_UsesSavedTerracesVictoryAndRendersAllSixNodes()
        {
#if UNITY_EDITOR
            var output = Environment.GetEnvironmentVariable("VEILWARD_MOONLIT_MAP_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(output)) yield return CaptureMatrix(Path.Combine(output, "locked"), selectedMission: 0);
#endif
            Assert.That(View.Node(4).IsLocked && View.Node(5).IsLocked, Is.True);
            var progress = new CampaignProgressStore(_root);
            Assert.That(progress.TryUnlockBridge(), Is.True);
            Assert.That(progress.TryUnlockObservatory(), Is.True);
            var ids = new[]
            {
                WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId,
                WaveCheckpointCompatibility.BridgeTowerUpgradeContentId,
                WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId,
                WaveCheckpointCompatibility.WindGardenContentId
            };
            for (var index = 0; index < ids.Length; index++)
                File.WriteAllText(Path.Combine(_root, "campaign-stars-v1-" + ids[index]), "3");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Assert.That(View.Node(4).IsLocked, Is.False);
            Assert.That(View.Node(5).IsLocked, Is.True);
            for (var index = 0; index < ids.Length; index++)
                Assert.That(View.Node(index).BestStars, Is.EqualTo(3));
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(output)) yield return CaptureMatrix(Path.Combine(output, "available"), selectedMission: 4);
#endif
            File.WriteAllText(Path.Combine(_root, "campaign-stars-v1-" +
                WaveCheckpointCompatibility.MistTerracesContentId), "3");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Assert.That(View.Node(4).BestStars, Is.EqualTo(3));
            Assert.That(View.Node(5).IsLocked, Is.False);
            Assert.That(View.MenuStars.text, Is.EqualTo("Best across versions · 15 / 27"));
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(output)) yield return CaptureMatrix(Path.Combine(output, "matched"), selectedMission: 4);
#endif
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.MoonlitRuinsContentId, 3), Is.True);
            Menu.RefreshCheckpointStatus();
            Assert.That(View.Node(5).BestStars, Is.EqualTo(3));
            Assert.That(View.MenuStars.text, Is.EqualTo("Best across versions · 18 / 27"));
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(output)) yield return CaptureMatrix(Path.Combine(output, "completed"), selectedMission: 5);
#endif
        }

        [UnityTest]
        public IEnumerator CrimsonGateMap_PagesPreserveSelectionAndOnlyExposeReleasedNodes()
        {
            Click(View.CampaignButton);
            yield return null;
            Assert.That(View.PreviousPageButton.interactable, Is.False);
            Assert.That(View.NextPageButton.interactable, Is.True);
            AssertVisibleNodes(0, 6);
            Click(View.NextPageButton);
            yield return null;
            AssertVisibleNodes(6, 3);
            Assert.That(View.NextPageButton.interactable, Is.False);
            Assert.That(View.Node(6).IsLocked, Is.True);
            Assert.That(View.Node(7).IsLocked, Is.True);
            Assert.That(View.Node(8).IsLocked, Is.True);
            Assert.That(View.StartButton.interactable, Is.False);
            Click(View.PreviousPageButton);
            yield return null;
            AssertVisibleNodes(0, 6);

            var progress = new CampaignProgressStore(_root);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.MistTerracesContentId, 3), Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.MoonlitRuinsContentId, 3), Is.True);
            Menu.RefreshCheckpointStatus();
            Assert.That(View.IllustrationButton.interactable, Is.True);
            Click(View.Node(5).Button);
            Click(View.NextPageButton);
            yield return null;
            Click(View.Node(6).Button);
            Assert.That(View.Node(6).IsSelected, Is.True);
            Assert.That(View.MissionTitle.text, Is.EqualTo("Storm Pass"));
            Assert.That(View.StartButton.interactable, Is.True);
            Assert.That(View.Node(7).IsLocked, Is.True);
            Click(View.Node(7).Button);
            Assert.That(View.Node(6).IsSelected, Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.StormPassContentId, 3), Is.True);
            Menu.RefreshCheckpointStatus();
            Assert.That(View.Node(7).IsLocked, Is.False);
            Click(View.Node(7).Button);
            Assert.That(View.Node(7).IsSelected, Is.True);
            Assert.That(View.Node(8).IsLocked, Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.SunkenArchiveContentId, 3), Is.True);
            Menu.RefreshCheckpointStatus();
            Assert.That(View.Node(8).IsLocked, Is.False);
            Click(View.Node(8).Button);
            Assert.That(View.Node(8).IsSelected, Is.True);
            Click(View.IllustrationButton);
            yield return null;
            Assert.That(View.IsIllustrationOpen, Is.True);
            Click(View.CloseIllustrationButton);
            yield return null;
            AssertVisibleNodes(6, 3);
            Assert.That(View.Node(8).IsSelected, Is.True);
            Click(View.PreviousPageButton);
            yield return null;
            Assert.That(View.Node(5).IsSelected, Is.True);
            Assert.That(File.Exists(_store.PrimaryPath), Is.False);
            Click(View.BackButton);
            yield return null;
#if UNITY_EDITOR
            var output = Environment.GetEnvironmentVariable("VEILWARD_CRIMSON_GATE_MAP_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(output))
            {
                Assert.That(progress.TryUnlockBridge(), Is.True);
                Assert.That(progress.TryUnlockObservatory(), Is.True);
                foreach (var id in new[]
                         {
                             WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId,
                             WaveCheckpointCompatibility.BridgeTowerUpgradeContentId,
                             WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId,
                             WaveCheckpointCompatibility.WindGardenContentId
                         })
                    Assert.That(progress.TryRecordVictory(id, 3), Is.True);
                Menu.RefreshCheckpointStatus();
                yield return CaptureMatrix(output, selectedMission: 5, includeSecondPage: true);
            }
#endif
        }

        private static void AssertVisibleNodes(int first, int count)
        {
            for (var index = 0; index < CampaignCatalog.MissionCount; index++)
                Assert.That(View.Node(index).gameObject.activeInHierarchy,
                    Is.EqualTo(index >= first && index < first + count), $"mission {index + 1}");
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
            Assert.That(View.MenuStars.text, Is.EqualTo("Best across versions · 6 / 27"));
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
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId, 1), Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId, 1), Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId, 3), Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId, 2), Is.True);
            Menu.RefreshCheckpointStatus();
            Assert.That(View.IllustrationButtonLabel.text, Is.EqualTo("Illustration · 5 / 6 ★"));
            Assert.That(View.IllustrationButton.interactable, Is.False);
#if UNITY_EDITOR
            var output = Environment.GetEnvironmentVariable("VEILWARD_CAMP_REWARD_CAPTURE_DIR");
            if (!string.IsNullOrWhiteSpace(output)) yield return CaptureMatrix(output, "locked");
#endif

            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId, 2), Is.True);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Assert.That(View.IllustrationButton.interactable, Is.True);
            Assert.That(View.IllustrationButtonLabel.text, Is.EqualTo("View illustration"));
            Assert.That(View.MenuStars.text, Is.EqualTo("Best across versions · 6 / 27"));
#if UNITY_EDITOR
            if (!string.IsNullOrWhiteSpace(output)) yield return CaptureMatrix(output, "unlocked");
#endif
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
        public IEnumerator StartLaunchesSelectedMissionWithoutDroppingCampaignRecords()
        {
            var progress = new CampaignProgressStore(_root);
            Assert.That(progress.TryUnlockObservatory(), Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId, 2), Is.True);
            Menu.RefreshCheckpointStatus();
            Click(View.CampaignButton);
            yield return null;
            Click(View.Node(2).Button);
            Assert.That(View.MissionTitle.text, Is.EqualTo("Observatory"));
            Assert.That(View.MissionRecord.text, Is.EqualTo("Best · 2 / 3"));
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu"));
            var start = View.StartButton;
            Click(start);
            start.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Battle"));
            Assert.That(WaveCheckpointJson.Deserialize(File.ReadAllText(_store.PrimaryPath)).scenarioContentId,
                Is.EqualTo(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId));
            Assert.That(progress.GetBestStars(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId), Is.EqualTo(2));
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

#if UNITY_EDITOR
        private static IEnumerator CaptureMatrix(string output, string rewardState = null, int selectedMission = 1,
            bool includeSecondPage = false)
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
            Directory.CreateDirectory(output);
            try
            {
                foreach (var (aspect, width, height) in new[] { ("20x9", 1600, 720), ("16x10", 1600, 1000) })
                {
                    var index = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null);
                    var size = Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"), fixedResolution,
                        width, height, $"Campaign map {aspect}");
                    groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
                    try
                    {
                        selection.SetValue(view, index);
                        view.Focus();
                        for (var frame = 0; frame < 60 && (Screen.width != width || Screen.height != height); frame++)
                            yield return null;
                        Assert.That((Screen.width, Screen.height), Is.EqualTo((width, height)));
                        foreach (var language in new[] { UiLanguage.English, UiLanguage.Russian })
                        {
                            UiStrings.SetLanguage(language);
                            var locale = language == UiLanguage.Russian ? "ru" : "en";
                            VerifyTargets(Menu.ContinueButton, View.CampaignButton,
                                Object.FindFirstObjectByType<MusicSettingsPanel>().OpenButton);
                            if (rewardState == null) yield return Capture($"{aspect}-{locale}-menu");
                            yield return null;
                            Click(View.CampaignButton, .12f);
                            yield return null;
                            VerifyTargets(View.BackButton, View.StartButton,
                                View.Node(0).Button, View.Node(1).Button, View.Node(2).Button, View.Node(3).Button, View.Node(4).Button, View.Node(5).Button);
                            yield return null;
                            Click(View.Node(rewardState == null ? selectedMission : 2).Button, .10f);
                            Assert.That(View.MenuStars.preferredWidth, Is.LessThanOrEqualTo(View.MenuStars.rectTransform.rect.width));
                            var mapStars = GameObject.Find("Map Stars").GetComponent<Text>();
                            Assert.That(mapStars.preferredWidth, Is.LessThanOrEqualTo(mapStars.rectTransform.rect.width));
                            for (var mission = 0; mission < CampaignCatalog.MissionCount; mission++)
                            {
                                var label = View.Node(mission).transform.Find("Mission Name Plate/Mission Name").GetComponent<Text>();
                                Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width),
                                    $"'{label.text}' at {aspect}-{locale}");
                            }
                            var ruins = View.Node(5).transform;
                            var terracesStars = View.Node(4).transform.Find("Mission Stars Plate/Mission Stars").GetComponent<Text>();
                            var ruinsName = ruins.Find("Mission Name Plate/Mission Name").GetComponent<Text>();
                            if (terracesStars.gameObject.activeInHierarchy)
                                Assert.That(TextBounds(ruinsName).Overlaps(TextBounds(terracesStars)), Is.False,
                                    $"Moonlit Ruins title overlaps Mist Terraces stars at {aspect}-{locale}");
                            var ruinsStars = ruins.Find("Mission Stars Plate/Mission Stars").GetComponent<Text>();
                            if (ruinsStars.gameObject.activeInHierarchy)
                            {
                                var startRect = (RectTransform)View.StartButton.transform;
                                Assert.That(TextBounds(ruinsStars).Overlaps(ScreenBounds(startRect, startRect.rect.size)), Is.False,
                                    $"Moonlit Ruins stars overlap Start at {aspect}-{locale}");
                            }
                            if (rewardState == null)
                            {
                                if (!includeSecondPage) yield return Capture($"{aspect}-{locale}-map");
                                else
                                {
                                    AssertVisibleNodes(0, 6);
                                    VerifyTargets(View.PreviousPageButton, View.NextPageButton);
                                    yield return Capture($"{aspect}-{locale}-page-1");
                                    yield return null;
                                    Click(View.NextPageButton);
                                    yield return null;
                                    AssertVisibleNodes(6, 3);
                                    VerifyTargets(View.PreviousPageButton, View.NextPageButton, View.StartButton,
                                        View.Node(6).Button, View.Node(7).Button, View.Node(8).Button);
                                    Click(View.Node(8).Button);
                                    var expected = language == UiLanguage.Russian ? "Алые врата" : "Crimson Gate";
                                    var pageControls = (RectTransform)View.NextPageButton.transform.parent;
                                    var passTitle = View.Node(6).transform.Find("Mission Name Plate/Mission Name").GetComponent<Text>();
                                    var archiveTitle = View.Node(7).transform.Find("Mission Name Plate/Mission Name").GetComponent<Text>();
                                    Assert.That(TextBounds(passTitle).Overlaps(ScreenBounds(pageControls, pageControls.rect.size)),
                                        Is.False, $"Storm Pass overlaps pagination at {aspect}-{locale}");
                                    Assert.That(TextBounds(archiveTitle).Overlaps(TextBounds(passTitle)),
                                        Is.False, $"Sunken Archive overlaps Storm Pass at {aspect}-{locale}");
                                    var illustration = (RectTransform)View.IllustrationButton.transform;
                                    var archivePlate = (RectTransform)archiveTitle.transform.parent;
                                    Assert.That(ScreenBounds(archivePlate, archivePlate.rect.size)
                                        .Overlaps(ScreenBounds(illustration, illustration.rect.size)), Is.False,
                                        $"Sunken Archive overlaps the illustration button at {aspect}-{locale}");
                                    var gatePlate = (RectTransform)View.Node(8).transform.Find("Mission Name Plate");
                                    var gateBounds = ScreenBounds(gatePlate, gatePlate.rect.size);
                                    var start = (RectTransform)View.StartButton.transform;
                                    Assert.That(gateBounds.Overlaps(ScreenBounds(start, start.rect.size)), Is.False,
                                        $"Crimson Gate overlaps Start at {aspect}-{locale}");
                                    Assert.That(gateBounds.Overlaps(ScreenBounds(archivePlate, archivePlate.rect.size)), Is.False,
                                        $"Crimson Gate overlaps Sunken Archive at {aspect}-{locale}");
                                    Assert.That(View.MissionTitle.text, Is.EqualTo(expected));
                                    Assert.That(View.MissionTitle.preferredWidth, Is.LessThanOrEqualTo(View.MissionTitle.rectTransform.rect.width));
                                    yield return Capture($"{aspect}-{locale}-page-2");
                                    yield return null;
                                    Click(View.PreviousPageButton);
                                }
                            }
                            else
                            {
                                VerifyTargets(View.IllustrationButton);
                                var label = View.IllustrationButtonLabel;
                                Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width), label.text);
                                yield return Capture($"{aspect}-{locale}-{rewardState}");
                                if (rewardState == "unlocked")
                                {
                                    Click(View.IllustrationButton);
                                    yield return null;
                                    VerifyTargets(View.CloseIllustrationButton);
                                    yield return Capture($"{aspect}-{locale}-illustration");
                                    yield return null;
                                    Click(View.CloseIllustrationButton);
                                }
                            }
                            yield return null;
                            Click(View.BackButton);
                            yield return null;
                        }
                    }
                    finally
                    {
                        selection.SetValue(view, prior);
                        groupType.GetMethod("RemoveCustomSize").Invoke(group, new object[] { index });
                    }
                }
            }
            finally
            {
                UiStrings.SetLanguage(UiLanguage.English);
            }

            static Rect TextBounds(Text label) =>
                ScreenBounds(label.rectTransform, new Vector2(label.preferredWidth, label.preferredHeight));

            static Rect ScreenBounds(RectTransform element, Vector2 size)
            {
                var center = element.rect.center;
                var min = RectTransformUtility.WorldToScreenPoint(null, element.TransformPoint(center - size * .5f));
                var max = RectTransformUtility.WorldToScreenPoint(null, element.TransformPoint(center + size * .5f));
                return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }

            IEnumerator Capture(string name)
            {
                yield return new WaitForEndOfFrame();
                var screen = ScreenCapture.CaptureScreenshotAsTexture();
                Assert.That((screen.width, screen.height), Is.EqualTo((Screen.width, Screen.height)));
                File.WriteAllBytes(Path.Combine(output, name + ".png"), screen.EncodeToPNG());
                Object.Destroy(screen);
            }
        }
#endif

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
