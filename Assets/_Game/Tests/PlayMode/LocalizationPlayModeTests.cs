using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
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
using Veilward.Tests.Shared;
using Object = UnityEngine.Object;

namespace Veilward.Tests.PlayMode
{
    [SetUpFixture]
    public sealed class PlayModeUiLocale
    {
        private EnglishUiPreference _preference;

        [OneTimeSetUp]
        public void SetUp() => _preference = new EnglishUiPreference(UiStrings.LanguagePreferenceKey, UiStrings.ReloadLanguage);

        [OneTimeTearDown]
        public void TearDown() => _preference.Dispose();
    }

    public sealed class LocalizationPlayModeTests
    {
        private EnglishUiPreference _preference;
        private WaveCheckpointStore _store;

        [SetUp]
        public void SetUp()
        {
            _preference = new EnglishUiPreference(UiStrings.LanguagePreferenceKey, UiStrings.ReloadLanguage);
            var directory = Path.GetFullPath(Path.Combine("TestResults", "Localization", Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(directory);
            _store = new WaveCheckpointStore(directory);
            MainMenuController.CheckpointStoreFactory = () => _store;
            BattleSessionContext.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            MainMenuController.CheckpointStoreFactory = null;
            BattleSessionContext.Clear();
            _preference.Dispose();
            yield return SceneManager.LoadSceneAsync("Battle");
            Directory.Delete(_store.RootDirectory, true);
        }

        [UnityTest]
        public IEnumerator RegLoc05_SettingsRefreshMenuAndPersistAcrossStartupAndLegacyContinue()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            var config = (BattleScenarioConfig)typeof(MainMenuController)
                .GetField("scenario", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(menu);
            var legacy = config.CreateHistoricalAllOpenSimulation();
            Assert.That(legacy.PlaceTower(new PlaceTowerCommand(new TowerDefinitionId("test-tower"),
                new GridCoordinate(-4, 0))).Success, Is.True);
            var snapshot = legacy.ExportCheckpoint();
            File.WriteAllText(_store.PrimaryPath, WaveCheckpointJson.Serialize(new WaveCheckpointEnvelope
            {
                schemaVersion = 1,
                scenarioContentId = WaveCheckpointCompatibility.LegacyEightWaveContentId,
                state = snapshot
            }));
            var bytes = File.ReadAllBytes(_store.PrimaryPath);
            menu.RefreshCheckpointStatus();
            Assert.That(menu.StatusText.text, Does.Contain("Saved at wave 1."));
            Assert.That(menu.ContinueButton.interactable, Is.True);

            var settings = Object.FindFirstObjectByType<MusicSettingsPanel>();
            Click(settings.OpenButton);
            Assert.That(settings.IsOpen, Is.True);
            var english = Button("English Button");
            var russian = Button("Russian Button");
            Assert.That(english.IsInteractable(), Is.False);
            Assert.That(russian.GetComponentInChildren<Text>().text, Is.EqualTo("Русский"));
            Click(russian);
            Assert.That(russian.IsInteractable(), Is.False);
            Assert.That(english.IsInteractable(), Is.True);
            Assert.That(settings.CloseButton.GetComponentInChildren<Text>().text, Is.EqualTo("Закрыть"));
            Assert.That(menu.NewGameButton.GetComponentInChildren<Text>().text, Is.EqualTo("Новая игра\nСвятилище"));
            Assert.That(menu.ObservatoryButton.GetComponentInChildren<Text>().text,
                Is.EqualTo("Обсерватория\n<size=16>Пройдите «Мост между островами»</size>"));
            Assert.That(menu.StatusText.text, Does.Contain("Сохранена волна 1.").And.Contain("Старые правила"));

            Click(english);
            Assert.That(menu.StatusText.text, Does.Contain("Earlier rules: all elements unlocked."));
            Click(russian);
            Click(settings.CloseButton);
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(bytes));

            UiStrings.ReloadLanguage();
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            yield return WaitForScene("MainMenu");
            menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.ContinueButton.GetComponentInChildren<Text>().text, Is.EqualTo("Продолжить"));
            Click(menu.ContinueButton);
            yield return WaitForScene("Battle");
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var state = battle.Simulation.State;
            Assert.That(state.ElementProgression.RulesId, Is.EqualTo("legacy-all-open-v1"));
            Assert.That(state.Gold, Is.EqualTo(snapshot.gold));
            Assert.That(state.BaseHealth, Is.EqualTo(snapshot.baseHealth));
            Assert.That(state.WaveIndex, Is.EqualTo(snapshot.waveIndex));
            Assert.That(state.Towers.Single().Definition.Id.Value, Is.EqualTo("test-tower"));
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(bytes));
            Assert.That(GameObject.Find("Start Wave Button").GetComponentInChildren<Text>().text, Is.EqualTo("Начать волну"));
            AssertFitsSingleLine(GameObject.Find("Battle Phase").GetComponent<Text>());

            var placement = battle.GetComponent<BattlePlacementController>();
            Assert.That(placement.TrySelectCell(new GridCoordinate(-3, 0)), Is.True);
            AssertFitsSingleLine(Button("Confirm Button").GetComponentInChildren<Text>());
            AssertFitsSingleLine(Button("Cancel Button").GetComponentInChildren<Text>());
        }

        private static void AssertFitsSingleLine(Text label)
        {
            var settings = label.GetGenerationSettings(Vector2.zero);
            settings.horizontalOverflow = HorizontalWrapMode.Overflow;
            var width = label.cachedTextGeneratorForLayout.GetPreferredWidth(label.text, settings) / label.pixelsPerUnit;
            Assert.That(width, Is.LessThanOrEqualTo(label.rectTransform.rect.width + 0.5f), label.text);
        }

        private static IEnumerator WaitForScene(string name)
        {
            var deadline = Time.realtimeSinceStartupAsDouble + 10;
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == name ||
                Time.realtimeSinceStartupAsDouble >= deadline);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(name));
            yield return null;
        }

        private static Button Button(string name) => GameObject.Find(name).GetComponent<Button>();

        private static void Click(Button button)
        {
            Assert.That(button.IsInteractable(), Is.True, button.name);
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left
            }, ExecuteEvents.pointerClickHandler);
        }
    }
}
