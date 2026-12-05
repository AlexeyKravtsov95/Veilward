using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
using Veilward.Tests.Shared;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Veilward.Tests.PlayMode
{
    public sealed class SanctuaryTutorialPlayModeTests
    {
        private const float StepSeconds = 1f / SimulationTiming.TicksPerSecond;
        private const string Output = "TestResults/TUTORIAL51";
        private static readonly GridCoordinate FirstCell = new GridCoordinate(-1, -1);

        private string _directory;
        private WaveCheckpointStore _store;
        private Touchscreen _touchscreen;
        private int _touchId;

        private static BattleSceneController Battle => Object.FindFirstObjectByType<BattleSceneController>();
        private static Button Speed => Find<Button>("Battle Speed Button");
        private static Button Tutorial => Find<Button>("Tutorial Action Button");

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Output, Guid.NewGuid().ToString("N"));
            _store = new WaveCheckpointStore(_directory);
            MainMenuController.CheckpointStoreFactory = () => _store;
            BattleSessionContext.Clear();
            _touchscreen = InputSystem.AddDevice<Touchscreen>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.RemoveDevice(_touchscreen);
            MainMenuController.CheckpointStoreFactory = null;
            BattleSessionContext.Clear();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
        }

        [UnityTest]
        public IEnumerator FlameFirstRun_TriggersSteamAndUnlocksSpeed()
        {
            yield return PlayFirstReaction("flame", ReactionKind.Steam);
        }

        [UnityTest]
        public IEnumerator GaleFirstRun_TriggersStormAndUnlocksSpeed()
        {
            yield return PlayFirstReaction("gale", ReactionKind.Storm);
        }

        private IEnumerator PlayFirstReaction(string starter, ReactionKind expected)
        {
            yield return NewGame();
            Assert.That(Find<Text>("Choice Help").text, Is.EqualTo(UiStrings.Get("tutorial.choose_start")));
            AssertSpeed(1, available: false);
            yield return Choose(starter);
            AssertHint("tutorial.build");
            AssertSpeed(1, available: false);
            if (starter == "flame") yield return Capture("01-first-build");
            yield return Build(starter, FirstCell);
            AssertHint("tutorial.start_wave");
            if (starter == "flame") yield return Build(starter, new GridCoordinate(1, 1));
            Click(Find<Button>("Start Wave Button"));
            yield return null;
            AssertHint("tutorial.seal");
            AssertSpeed(1, available: false);
            AdvanceCombat();
            yield return null;
            Click(Find<Button>("Next Wave Button"));
            yield return null;
            AssertHint("tutorial.manage_tower");

            if (starter == "gale") yield return Build(starter, new GridCoordinate(1, 0));
            Click(Find<Button>("Start Wave Button"));
            AdvanceCombat();
            yield return null;
            Click(Find<Button>("Next Wave Button"));
            yield return null;
            Click(Find<Button>("Start Wave Button"));
            AdvanceCombat();
            yield return null;
            Assert.That(Find<Text>("Choice Help").text, Is.EqualTo(UiStrings.Get("tutorial.choose_three")));
            yield return Choose("tide");
            Click(Find<Button>("Next Wave Button"));
            yield return null;
            AssertHint("tutorial.pair." + starter);

            Click(Find<Button>("Pause Button"));
            yield return null;
            var stable = StableState();
            Click(Find<Button>("Reactions Button"));
            yield return null;
            Assert.That(Find<Text>("Steam Guide").text, Is.EqualTo(UiStrings.Get("tutorial.steam")));
            Assert.That(Find<Text>("Storm Guide").text, Is.EqualTo(UiStrings.Get("tutorial.storm")));
            Assert.That(Find<Text>("Reaction Rules").text, Is.EqualTo(UiStrings.Get("tutorial.reaction_rules")));
            if (starter == "flame") yield return Capture("02-reaction-guide");
            Click(Find<Button>("Close Reactions Button"));
            yield return null;
            yield return null;
            Assert.That(StableState(), Is.EqualTo(stable));
            Click(Find<Button>("Resume Button"));
            yield return null;
            AssertSpeed(1, available: false);

            var tideCell = starter == "flame" ? new GridCoordinate(-1, 0) : new GridCoordinate(2, 0);
            yield return Build("tide", tideCell);
            var effects = Battle.GetComponentsInChildren<ReactionEffectView>(true);
            Click(Find<Button>("Start Wave Button"));
            var checkpoint = File.ReadAllBytes(_store.PrimaryPath);
            ReactionEffectView pair = null;
            AdvanceCombat(() =>
            {
                pair = effects.FirstOrDefault(effect => effect.Event.Kind == expected &&
                    effect.Event.TriggerKind == ReactionTriggerKind.StatusPair && effect.HitCount > 0);
                return pair != null;
            });
            Assert.That(pair, Is.Not.Null, $"Expected a {expected} StatusPair in wave 4.");
            Assert.That(pair.GetHit(0).AppliedHpLoss, Is.Positive);
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(checkpoint));
            Assert.That(new CampaignProgressStore(_directory).IsBridgeUnlocked, Is.False);
            TestContext.WriteLine($"{starter} → {expected} · tick {pair.Event.Tick} · {pair.GetHit(0).AppliedHpLoss} HP");
            yield return null;
            AssertHint("tutorial.reaction_done");
            AssertSpeed(1, available: true);
            Click(Speed);
            AssertSpeed(2, available: true);
            if (starter == "flame") yield return Capture("03-unlocked-x2");

            yield return ReturnThroughPause();
            Click(Find<Button>("Continue Button"));
            yield return LoadedBattle();
            AssertSpeed(1, available: true);
            Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(Battle.Simulation.State.Towers.Any(tower => tower.Coordinate == tideCell), Is.True);
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(checkpoint));
        }

        [UnityTest]
        public IEnumerator ContinueSkipAndReplay_KeepSaveEconomyAndCampaign()
        {
            var campaign = new CampaignProgressStore(_directory);
            Assert.That(campaign.TryUnlockObservatory(), Is.True);
            yield return NewGame();
            yield return Choose("flame");
            yield return Build("flame", FirstCell);
            Click(Find<Button>("Opening Fox Dismiss"));
            yield return null;
            Assert.That(Battle.OpeningFoxBanner.IsVisible, Is.False);
            AssertSpeed(1, available: false);
            var stable = StableState();
            var gold = Battle.Simulation.State.Gold;

            yield return ReturnThroughPause();
            Assert.That(Find<Button>("Continue Button").interactable, Is.True);
            Click(Find<Button>("Continue Button"));
            yield return LoadedBattle();
            AssertHint("tutorial.start_wave");
            AssertSpeed(1, available: false);
            Assert.That(StableState(), Is.EqualTo(stable));
            Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(gold));

            Click(Find<Button>("Pause Button"));
            yield return null;
            Assert.That(Find<Text>("Pause Save Status").text, Is.EqualTo(UiStrings.Get("pause.save.continue")));
            Assert.That(Label(Tutorial), Is.EqualTo(UiStrings.Get("tutorial.skip")));
            Click(Tutorial);
            yield return null;
            Assert.That(Label(Tutorial), Is.EqualTo(UiStrings.Get("tutorial.replay")));
            Assert.That(StableState(), Is.EqualTo(stable));
            Click(Find<Button>("Resume Button"));
            yield return null;
            Assert.That(Battle.OpeningFoxBanner.IsVisible, Is.False);
            AssertSpeed(1, available: true);
            Click(Speed);

            Click(Find<Button>("Pause Button"));
            yield return null;
            Click(Tutorial);
            Click(Find<Button>("Resume Button"));
            yield return null;
            AssertHint("tutorial.start_wave");
            AssertSpeed(2, available: true);
            Click(Speed);
            AssertSpeed(1, available: true);

            Assert.That(StableState(), Is.EqualTo(stable));
            Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(gold));
            Assert.That(Battle.Simulation.State.Towers.Count, Is.EqualTo(1));
            Assert.That(campaign.IsBridgeUnlocked && campaign.IsObservatoryUnlocked, Is.True);
            yield return ReturnThroughPause();

            Click(Find<Button>("Continue Button"));
            yield return LoadedBattle();
            AssertSpeed(1, available: true);
            Assert.That(Battle.OpeningFoxBanner.IsVisible, Is.False);
            Assert.That(StableState(), Is.EqualTo(stable));

            yield return ReturnThroughPause();
            Click(Find<Button>("New Game Button"));
            yield return LoadedBattle();
            yield return Choose("gale");
            AssertSpeed(1, available: true);
            Assert.That(Battle.Simulation.State.Towers, Is.Empty);
            Assert.That(campaign.IsBridgeUnlocked && campaign.IsObservatoryUnlocked, Is.True);
        }

        [UnityTest]
        public IEnumerator ExistingCheckpointWithoutTutorialMarker_ContinuesAtNormalSpeedWithToggleAvailable()
        {
            yield return NewGame();
            yield return Choose("gale");
            yield return Build("gale", FirstCell);
            var stable = StableState();
            yield return ReturnThroughPause();

            // Эмулируем каталог до #51, сохраняя исходные байты обоих слотов.
            File.Delete(Path.Combine(_directory, "sanctuary-tutorial-v1"));
            Click(Find<Button>("Continue Button"));
            yield return LoadedBattle();
            Assert.That(Battle.OpeningFoxBanner.IsVisible, Is.False);
            Assert.That(StableState(), Is.EqualTo(stable));
            AssertSpeed(1, available: true);
            Click(Speed);
            AssertSpeed(2, available: true);
        }

        [UnityTest]
        public IEnumerator LateTips_ExplainTheSecondChoiceAndWardenAtTheirOwnWaves()
        {
            var script = JsonUtility.FromJson<BossMissionScript>(
                File.ReadAllText("Docs/review/BALANCE.1/inputs/flame-experienced.commands.json"));
            yield return NewGame();
            yield return Choose(script.start);

            for (var wave = 1; wave <= 7; wave++)
            {
                foreach (var command in script.commands.Where(command => command.wave == wave))
                    yield return Build(command.type, new GridCoordinate(command.x, command.y));

                Click(Find<Button>("Start Wave Button"));
                AdvanceCombat(script: script);
                yield return null;
                if (wave == 3 || wave == 6)
                {
                    Assert.That(Find<Text>("Choice Help").text,
                        Is.EqualTo(UiStrings.Get(wave == 3 ? "tutorial.choose_three" : "tutorial.choose_six")));
                    yield return Choose(wave == 3 ? script.after3 : script.after6);
                }

                Click(Find<Button>("Next Wave Button"));
                yield return null;
            }

            AssertHint("tutorial.warden");
            Assert.That(Find<Text>("Boss Notice").text, Does.Contain("Rift Warden"));
            var fox = Find<RectTransform>("Opening Fox Panel");
            var boss = Find<RectTransform>("Boss Panel");
            yield return Capture("04-warden-x1");
            AssertSpeed(1, available: true);
            Click(Speed);
            yield return null;
            AssertSpeed(2, available: true);
            AssertHint("tutorial.warden");
            var speedBounds = ScreenBounds((RectTransform)Speed.transform);
            Assert.That(ScreenBounds(fox).Overlaps(ScreenBounds(boss)), Is.False);
            Assert.That(speedBounds.Overlaps(ScreenBounds(fox)), Is.False);
            Assert.That(speedBounds.Overlaps(ScreenBounds(Find<RectTransform>("Opening Fox Dismiss"))), Is.False);
            yield return Capture("05-warden-x2");

            Click(Speed);
            yield return null;
            AssertSpeed(1, available: true);
            AssertHint("tutorial.warden");
        }

        private static IEnumerator NewGame()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Click(Find<Button>("New Game Button"));
            yield return LoadedBattle();
        }

        private static IEnumerator LoadedBattle()
        {
            yield return null;
            yield return null;
            yield return null;
            Assert.That(Battle, Is.Not.Null);
        }

        private static IEnumerator ReturnThroughPause()
        {
            Click(Find<Button>("Pause Button"));
            yield return null;
            yield return null;
            Click(Find<Button>("Main Menu Button"));
            yield return null;
            yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu"));
        }

        private static IEnumerator Choose(string name)
        {
            yield return null;
            Click(Find<Button>(name));
            Click(Find<Button>("Confirm Element Button"));
            yield return null;
            yield return null;
        }

        private IEnumerator Build(string id, GridCoordinate cell)
        {
            var position = (Vector2)Camera.main.WorldToScreenPoint(Battle.GetCellCenter(cell));
            InputSystem.QueueStateEvent(_touchscreen, new TouchState { touchId = ++_touchId, phase = TouchPhase.Began, position = position });
            yield return null;
            InputSystem.QueueStateEvent(_touchscreen, new TouchState { touchId = _touchId, phase = TouchPhase.Ended, position = position });
            yield return null;
            yield return null;
            var placement = Battle.GetComponent<BattlePlacementController>();
            Assert.That(placement.HasSelection, Is.True, $"Touch at {position} for {cell}");
            Assert.That(placement.SelectedCell, Is.EqualTo(cell));
            var gold = Battle.Simulation.State.Gold;
            Click(Find<Button>("Catalog " + id));
            var confirm = Find<Button>("Confirm Button");
            Assert.That(confirm.interactable, Is.True, $"{id} at {cell}, gold {gold}. {Find<Text>("Build Stats").text}");
            Click(confirm);
            yield return null;
            Assert.That(Battle.Simulation.State.Towers.Any(tower => tower.Coordinate == cell &&
                tower.Definition.Id.Value == id), Is.True);
            Assert.That(Battle.Simulation.State.Gold, Is.InRange(0, gold - 1));
        }

        private static void AdvanceCombat(Func<bool> stop = null, BossMissionScript script = null)
        {
            var battle = Battle;
            Assert.That(battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Combat));
            var ability = battle.GetComponent<AbilityController>();
            for (var i = 0; i < 3000 && battle.Simulation.State.Phase == BattlePhase.Combat; i++)
            {
                if (script != null && script.TryCenter(battle.Simulation, out var center))
                {
                    Assert.That(ability.BeginPreview() && ability.SelectTarget(center) && ability.ConfirmPreview(), Is.True);
                    ability.DispatchIntent();
                    Assert.That(ability.LastCast?.Succeeded, Is.True);
                }
                battle.AdvanceFrame(StepSeconds);
                if (stop?.Invoke() == true) return;
            }

            Assert.That(battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
        }

        private string[] StableState() =>
            new[] { _store.PrimaryPath, _store.BackupPath, Path.Combine(_directory, "campaign-progress-v1"),
                    Path.Combine(_directory, "campaign-observatory-v1") }
                .Select(path => File.Exists(path) ? Convert.ToBase64String(File.ReadAllBytes(path)) : null)
                .ToArray();

        private static void AssertHint(string key)
        {
            Assert.That(Battle.OpeningFoxBanner.IsVisible, Is.True, key);
            Assert.That(Battle.OpeningFoxBanner.Message, Is.EqualTo(UiStrings.Get(key)));
        }

        private static void AssertSpeed(int multiplier, bool available)
        {
            Assert.That(Battle.BattleSpeed, Is.EqualTo(multiplier));
            Assert.That(Speed.interactable, Is.EqualTo(available));
            Assert.That(Label(Speed), Is.EqualTo("×" + multiplier));
            if (!available)
            {
                Speed.onClick.Invoke();
                Assert.That(Battle.BattleSpeed, Is.EqualTo(1));
            }
        }

        private static T Find<T>(string name) where T : Component =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(view => view.name == name);

        private static string Label(Button button) => button.GetComponentInChildren<Text>().text;

        private static Rect ScreenBounds(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var min = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            var max = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static void Click(Button button)
        {
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)button.transform;
            var pointer = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center))
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.That(button.isActiveAndEnabled && button.interactable, Is.True, button.name);
            Assert.That(hits.Select(hit => hit.gameObject.name).FirstOrDefault(), Is.EqualTo(button.name), $"{button.name} at {pointer.position}, size {rect.rect.size}");
            pointer.pointerCurrentRaycast = hits[0];
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        private static IEnumerator Capture(string label)
        {
            if (Environment.GetEnvironmentVariable("VEILWARD_TUTORIAL_CAPTURE") != "1") yield break;
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            Assert.That(image, Is.Not.Null);
            Directory.CreateDirectory(Output);
            File.WriteAllBytes(Path.Combine(Output, label + ".png"), image.EncodeToPNG());
            Object.Destroy(image);
        }
    }
}
