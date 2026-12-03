using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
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
    public sealed class BattleElementUnlockPlayModeTests
    {
        private string _root;
        private WaveCheckpointStore _store;
        private BattleSceneController Battle => Object.FindFirstObjectByType<BattleSceneController>();
        private ElementChoiceController Choice => Object.FindFirstObjectByType<ElementChoiceController>();
        [SetUp] public void SetUp()
        {
            _root = Path.GetFullPath(Path.Combine("TestResults", "NativePresentation", Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(_root); _store = new WaveCheckpointStore(_root);
            MainMenuController.CheckpointStoreFactory = () => _store; BattleSessionContext.Clear();
        }
        [UnityTearDown] public IEnumerator TearDown()
        {
            BattleSessionContext.Clear(); yield return SceneManager.LoadSceneAsync("Battle"); yield return null;
            MainMenuController.CheckpointStoreFactory = null;
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }
        [UnityTest] public IEnumerator RegBattle185_NewGameFlameBuildPauseAndContinue() { yield return NewGame("flame", 80); }
        [UnityTest] public IEnumerator RegBattle185_NewGameGaleBuildPauseAndContinue() { yield return NewGame("gale", 70); }
        [UnityTest] public IEnumerator Issue135_FirstFlameChoiceKeepsContentCentered() { yield return FirstElementCard("flame"); }
        [UnityTest] public IEnumerator Issue135_FirstGaleChoiceKeepsContentCentered() { yield return FirstElementCard("gale"); }

        private IEnumerator FirstElementCard(string element)
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Click(Object.FindFirstObjectByType<MainMenuController>().NewGameButton);
            yield return null;
            yield return null;

            Assert.That(Choice.PreviewOptionId, Is.Null);
            Assert.That(Battle.Simulation.State.ElementProgression.PendingChoiceId, Is.EqualTo("start-resonance"));
            var cards = Choice.OptionButtons.Where(button => button.gameObject.activeInHierarchy).ToArray();
            Assert.That(cards.Select(card => card.name), Is.EqualTo(new[] { "flame", "gale" }));
            var contents = cards.Select(card => (RectTransform)card.transform.Find("First Element Content")).ToArray();
            foreach (var content in contents)
            {
                Assert.That(content.gameObject.activeInHierarchy, Is.True);
                Assert.That(content.anchorMin, Is.EqualTo(Vector2.one * .5f));
                Assert.That(content.anchorMax, Is.EqualTo(content.anchorMin));
                Assert.That(content.anchoredPosition, Is.EqualTo(Vector2.zero));
                var card = (RectTransform)content.parent;
                Assert.That(card.rect.Contains(content.rect.min), Is.True);
                Assert.That(card.rect.Contains(content.rect.max), Is.True);
            }
            var slots = contents.Select(content => (RectTransform)content.Find("Icon Slot")).ToArray();
            var glyphs = slots.Select(slot => slot.GetComponentInChildren<VeilwardUiGlyph>()).ToArray();
            Assert.That(glyphs.Select(glyph => glyph.Glyph), Is.EqualTo(new[] { VeilwardGlyph.Flame, VeilwardGlyph.Gale }));
            Assert.That(glyphs[0].rectTransform.rect.size, Is.EqualTo(glyphs[1].rectTransform.rect.size));
            Assert.That(glyphs.Select(glyph => glyph.rectTransform.anchoredPosition), Is.All.EqualTo(Vector2.zero));
            var labels = contents.Select(content => content.GetComponentInChildren<Text>()).ToArray();
            Assert.That(slots[0].rect.size, Is.EqualTo(slots[1].rect.size));
            Assert.That(slots[0].anchoredPosition, Is.EqualTo(slots[1].anchoredPosition));
            Assert.That(labels[0].rectTransform.rect.size, Is.EqualTo(labels[1].rectTransform.rect.size));
            Assert.That(labels[0].rectTransform.anchoredPosition, Is.EqualTo(labels[1].rectTransform.anchoredPosition));
            Assert.That(labels[0].font, Is.SameAs(labels[1].font));
            Assert.That(labels[0].fontSize, Is.EqualTo(labels[1].fontSize));
            Assert.That(labels[0].alignment, Is.EqualTo(TextAnchor.MiddleCenter));
            Assert.That(labels[1].alignment, Is.EqualTo(TextAnchor.MiddleCenter));
            var controls = new[] { Button("Choice Menu Button"), Button("Cancel Element Button"), Button("Confirm Element Button") };
            foreach (var control in controls)
                Assert.That(control.transform.position.y, Is.EqualTo(controls[0].transform.position.y).Within(.01f));

            var graphics = contents.SelectMany(content => content.GetComponentsInChildren<Graphic>()).ToArray();
            var originalGeometry = graphics.SelectMany(graphic => Corners(graphic.rectTransform)).ToArray();
            var originalNames = labels.Select(label => label.text).ToArray();
            var selected = cards.Single(card => card.name == element);
            var selectedLabel = selected.GetComponentInChildren<Text>();
            var restingColor = selectedLabel.color;
            Click(selected, () => Assert.That(graphics.SelectMany(graphic => Corners(graphic.rectTransform)), Is.EqualTo(originalGeometry)));
            Assert.That(Choice.PreviewOptionId, Is.EqualTo(element));
            Assert.That(selectedLabel.color, Is.Not.EqualTo(restingColor));
            Assert.That(labels.Select(label => label.text), Is.EqualTo(originalNames));
            Assert.That(graphics.SelectMany(graphic => Corners(graphic.rectTransform)), Is.EqualTo(originalGeometry));
            Assert.That(controls[1].interactable && controls[2].interactable, Is.True);
            Click(controls[1]);
            Assert.That(Choice.PreviewOptionId, Is.Null);
            Assert.That(selectedLabel.color, Is.EqualTo(restingColor));
            Assert.That(graphics.SelectMany(graphic => Corners(graphic.rectTransform)), Is.EqualTo(originalGeometry));
            Click(selected);
            Click(controls[2]);
            Assert.That(cards.All(card => !card.gameObject.activeInHierarchy), Is.True);
            Assert.That(Battle.Simulation.State.ElementProgression.StartResonanceId, Is.EqualTo(element));
            Assert.That(Battle.Simulation.State.ElementProgression.PendingChoiceId, Is.EqualTo("none"));
        }

        private static Vector3[] Corners(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return corners;
        }

        private static void Click(Button button, Action onPressed = null)
        {
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)button.transform;
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)),
                button = PointerEventData.InputButton.Left
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.That(hits, Is.Not.Empty);
            Assert.That(hits[0].gameObject, Is.SameAs(button.gameObject));
            pointer.pointerCurrentRaycast = hits[0];
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            onPressed?.Invoke();
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        private IEnumerator NewGame(string start, int remaining)
        {
            yield return SceneManager.LoadSceneAsync("MainMenu"); yield return null;
            Object.FindFirstObjectByType<MainMenuController>().NewGameButton.onClick.Invoke(); yield return null; yield return null;
            Assert.That(Battle.Simulation.State.ElementProgression.PendingChoiceId, Is.EqualTo("start-resonance"));
            Assert.That(Choice.PreviewOptionId, Is.Null);
            Assert.That(Choice.OptionButtons.Where(b => b.gameObject.activeSelf).Select(b => b.name), Is.EqualTo(new[] { "flame", "gale" }));
            Button("flame").onClick.Invoke(); Button("Cancel Element Button").onClick.Invoke();
            Assert.That(Choice.PreviewOptionId, Is.Null);
            Assert.That(Choice.SelectOption(start), Is.True);
            Button("Pause Button").onClick.Invoke();
            var snapshot = JsonUtility.ToJson(Battle.Simulation.ExportCheckpoint());
            Button("Confirm Element Button").onClick.Invoke(); Button("Start Wave Button").onClick.Invoke();
            Assert.That(Choice.SelectOption(start), Is.False);
            yield return new WaitForSeconds(.15f);
            Assert.That(JsonUtility.ToJson(Battle.Simulation.ExportCheckpoint()), Is.EqualTo(snapshot));
            Button("Resume Button").onClick.Invoke(); Button("Confirm Element Button").onClick.Invoke();
            Assert.That(Choice.PreviewOptionId, Is.Null);
            Assert.That(Battle.Simulation.State.ElementProgression.PendingChoiceId, Is.EqualTo("start-resonance"));
            // Настоящий Continue pending; preview не передаётся через session.
            Button("Main Menu Button").onClick.Invoke(); yield return null; yield return null;
            Object.FindFirstObjectByType<MainMenuController>().ContinueButton.onClick.Invoke(); yield return null; yield return null;
            Assert.That(Choice.PreviewOptionId, Is.Null);
            Assert.That(Choice.SelectOption(start), Is.True); Button("Confirm Element Button").onClick.Invoke();
            var placement = Object.FindFirstObjectByType<BattlePlacementController>();
            Assert.That(placement.TrySelectCell(new GridCoordinate(-4, 0)), Is.True);
            placement.SelectTowerType(new TowerDefinitionId("storm")); Button("Confirm Button").onClick.Invoke();
            Assert.That(Battle.Simulation.State.Towers, Is.Empty);
            Assert.That(placement.BuildStatsText.text, Does.Contain("Missing: TIDE"));
            placement.SelectTowerType(new TowerDefinitionId(start)); Button("Confirm Button").onClick.Invoke();
            Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(remaining));
            Button("Main Menu Button").onClick.Invoke(); yield return null; yield return null;
            Object.FindFirstObjectByType<MainMenuController>().ContinueButton.onClick.Invoke(); yield return null; yield return null;
            Assert.That(Battle.Simulation.State.ElementProgression.StartResonanceId, Is.EqualTo(start));
            Assert.That(Battle.Simulation.State.ElementProgression.PendingChoiceId, Is.EqualTo("none"));
            Assert.That(Choice.PreviewOptionId, Is.Null);
            Assert.That(Battle.Simulation.State.Towers.Single().Definition.Id.Value, Is.EqualTo(start));
        }
        [UnityTest] public IEnumerator RegBattle185_ContinuePending3Confirmed3AndPreparation4() { yield return Milestone(3); }
        [UnityTest] public IEnumerator RegBattle185_ContinuePending6Confirmed6AndPreparation7() { yield return Milestone(6); }
        private IEnumerator Milestone(int wave)
        {
            yield return SceneManager.LoadSceneAsync("Battle"); yield return null;
            var config = (BattleScenarioConfig)typeof(BattleSceneController).GetField("scenario", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(Battle);
            var s = config.CreateSimulation(); s.ChooseElement(new ChooseElementCommand("start-resonance", "flame"));
            // Synthetic safe snapshot для UI границ; это не natural replay и не баланс.
            var cp = s.ExportCheckpoint(); cp.phase = BattlePhase.WaveComplete; cp.waveIndex = wave - 1; cp.tick = wave * 100;
            cp.elementProgression.choicesEarned = wave == 3 ? 1 : 2;
            cp.elementProgression.pendingChoiceId = "after-wave-" + wave;
            if (wave == 6)
            {
                cp.elementProgression.choicesSpent = 1;
                cp.elementProgression.unlockedElementIds = new[] { "flame", "tide" };
                cp.elementProgression.spentChoices = new[] { new SpentElementChoiceCheckpoint { choiceId = "after-wave-3", elementId = "tide" } };
            }
            Assert.That(_store.TrySave(new WaveCheckpointEnvelope { schemaVersion = WaveCheckpointStore.CurrentSchemaVersion, scenarioContentId = config.ScenarioContentId, state = cp }, s.TryValidateCheckpoint, out var error, config.CreateSimulationForCheckpoint), Is.True, error);
            yield return SceneManager.LoadSceneAsync("MainMenu"); yield return null;
            Object.FindFirstObjectByType<MainMenuController>().ContinueButton.onClick.Invoke(); yield return null; yield return null;
            Assert.That(Choice.PreviewOptionId, Is.Null);
            Assert.That(Battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.RejectedPendingElementChoice));
            Assert.That(Choice.SelectOption(wave == 3 ? "tide" : "gale"), Is.True);
            Button("Confirm Element Button").onClick.Invoke();
            Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
            var confirmed = JsonUtility.ToJson(Battle.Simulation.ExportCheckpoint());
            Button("Main Menu Button").onClick.Invoke(); yield return null; yield return null;
            Object.FindFirstObjectByType<MainMenuController>().ContinueButton.onClick.Invoke(); yield return null; yield return null;
            Assert.That(JsonUtility.ToJson(Battle.Simulation.ExportCheckpoint()), Is.EqualTo(confirmed));
            Button("Confirm Element Button").onClick.Invoke();
            Button("Next Wave Button").onClick.Invoke();
            Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(Battle.Simulation.State.WaveIndex + 1, Is.EqualTo(wave + 1));
            Button("Start Wave Button").onClick.Invoke();
            Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Combat));
        }
        [UnityTest] public IEnumerator RegBattle185_SaveFailureRetryOnlySavesAndStartCanRecover()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu"); yield return null;
            Object.FindFirstObjectByType<MainMenuController>().NewGameButton.onClick.Invoke(); yield return null; yield return null;
            Directory.CreateDirectory(_store.TempPath);
            LogAssert.Expect(LogType.Error, new Regex("Checkpoint save failed:.*"));
            Choice.SelectOption("gale"); Button("Confirm Element Button").onClick.Invoke();
            var checkpoint = Object.FindFirstObjectByType<BattleCheckpointController>();
            Assert.That(checkpoint.LastSaveSucceeded, Is.False);
            Assert.That(checkpoint.StatusText.text, Does.Contain("unsaved"));
            var before = JsonUtility.ToJson(Battle.Simulation.ExportCheckpoint());
            Object.FindFirstObjectByType<BattlePauseController>().OnApplicationPause(true);
            Button("Retry Save Button").onClick.Invoke(); Assert.That(checkpoint.LastSaveSucceeded, Is.False);
            Object.FindFirstObjectByType<BattlePauseController>().OnApplicationPause(false);
            Button("Resume Button").onClick.Invoke();
            Directory.Delete(_store.TempPath);
            Button("Retry Save Button").onClick.Invoke();
            Assert.That(checkpoint.LastSaveSucceeded, Is.True);
            Assert.That(JsonUtility.ToJson(Battle.Simulation.ExportCheckpoint()), Is.EqualTo(before));
            Assert.That(Battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
        }
        [UnityTest] public IEnumerator RegBattle185_NextWithSelectedTowerClosesPanelIncludingMilestone()
        {
            foreach (var wave in new[] { 1, 3 })
            {
                yield return SceneManager.LoadSceneAsync("Battle"); yield return null;
                Choice.SelectOption("flame"); Choice.ConfirmChoice();
                var placement = Object.FindFirstObjectByType<BattlePlacementController>();
                var cell = new GridCoordinate(-4, 0);
                placement.TrySelectCell(cell); placement.SelectTowerType(new TowerDefinitionId("flame")); placement.ConfirmSelection();
                placement.TrySelectCell(cell);
                var state = Battle.Simulation.ExportCheckpoint(); state.phase = BattlePhase.WaveComplete; state.waveIndex = wave - 1;
                if (wave == 3) { state.elementProgression.choicesEarned = 1; state.elementProgression.pendingChoiceId = "after-wave-3"; }
                Battle.Simulation.RestoreCheckpoint(state); yield return null;
                if (wave == 3) { Choice.SelectOption("tide"); Button("Confirm Element Button").onClick.Invoke(); }
                yield return null;
                Assert.That(placement.SelectedTowerId.HasValue, Is.True);
                Assert.That(Button("Next Wave Button").interactable, Is.True);
                Button("Next Wave Button").onClick.Invoke();
                Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
                Assert.That(Battle.Simulation.State.WaveIndex + 1, Is.EqualTo(wave + 1));
                Assert.That(placement.HasSelection, Is.False);
            }
        }

        private static Button Button(string name) => Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(b => b.name == name);
    }
}
