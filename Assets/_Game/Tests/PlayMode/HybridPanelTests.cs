#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Veilward.Application;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;
using Object = UnityEngine.Object;
using Content = Veilward.Infrastructure.WaveCheckpointCompatibility;

namespace Veilward.Tests.PlayMode
{
    public sealed partial class HybridPanelTests
    {
        private string _root;
        private UiLanguage _language;
        private BattleSceneController Battle => Object.FindFirstObjectByType<BattleSceneController>();
        private BattlePlacementController Placement => Object.FindFirstObjectByType<BattlePlacementController>();
        private static readonly GridCoordinate Left = new GridCoordinate(-2, 0);
        private static readonly GridCoordinate Right = new GridCoordinate(2, 0);
        private static string Output => Environment.GetEnvironmentVariable("VEILWARD_HYBRID");

        [SetUp]
        public void Setup()
        {
            _language = UiStrings.Language;
            _root = Path.Combine(Path.GetTempPath(), "hybrid-" + Guid.NewGuid());
            Assert.That(new TutorialProgressStore(_root).TryWrite(TutorialProgress.Skipped));
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            BattleSessionContext.Clear();
            UiStrings.SetLanguage(_language);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private IEnumerator Load(string id)
        {
            BattleSessionContext.SetNewGame(new WaveCheckpointStore(_root), id);
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Historical()
        {
            if (string.IsNullOrEmpty(Output)) yield return Before(null);
            else yield return CampaignMenuTestUi.AtGameViewSizes(aspect => Before(Path.Combine(Output, aspect)));
        }

        private IEnumerator Before(string path)
        {
            UiStrings.SetLanguage(UiLanguage.Russian);
            yield return Load(Content.SanctuaryTowerUpgradeContentId);
            Assert.That(Battle.ChooseElement(new ChooseElementCommand("start-resonance", "flame")).Success);
            yield return null;
            Assert.That(Battle.PlaceTower(new TowerDefinitionId("flame"), Left).Success);
            Assert.That(Placement.TrySelectCell(Left));
            Assert.That(Placement.CatalogButtons.Count, Is.EqualTo(6));
            yield return CampaignMenuTestUi.Capture(path, "before");
            Assert.That(Battle.IsPaused, Is.False);
            Assert.That(Placement.SelectedTowerId.HasValue);
        }

        private static Button Button(string path) => GameObject.Find(path).GetComponent<Button>();
        private static Button Option(int i) => Button("Evolution/Choice " + i);
        private static Button Confirm => Button("Evolution/Confirm");
        private const string Current = "eight-wave-ability-boss-v5";
        [UnityTest]
        public IEnumerator ContinueV4FromCurrentMenu()
        {
            yield return Load(Content.SanctuaryTowerUpgradeContentId);
            Assert.That(Battle.ChooseElement(new ChooseElementCommand("start-resonance", "flame")).Success);
            Assert.That(Battle.PlaceTower(new TowerDefinitionId("flame"), Left).Success);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            var slot = new WaveCheckpointStore(_root);
            menu.ConfigureStore(slot);
            Assert.That(menu.ContinueButton.interactable);
            var saved = File.ReadAllBytes(slot.PrimaryPath);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            var state = Battle.Simulation.State;
            Assert.That(state.ElementProgression.RulesId, Is.EqualTo("wave-unlocks-v1"));
            Assert.That(state.ElementProgression.StartResonanceId, Is.EqualTo("flame"));
            Assert.That(state.Gold, Is.EqualTo(80));
            Assert.That(Placement.CatalogButtons.Count, Is.EqualTo(6));
            Assert.That(Battle.PlaceTower(new TowerDefinitionId("tide"), Right).Success, Is.False);
            Assert.That(File.ReadAllBytes(slot.PrimaryPath), Is.EqualTo(saved));
        }

        private static Vector2 Center(Button button)
        {
            var rect = (RectTransform)button.transform;
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }

        [UnityTest]
        public IEnumerator TwoTouchesCannotChangePendingPurchase()
        {
            using var touch = new SyntheticTouchscreen();
            yield return Load(Current);
            var battle = Battle;
            var state = battle.Simulation.State;
            Assert.That(battle.PlaceTower(new TowerDefinitionId("flame"), Left).Success);
            Assert.That(battle.PlaceTower(new TowerDefinitionId("tide"), Right).Success);
            yield return null;
            yield return touch.Tap(battle, Camera.main.WorldToScreenPoint(battle.GetCellCenter(Left)), 1);
            Assert.That(Placement.SelectedTowerId, Is.EqualTo(state.Towers[0].Id));
            var action = Center(Confirm);
            Assert.That(Confirm.interactable);
            touch.Press(action, 2);
            yield return null;
            yield return touch.Tap(battle, Center(Option(1)), 3);
            Assert.That(Confirm.GetComponentInChildren<Text>().text, Is.EqualTo(UiStrings.Format("evolution.confirm", 40)));
            touch.Release(action, 2);
            yield return null;
            yield return null;
            Assert.That(state.Gold, Is.EqualTo(110));
            Assert.That(state.Towers[0].Definition.Id.Value, Is.EqualTo("flame"));
            yield return touch.Tap(battle, action, 4);
            Assert.That(state.Gold, Is.EqualTo(70));
            Assert.That(state.Towers[0].Definition.Id.Value, Is.EqualTo("steam"));
            Assert.That(state.Towers[1].Definition.Id.Value, Is.EqualTo("tide"));
        }

        [UnityTest]
        public IEnumerator FirstRunTeachesPairAfterIntrinsic()
        {
            using var touch = new SyntheticTouchscreen();
            var progress = new TutorialProgressStore(_root);
            Assert.That(progress.TryWrite(TutorialProgress.InProgress));
            yield return Load(Current);
            var battle = Battle;
            var banner = battle.OpeningFoxBanner;
            Assert.That(banner.TryGetFirstBuildCell(battle.Simulation.Grid, out var first));
            Assert.That(first, Is.EqualTo(Left));
            var tide = new GridCoordinate(-1, 0);
            yield return null;
            yield return touch.Tap(battle, Camera.main.WorldToScreenPoint(battle.GetCellCenter(first)), 1);
            yield return touch.Tap(battle, Center(Placement.CatalogButtons[0]), 2);
            yield return touch.Tap(battle, Center(Button("Confirm Button")), 3);
            Assert.That(banner.Message, Is.EqualTo(UiStrings.Get("evolution.opening")));
            Assert.That(battle.PlaceTower(new TowerDefinitionId("tide"), tide).Success);
            yield return touch.Tap(battle, Camera.main.WorldToScreenPoint(battle.GetCellCenter(first)), 4);
            yield return touch.Tap(battle, Center(Option(1)), 5);
            yield return touch.Tap(battle, Center(Confirm), 6);
            Assert.That(battle.Simulation.State.Towers[0].Definition.Id.Value, Is.EqualTo("steam"));
            for (int wave = 0; wave < 2; wave++)
            {
                if (wave == 1) Assert.That(battle.PlaceTower(new TowerDefinitionId("gale"), new GridCoordinate(1, 0)).Success);
                Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                for (int i = 0; i < 2000 && battle.Simulation.State.Phase == BattlePhase.Combat; i++)
                    battle.AdvanceFrame(1f / 30f);
                Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
                yield return null;
                Assert.That(progress.Read(), Is.EqualTo(wave == 0 ? TutorialProgress.InProgress : TutorialProgress.Completed));
                Assert.That(banner.IsVisible);
                Assert.That(banner.Message, Is.EqualTo(UiStrings.Get(wave == 0 ? "evolution.pair" : "evolution.hint")));
                yield return CampaignMenuTestUi.Capture(Output, "tutorial-" + (wave + 2));
            }
        }

        [UnityTest]
        public IEnumerator ResumeEvolutionFromDisk()
        {
            // Отдельные запуски Editor передают слот через TestResults. Обычный suite сам создаёт оба состояния.
            var stage = Environment.GetEnvironmentVariable("VEILWARD_HYBRID_COLD");
            var directory = stage is "write" or "read" ? Path.GetFullPath("TestResults/HYBRID.1/cold") : _root;
            var slot = new WaveCheckpointStore(directory);
            if (stage != "read")
            {
                BattleSessionContext.SetNewGame(slot, Current);
                yield return SceneManager.LoadSceneAsync("Battle");
                yield return null;
                Assert.That(Battle.PlaceTower(new TowerDefinitionId("tide"), Left).Success);
                Assert.That(Battle.PlaceTower(new TowerDefinitionId("gale"), Right).Success);
                Assert.That(Placement.TrySelectCell(Left));
                Option(2).onClick.Invoke();
                Confirm.onClick.Invoke();
                Assert.That(Battle.SellTower(new TowerId(2)).Success);
                Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(106));
                Assert.That(File.Exists(slot.PrimaryPath));
                if (stage == "write") yield break;
            }
            var bytes = File.ReadAllBytes(slot.PrimaryPath);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            menu.ConfigureStore(new WaveCheckpointStore(directory));
            Assert.That(menu.ContinueButton.interactable);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            var state = Battle.Simulation.State;
            var tower = state.Towers.Single();
            Assert.That(tower.Id.Value, Is.EqualTo(1));
            Assert.That(tower.Definition.Id.Value, Is.EqualTo("storm"));
            Assert.That(tower.Coordinate, Is.EqualTo(Left));
            Assert.That(state.Gold, Is.EqualTo(106));
            Assert.That(File.ReadAllBytes(slot.PrimaryPath), Is.EqualTo(bytes));
        }

        [UnityTest]
        public IEnumerator RecipeFormulaBothDirections()
        {
            if (string.IsNullOrEmpty(Output)) yield return FormulaCases(null);
            else yield return CampaignMenuTestUi.AtGameViewSizes(FormulaCases);
        }

        private IEnumerator FormulaCases(string aspect)
        {
            foreach (var language in new[] { UiLanguage.Russian, UiLanguage.English })
            foreach (var (source, partner, row, left, right) in new[]
            {
                ("flame", "tide", 1, VeilwardGlyph.Flame, VeilwardGlyph.Tide),
                ("tide", "flame", 1, VeilwardGlyph.Flame, VeilwardGlyph.Tide),
                ("tide", "gale", 2, VeilwardGlyph.Tide, VeilwardGlyph.Gale),
                ("gale", "tide", 1, VeilwardGlyph.Tide, VeilwardGlyph.Gale)
            })
            {
                UiStrings.SetLanguage(language);
                var path = aspect == null ? null : Path.Combine(Output, aspect, language.ToString());
                var recipe = left == VeilwardGlyph.Flame ? "steam" : "storm";
                var missing = new TowerDefinitionId(partner);
                yield return Load(Current);
                Assert.That(Battle.PlaceTower(new TowerDefinitionId(source), Left).Success);
                foreach (var stage in new[] { "locked", "available", "gold" })
                {
                    if (stage == "available") Assert.That(Battle.PlaceTower(missing, Right).Success);
                    if (stage == "gold") Assert.That(Battle.PlaceTower(new TowerDefinitionId("stone"), new GridCoordinate(-1, 0)).Success);
                    var gold = Battle.Simulation.State.Gold;
                    Assert.That(Placement.TrySelectCell(Left));
                    Assert.That(GameObject.Find("Evolution/Formula"), Is.Null);
                    Option(row).onClick.Invoke();
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    var formula = GameObject.Find("Evolution/Formula").GetComponent<RectTransform>();
                    var icons = formula.GetComponentsInChildren<VeilwardUiGlyph>();
                    Assert.That(icons.Select(icon => icon.Glyph), Is.EqualTo(new[] { left, right }));
                    foreach (var icon in icons)
                    {
                        Assert.That(icon.mainTexture, Is.Not.EqualTo(Texture2D.whiteTexture));
                        var dim = stage == "locked" && icon.Glyph == TowerDisplay.Glyph(missing);
                        Assert.That(icon.color.a, dim ? Is.InRange(.25f, .55f) : Is.EqualTo(1f));
                    }
                    var plus = formula.GetComponentInChildren<Text>();
                    Assert.That(plus.text, Is.EqualTo("+"));
                    Assert.That((Color32)plus.color, Is.EqualTo(new Color32(255, 219, 158, 255)));
                    Assert.That(Confirm.interactable, Is.EqualTo(stage == "available"));
                    if (stage == "locked")
                        Assert.That(Confirm.GetComponentInChildren<Text>().text, Does.Contain(TowerDisplay.Name(missing)));
                    var panel = formula.parent;
                    var effect = panel.Find("Effect").GetComponent<Text>();
                    var stats = panel.Find("Stats").GetComponent<Text>();
                    Assert.That(effect.text, Is.EqualTo(UiStrings.Get("evolution." + recipe)));
                    Assert.That(formula.anchoredPosition.y - formula.rect.height, Is.GreaterThanOrEqualTo(effect.rectTransform.anchoredPosition.y));
                    Assert.That(effect.rectTransform.anchoredPosition.y - effect.rectTransform.rect.height,
                        Is.GreaterThanOrEqualTo(stats.rectTransform.anchoredPosition.y));
                    foreach (var text in new[] { effect, stats })
                    {
                        Assert.That(text.cachedTextGenerator.characterCountVisible, Is.GreaterThanOrEqualTo(text.text.Length), text.text);
                        Assert.That(text.cachedTextGenerator.fontSizeUsedForBestFit, Is.GreaterThanOrEqualTo(text.fontSize - 1), text.text);
                    }
                    if (stage != "gold" || source == "tide" && row == 2)
                        yield return CampaignMenuTestUi.Capture(path, $"{recipe}-{source}-{stage}");
                    Option(0).onClick.Invoke();
                    Assert.That(formula.gameObject.activeInHierarchy, Is.False);
                    Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(gold));
                    Button("Evolution/Close").onClick.Invoke();
                }
            }
        }

        private int _frame;

        [UnityTest]
        public IEnumerator PanelAndContinue()
        {
            if (string.IsNullOrEmpty(Output)) yield return Session(null, false);
            else yield return CampaignMenuTestUi.AtGameViewSizes(BothLanguages);
        }

        private IEnumerator BothLanguages(string aspect)
        {
            foreach (var language in new[] { UiLanguage.Russian, UiLanguage.English })
            {
                UiStrings.SetLanguage(language);
                var path = Path.Combine(Output, aspect, language.ToString());
                yield return Session(path, aspect == "16x10" && language == UiLanguage.Russian);
            }
        }

        private IEnumerator Hold(string path, string name, bool record, int frames = 15)
        {
            yield return CampaignMenuTestUi.Capture(path, name);
            Assert.That(Battle.IsPaused, Is.False);
            if (!record) yield break;
            var folder = Path.Combine(Output, "frames");
            Directory.CreateDirectory(folder);
            for (int i = 0; i < frames; i++)
            {
                yield return new WaitForEndOfFrame();
                var screen = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder, $"{_frame++:D4}.jpg"), screen.EncodeToJPG(94));
                Object.Destroy(screen);
            }
        }

        private IEnumerator Session(string path, bool video)
        {
            yield return Load(Current);
            var battle = Battle;
            var sim = battle.Simulation;
            var placement = Placement;
            var camera = Camera.main;
            var normal = camera.rect;
            var backdrop = battle.ActiveEnvironment.transform.Find("Sanctuary Backdrop");
            var planes = new[] { backdrop.Find("Backdrop Sky"), backdrop.Find("Backdrop Clouds Mid"), backdrop.Find("Backdrop Mist Near") };
            var initialScales = planes.Select(plane => plane.localScale).ToArray();
            Assert.That(sim.State.ElementProgression.PendingChoiceId, Is.EqualTo("none"));
            Assert.That(placement.CatalogButtons.Count, Is.EqualTo(4));
            Assert.That(placement.TrySelectCell(Left));
            placement.CatalogButtons[0].onClick.Invoke();
            yield return Hold(path, "01-catalog", video);
            Button("Confirm Button").onClick.Invoke();
            yield return null;
            Assert.That(placement.TrySelectCell(Left));
            Assert.That(Confirm.interactable);
            yield return Hold(path, "02-upgrade", video);
            Assert.That(camera.rect.width, Is.LessThan(normal.width));
            foreach (var plane in planes)
            {
                var bottom = camera.WorldToViewportPoint(plane.TransformPoint(Vector3.down * .5f));
                var top = camera.WorldToViewportPoint(plane.TransformPoint(Vector3.up * .5f));
                Assert.That(bottom.y, Is.LessThanOrEqualTo(0f));
                Assert.That(top.y, Is.GreaterThanOrEqualTo(1f));
            }
            foreach (var point in sim.Path.Points)
            {
                var viewport = camera.WorldToViewportPoint(new Vector3(point.X, 0, point.Y));
                Assert.That(viewport.x, Is.InRange(.01f, .99f));
                Assert.That(viewport.y, Is.InRange(.01f, .99f));
            }
            Option(1).onClick.Invoke();
            Assert.That(Confirm.interactable, Is.False);
            yield return Hold(path, "03-locked", video);
            Button("Evolution/Close").onClick.Invoke();
            Assert.That(camera.rect, Is.EqualTo(normal));
            Assert.That(planes.Select(plane => plane.localScale), Is.EqualTo(initialScales));
            Assert.That(placement.TrySelectCell(Right));
            placement.CatalogButtons[1].onClick.Invoke();
            yield return Hold(path, "04-partner", video);
            Button("Confirm Button").onClick.Invoke();
            yield return null;
            Assert.That(placement.TrySelectCell(Right));
            Assert.That(Option(2).gameObject.activeInHierarchy);
            Option(1).onClick.Invoke();
            Assert.That(Confirm.interactable);
            yield return Hold(path, "05-available", video);
            Button("Evolution/Close").onClick.Invoke();
            Assert.That(placement.TrySelectCell(Left));
            Option(1).onClick.Invoke();
            yield return Hold(path, "06-preview", video, 24);
            var confirm = Confirm;
            confirm.onClick.Invoke();
            confirm.onClick.Invoke();
            Assert.That(sim.State.Gold, Is.EqualTo(70));
            Assert.That(sim.State.Towers[0].Definition.Id.Value, Is.EqualTo("steam"));
            Assert.That(sim.State.Towers.Count, Is.EqualTo(2));
            Assert.That(Object.FindFirstObjectByType<InkSteamView>(), Is.Not.Null);
            yield return Hold(path, "07-steam", video);
            Assert.That(placement.TrySelectCell(Left));
            Assert.That(Confirm.interactable, Is.False);
            yield return Hold(path, "08-gold", video);
            Button("Evolution/Close").onClick.Invoke();
            Assert.That(placement.TrySelectCell(Right));
            Button("Evolution/Sell").onClick.Invoke();
            Button("Confirm Sell Button").onClick.Invoke();
            Assert.That(sim.State.Gold, Is.EqualTo(112));
            Assert.That(sim.State.Towers.Count, Is.EqualTo(1));
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            menu.ConfigureStore(new WaveCheckpointStore(_root));
            Assert.That(menu.ContinueButton.interactable);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(112));
            Assert.That(Battle.Simulation.State.Towers.Single().Definition.Id.Value, Is.EqualTo("steam"));
            Assert.That(Placement.TrySelectCell(Left));
            yield return Hold(path, "09-continue", false);
            yield return Load(Current);
            Assert.That(Battle.PlaceTower(new TowerDefinitionId("gale"), Right).Success);
            Assert.That(Battle.PlaceTower(new TowerDefinitionId("tide"), Left).Success);
            yield return null;
            Assert.That(Placement.TrySelectCell(Right));
            Option(1).onClick.Invoke();
            yield return Hold(path, "10-storm-preview", false);
            var pause = Object.FindFirstObjectByType<BattlePauseController>();
            var action = Confirm;
            pause.Pause();
            action.onClick.Invoke();
            Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(100));
            Assert.That(pause.Resume());
            yield return null;
            Assert.That(Placement.TrySelectCell(Right));
            Option(1).onClick.Invoke();
            Confirm.onClick.Invoke();
            Assert.That(Battle.Simulation.State.Towers[0].Definition.Id.Value, Is.EqualTo("storm"));
            Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(70));
            yield return null;
            Assert.That(Object.FindFirstObjectByType<InkStormView>(), Is.Not.Null);
            Assert.That(Placement.TrySelectCell(Right));
            yield return Hold(path, "11-storm", false);
            yield return Load(Current);
            Assert.That(Battle.PlaceTower(new TowerDefinitionId("flame"), Left).Success);
            Assert.That(Placement.TrySelectCell(Left));
            var upgrade = Confirm;
            upgrade.onClick.Invoke();
            upgrade.onClick.Invoke();
            Assert.That(Battle.Simulation.State.Towers.Single().Level, Is.EqualTo(2));
            Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(65));
        }

        [UnityTest]
        public IEnumerator RealCampaignVictoriesRetryAndNext()
        {
            if (string.IsNullOrEmpty(Output)) yield return Victories(null);
            else yield return CampaignMenuTestUi.AtGameViewSizes(aspect => Victories(Path.Combine(Output, aspect)));
        }

        private IEnumerator Victories(string directory)
        {
            var cells = new[] { Left, new GridCoordinate(-1, 0), new GridCoordinate(1, 0), Right,
                new GridCoordinate(-2, -1), new GridCoordinate(2, 1), new GridCoordinate(-1, -1), new GridCoordinate(1, 1), new GridCoordinate(-3, -1) };
            foreach (var plan in new[] { "GTGGSSGGS", "GSGSGSGSG", "FTG1GGSS", "FTeGSGGGG" })
            {
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return null;
                Object.FindFirstObjectByType<MainMenuController>().ConfigureStore(new WaveCheckpointStore(_root));
                CampaignMenuTestUi.Start();
                yield return null;
                yield return null;
                var battle = Battle;
                var sim = battle.Simulation;
                Assert.That(sim.State.ElementProgression.AllowsEvolution);
                var action = 0;
                for (int wave = 0; wave < 8; wave++)
                {
                    while (action < plan.Length)
                    {
                        var key = plan[action];
                        if (key == 'e')
                        {
                            Assert.That(Placement.TrySelectCell(Left));
                            Option(1).onClick.Invoke();
                            Confirm.onClick.Invoke();
                            Assert.That(sim.State.Towers[0].Definition.Id.Value, Is.EqualTo("steam"));
                        }
                        else if (key == '1')
                        {
                            if (!battle.UpgradeTower(sim.State.Towers[0].Id).Success) break;
                        }
                        else
                        {
                            var id = key switch { 'F' => "flame", 'T' => "tide", 'G' => "gale", _ => "stone" };
                            if (!battle.PlaceTower(new TowerDefinitionId(id), cells[sim.State.Towers.Count]).Success) break;
                        }
                        action++;
                    }
                    Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                    for (int i = 0; i < 2000 && sim.State.Phase == BattlePhase.Combat; i++)
                        battle.AdvanceFrame(1f / 30f);
                    Assert.That(sim.State.BaseHealth, Is.EqualTo(20), plan + " W" + (wave + 1));
                    if (wave == 3)
                    {
                        Assert.That(sim.PendingBlessing, Is.Not.Null);
                        yield return null;
                        // На седьмой волне этой расстановке без гибридов нужна дальность.
                        var blessing = plan == "GSGSGSGSG" ? Blessing.Sight : Blessing.Pact;
                        Button("Blessing " + blessing).onClick.Invoke();
                        Button("Accept Blessing").onClick.Invoke();
                        Assert.That(sim.ActiveBlessing, Is.EqualTo(blessing));
                    }
                    if (wave < 7) Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
                }
                Assert.That(sim.VictoryStars, Is.EqualTo(3));
                yield return null;
                yield return CampaignMenuTestUi.Capture(directory, "victory-" + plan);
                if (plan == "FTeGSGGGG") battle.StartNextMission();
                else battle.RetryBattle();
                yield return null;
                yield return null;
                Assert.That(Battle.Simulation.State.ElementProgression.AllowsEvolution);
                Assert.That(Battle.Simulation.State.ElementProgression.RulesId, Is.EqualTo("tower-evolution-v2"));
                Assert.That(Battle.Simulation.State.Towers, Is.Empty);
                Assert.That(Battle.Simulation.BlessingState, Is.EqualTo(BlessingPhase.Before));
                Assert.That(Battle.BattleSpeed, Is.EqualTo(1));
                Assert.That(Battle.Simulation.Blessings.ContentId, Is.EqualTo(
                    plan == "FTeGSGGGG" ? "bridge-between-islands-v8" : "eight-wave-ability-boss-v9"));
                Assert.That(Battle.Simulation.State.BaseHealth, Is.EqualTo(plan == "FTeGSGGGG" ? 12 : 20));
                Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(plan == "FTeGSGGGG" ? 170 : 240));
            }
            Assert.That(Battle.PlaceTower(new TowerDefinitionId("tide"), new GridCoordinate(-2, -1)).Success);
            Assert.That(Placement.TrySelectCell(new GridCoordinate(-2, -1)));
            yield return CampaignMenuTestUi.Capture(directory, "bridge");
        }
    }
}
#endif
