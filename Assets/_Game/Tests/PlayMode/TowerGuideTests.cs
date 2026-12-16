using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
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
using Object = UnityEngine.Object;

namespace Veilward.Tests.PlayMode
{
    public sealed class TowerGuideTests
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
            _root = Path.Combine(Path.GetTempPath(), "veilward-guide-" + Guid.NewGuid().ToString("N"));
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

        private static TowerGuide Guide => Object.FindFirstObjectByType<TowerGuide>();
        private static Button Button(string name) => GameObject.Find(name).GetComponent<Button>();
        private static Text Label(string name) => GameObject.Find(name).GetComponent<Text>();
        private static Vector2 Center(Button button)
        {
            var rect = (RectTransform)button.transform;
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }

        private static GameObject Hit(PointerEventData pointer)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.That(hits, Is.Not.Empty, pointer.position.ToString());
            return hits[0].gameObject;
        }

        private static void Click(Button button)
        {
            Canvas.ForceUpdateCanvases();
            var pointer = new PointerEventData(EventSystem.current) { position = Center(button) };
            var target = Hit(pointer);
            Assert.That(target, Is.EqualTo(button.gameObject), button.name);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerClickHandler);
        }

        private static Text LinkLabel(int index, string child) =>
            Button("Link " + index).transform.Find(child).GetComponent<Text>();

        [UnityTest]
        public IEnumerator EveryRecipeAndIngredientKeepsLevelAndResetsDescription()
        {
            Click(Guide.OpenButton);
            yield return null;
            var catalog = new TowerGuideCatalog(Menu.FirstMission.Scenario);
            foreach (var id in catalog.Schools.Take(catalog.BaseCount))
            for (int level = 1; level <= 3; level++)
            {
                Click(Button("Level " + level));
                int index = 0;
                foreach (var recipe in catalog.Recipes.Where(r => r.TryPartner(id, out _)))
                {
                    foreach (var source in new[] { recipe.Left, recipe.Right })
                    {
                        Click(Button("School " + id.Value));
                        yield return null;
                        Assert.That(Label("Price").text, Is.EqualTo(UiStrings.Format(
                            level == 1 ? "guide.build" : "guide.upgrade", catalog.Definition(id, level).Price)));
                        var scroll = GameObject.Find("Guide Details").GetComponent<ScrollRect>();
                        scroll.verticalNormalizedPosition = 0;
                        Click(Button("Link " + index));
                        yield return null;
                        Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(1).Within(.001f));
                        Assert.That(Label("Guardian").text, Is.EqualTo(TowerDisplay.ArchetypeName(recipe.Result)));
                        Assert.That(Label("Formula").text, Does.Contain("+").And.Contain("→"));
                        Assert.That(LinkLabel(0, "Extra").text, Is.EqualTo(UiStrings.Format("guide.extra",
                            catalog.Surcharge(recipe.Left, recipe.Result, level))));
                        Assert.That(LinkLabel(1, "Extra").text, Is.EqualTo(UiStrings.Format("guide.extra",
                            catalog.Surcharge(recipe.Right, recipe.Result, level))));
                        Click(Button(source == recipe.Left ? "Link 0" : "Link 1"));
                        Assert.That(Label("Guardian").text, Is.EqualTo(TowerDisplay.ArchetypeName(source)));
                        Assert.That(Button("Level " + level).GetComponent<EvolutionFrame>().DoubleBorder);
                    }
                    index++;
                }
            }
        }

        private string[] Profile() => Directory.GetFiles(_root, "*", SearchOption.AllDirectories)
            .OrderBy(f => f).Select(f => f + File.GetLastWriteTimeUtc(f).Ticks + Convert.ToBase64String(File.ReadAllBytes(f))).ToArray();

        [UnityTest]
        public IEnumerator CleanProfileBlocksMenuAcrossTouchesAndEscape()
        {
            using var touch = new SyntheticTouchscreen();
            var before = Profile();
            var menu = Menu;
            var settings = Object.FindFirstObjectByType<MusicSettingsPanel>();
            var mapNode = View.Node(0);
            yield return Tap(touch, Guide.OpenButton, 1);
            Assert.That(Guide.IsOpen);
            Assert.That(Label("Guardian").text, Is.EqualTo("Ember Lantern"));
            Assert.That(Button("Level 1").GetComponent<EvolutionFrame>().DoubleBorder);
            Assert.That(View.CampaignButton.IsInteractable(), Is.False);
            Assert.That(settings.OpenButton.IsInteractable(), Is.False);
            foreach (var target in new[] { View.CampaignButton, settings.OpenButton, menu.ContinueButton, Guide.OpenButton })
                Assert.That(Hit(new PointerEventData(EventSystem.current) { position = Center(target) }),
                    Is.Not.EqualTo(target.gameObject));
            View.CampaignButton.onClick.Invoke();
            settings.Open();
            View.StartButton.onClick.Invoke();
            menu.ContinueButton.onClick.Invoke();
            Assert.That(settings.IsOpen || View.IsOpen, Is.False);
            var scroll = GameObject.Find("Guide Details").GetComponent<ScrollRect>();
            var pointer = new PointerEventData(EventSystem.current)
                { position = scroll.viewport.TransformPoint(scroll.viewport.rect.center), scrollDelta = Vector2.down * 30 };
            Assert.That(Hit(pointer), Is.EqualTo(scroll.gameObject));
            ExecuteEvents.Execute(Hit(pointer), pointer, ExecuteEvents.scrollHandler);
            yield return null;
            Assert.That(scroll.verticalNormalizedPosition, Is.LessThan(.01f));
            var held = Center(Button("Link 0"));
            touch.Press(held, 2);
            yield return null;
            yield return Tap(touch, Button("Link 2"), 3);
            touch.Release(held, 2);
            yield return null;
            yield return null;
            Assert.That(Label("Guardian").text, Is.EqualTo("Lava Guardian"));
            Assert.That(LinkLabel(0, "Extra").text, Is.EqualTo("Extra 40 gold"));
            Assert.That(LinkLabel(1, "Extra").text, Is.EqualTo("Extra 20 gold"));
            yield return Tap(touch, Button("Link 1"), 4);
            Assert.That(Label("Guardian").text, Is.EqualTo("Shard Seal"));
            held = Center(View.CampaignButton);
            touch.Press(held, 5);
            yield return null;
            yield return Tap(touch, Guide.BackButton, 6);
            Assert.That(Guide.IsOpen, Is.False);
            Assert.That(View.CampaignButton.IsInteractable(), Is.False);
            touch.Release(held, 5);
            yield return null;
            yield return null;
            Assert.That(View.IsOpen, Is.False);
            Click(Guide.OpenButton);
            Assert.That(Label("Guardian").text, Is.EqualTo("Ember Lantern"));
            Assert.That(Guide.HandleBackAction());
            Assert.That(Guide.HandleBackAction(), Is.False);
            Guide.OpenButton.onClick.Invoke();
            Assert.That(Guide.IsOpen, Is.False);
            yield return null;
            yield return null;
            Click(Guide.OpenButton);
            yield return null;
            Click(Button("Link 2"));
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                yield return null;
                yield return null;
                Assert.That(Guide.IsOpen, Is.False);
            }
            finally { InputSystem.RemoveDevice(keyboard); }
            Assert.That(Menu, Is.SameAs(menu));
            Assert.That(View.Node(0), Is.SameAs(mapNode));
            Assert.That(BattleSessionContext.Consume(), Is.Null);
            Assert.That(Profile(), Is.EqualTo(before));
            yield return null;
            Click(settings.OpenButton);
            Assert.That(settings.IsOpen);
            yield return null;
            Guide.OpenButton.onClick.Invoke();
            Assert.That(Guide.IsOpen, Is.False);
            Click(settings.CloseButton);
            yield return null;
            Click(View.CampaignButton);
            yield return null;
            Assert.That(View.IsOpen);
            Click(View.BackButton);
            Assert.That(View.IsOpen, Is.False);
        }

        private static IEnumerator Tap(SyntheticTouchscreen touch, Button button, int id)
        {
            var position = Center(button);
            touch.Press(position, id);
            yield return null;
            touch.Release(position, id);
            yield return null;
            yield return null;
        }

        [UnityTest] public IEnumerator ContinueCurrentWave() => ContinueAfterGuide(false);
        [UnityTest] public IEnumerator ContinueHistoricalWave() => ContinueAfterGuide(true);

        private IEnumerator ContinueAfterGuide(bool historical)
        {
            var config = Menu.FirstMission.Scenario;
            var id = historical ? WaveCheckpointCompatibility.LegacyEightWaveContentId : config.NewGameContentId;
            var sim = historical ? config.CreateHistoricalAllOpenSimulation() : config.CreateSessionSimulation(id);
            var save = new WaveCheckpointEnvelope
            {
                schemaVersion = historical ? 2 : WaveCheckpointStore.SchemaFor(id),
                scenarioContentId = id,
                state = sim.ExportCheckpoint()
            };
            save.state.waveIndex = 1;
            File.WriteAllText(_store.PrimaryPath, WaveCheckpointJson.Serialize(save));
            File.Copy(_store.PrimaryPath, _store.BackupPath);
            Assert.That(new TutorialProgressStore(_root).TryWrite(TutorialProgress.Skipped));
            Assert.That(new CampaignProgressStore(_root).TryUnlockBridge());
            Menu.RefreshCheckpointStatus();
            Assert.That(Menu.ContinueButton.interactable);
            var before = Profile();
            var held = Center(Menu.ContinueButton);
            using (var touch = new SyntheticTouchscreen())
            {
                touch.Press(held, 11);
                yield return null;
                yield return Tap(touch, Guide.OpenButton, 12);
                Assert.That(Guide.IsOpen);
                Click(Button("Link 2"));
                Assert.That(Label("Guardian").text, Is.EqualTo("Lava Guardian"));
                Click(Button("Link 1"));
                Assert.That(Label("Guardian").text, Is.EqualTo("Shard Seal"));
                Assert.That(Menu.ContinueButton.IsInteractable(), Is.False);
                Click(Guide.BackButton);
                touch.Release(held, 11);
                yield return null;
                yield return null;
            }
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu"));
            Assert.That(BattleSessionContext.Consume(), Is.Null);
            Assert.That(Profile(), Is.EqualTo(before));
            Click(Menu.ContinueButton);
            yield return null;
            yield return null;
            var state = Object.FindFirstObjectByType<BattleSceneController>().Simulation.State;
            Assert.That(state.WaveIndex, Is.EqualTo(1));
            Assert.That(state.ElementProgression.RulesId, Is.EqualTo(sim.State.ElementProgression.RulesId));
            Assert.That(state.Gold, Is.EqualTo(save.state.gold));
        }

#if UNITY_EDITOR
        [UnityTest, Timeout(120000)]
        public IEnumerator MenuAtLandscapeSizes()
        {
            yield return CampaignMenuTestUi.AtGameViewSizes(VerifySize, ("20x9", 1600, 720),
                ("16x10", 1600, 1000), ("16x9", 1920, 1080), ("compact", 1136, 640), ("phone", 2556, 1179));
        }

        private IEnumerator VerifySize(string aspect)
        {
            UiStrings.SetLanguage(UiLanguage.Russian);
            var output = Environment.GetEnvironmentVariable("VEILWARD_GUIDE");
            if (!string.IsNullOrEmpty(output)) yield return new WaitForSecondsRealtime(.2f);
            yield return CampaignMenuTestUi.Capture(output, aspect + "-menu");
            var area = Object.FindFirstObjectByType<BattleHudSafeArea>();
            var screen = new Vector2(Screen.width, Screen.height);
            var inset = aspect switch
            {
                "compact" => new Rect(0, 0, screen.x, screen.y),
                "phone" => new Rect(132, 63, screen.x - 264, screen.y - 63),
                _ => new Rect(84, 0, screen.x - 228, screen.y)
            };
            area.enabled = false;
            typeof(BattleHudSafeArea).GetMethod("ApplySafeArea", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(area, new object[] { inset, screen, 1f });
            yield return null;
            if (aspect == "20x9" && !string.IsNullOrEmpty(output))
                yield return RecordPath(Path.Combine(output, "film"));
            Click(Guide.OpenButton);
            yield return null;
            var catalog = new TowerGuideCatalog(Menu.FirstMission.Scenario);
            foreach (var language in new[] { UiLanguage.Russian, UiLanguage.English })
            {
                int guard = 0;
                while (UnityEditor.ShaderUtil.anythingCompiling && guard++ < 600) yield return null;
                Assert.That(UnityEditor.ShaderUtil.anythingCompiling, Is.False);
                var old = Label("Guardian").text;
                UiStrings.SetLanguage(language);
                yield return null;
                yield return null;
                if (language == UiLanguage.English)
                {
                    Assert.That(Label("Guardian").text, Is.Not.EqualTo(old));
                    Assert.That(Label("Guardian").text, Is.EqualTo(TowerDisplay.ArchetypeName(catalog.Schools[^1])));
                    Assert.That(Button("Level 3").GetComponent<EvolutionFrame>().DoubleBorder);
                }
                foreach (var id in catalog.Schools)
                {
                    Click(Button("School " + id.Value));
                    for (int level = 1; level <= 3; level++)
                    {
                        Click(Button("Level " + level));
                        yield return null;
                        var name = $"{aspect}-{language}-{id.Value}-{level}";
                        var d = catalog.Definition(id, level);
                        Assert.That(Label("Guardian").text, Is.EqualTo(TowerDisplay.ArchetypeName(id)));
                        Assert.That(Label("Stats").text, Is.EqualTo(UiStrings.Format("guide.stats", d.Damage, d.Range, d.FireRate)));
                        Assert.That(Label("Effect").text, Is.EqualTo(catalog.Effect(d)));
                        if (id.Value is "flame" or "magma" or "wildfire" or "gale" && level != 2)
                            yield return CampaignMenuTestUi.Capture(output, name);
                        VerifyLayout(inset, name);
                        if (!string.IsNullOrEmpty(output) && id.Value == "tide" && level == 2 && aspect == "16x10")
                        {
                            var scroll = GameObject.Find("Guide Details").GetComponent<ScrollRect>();
                            scroll.verticalNormalizedPosition = 0;
                            yield return CampaignMenuTestUi.Capture(output, name + "-reaction");
                        }
                    }
                }
            }
            Click(Guide.BackButton);
            area.enabled = true;
            yield return null;
            yield return null;
        }

        private static IEnumerator RecordPath(string path)
        {
            using var touch = new SyntheticTouchscreen();
            int frame = 0;
            Directory.CreateDirectory(path);
            IEnumerator Frames(int count)
            {
                for (int i = 0; i < count; i++)
                {
                    yield return new WaitForEndOfFrame();
                    var screen = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(path, (frame++).ToString("D3") + ".jpg"), screen.EncodeToJPG(94));
                    Object.Destroy(screen);
                }
            }

            IEnumerator Touch(Button button, int id, int hold)
            {
                var point = Center(button);
                touch.Press(point, id);
                yield return Frames(3);
                touch.Release(point, id);
                yield return Frames(hold);
            }

            yield return Frames(10);
            yield return Touch(Guide.OpenButton, 21, 17);
            Assert.That(Guide.IsOpen);
            yield return Touch(Button("Link 2"), 22, 23);
            Assert.That(Label("Guardian").text, Is.EqualTo("Лавовый страж"));
            yield return Touch(Button("Level 3"), 23, 16);
            yield return Touch(Button("Link 1"), 24, 15);
            Assert.That(Label("Guardian").text, Is.EqualTo("Осколочная печать"));
            yield return Touch(Guide.BackButton, 25, 10);
            Assert.That(Guide.IsOpen, Is.False);
        }

        private static void VerifyLayout(Rect area, string name)
        {
            Canvas.ForceUpdateCanvases();
            var root = GameObject.Find("Tower Guide");
            var corners = new Vector3[4];
            foreach (var button in root.GetComponentsInChildren<Button>())
            {
                var rect = (RectTransform)button.transform;
                Assert.That(Mathf.Min(rect.rect.width, rect.rect.height), Is.GreaterThanOrEqualTo(60f), button.name);
                rect.GetWorldCorners(corners);
                foreach (var point in corners)
                    Assert.That(area.Contains(Vector2.Lerp(point, Center(button), .001f)), Is.True, name + button.name);
                foreach (var corner in corners)
                    Assert.That(Hit(new PointerEventData(EventSystem.current)
                        { position = Vector2.Lerp(corner, Center(button), .05f) }), Is.EqualTo(button.gameObject), name + button.name);
            }
            foreach (var label in root.GetComponentsInChildren<Text>())
            {
                Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height + 1),
                    $"{name} {label.name} ({label.rectTransform.rect.size}) {label.text}");
                Assert.That(label.cachedTextGenerator.characterCountVisible, Is.GreaterThanOrEqualTo(
                    System.Text.RegularExpressions.Regex.Replace(label.text, "</?b>", "").TrimEnd().Length),
                    name + label.name + label.text);
            }
        }
#endif
    }
}
