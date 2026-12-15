using System;
using System.Collections;
using System.Collections.Generic;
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
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Veilward.Tests.PlayMode
{
    public sealed class ProductionUiPlayModeTests : HistoricalCampaignFixture
    {
        private static readonly GridCoordinate FirstCell = new GridCoordinate(-4, 0);
        private static readonly GridCoordinate SecondCell = new GridCoordinate(-3, 0);
        private static readonly MethodInfo Dispatch = typeof(BattlePlacementController).GetMethod(
            "DispatchPointer", BindingFlags.Instance | BindingFlags.NonPublic);
        private const BindingFlags InstanceMethods = BindingFlags.Instance | BindingFlags.NonPublic;
        private string _directory;
        private WaveCheckpointStore _store;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.GetFullPath(Path.Combine("TestResults", "Ui1Tests", Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(_directory);
            _store = new WaveCheckpointStore(_directory);
            MainMenuController.CheckpointStoreFactory = () => _store;
            BattleSessionContext.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            MainMenuController.CheckpointStoreFactory = null;
            BattleSessionContext.Clear();
            yield return SceneManager.LoadSceneAsync("Battle");
            Directory.Delete(_directory, true);
        }

        [UnityTest]
        public IEnumerator UiRework102_DecoratedControlsReceivePointerAndModalBlocksWorld()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var campaign = Find<Button>("Campaign Button");
            Assert.That(((Image)campaign.targetGraphic).sprite, Is.Not.Null, "Production actions have authored faces.");
            yield return TecnoBattleUiPlayModeTests.CaptureStatusBadges("control-main-menu");
            Click(campaign, .84f);
            yield return null;
            Click(CampaignMenuTestUi.View.StartButton);
            yield return null;
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            ConfirmStartingElement(battle);
            yield return null;
            Click(Find<Button>("Pause Button"), .76f);
            yield return null;
            Assert.That(battle.IsPaused, Is.True);
            var placement = battle.GetComponent<BattlePlacementController>();
            var cell = battle.GetCellCenter(FirstCell);
            var point = (Vector2)Camera.main.WorldToScreenPoint(new Vector3(cell.x, 0, cell.z));
            Assert.That(Hits(point), Does.Contain("Pause Overlay"));
            Send(placement, point, TouchPhase.Began);
            Send(placement, point, TouchPhase.Ended);
            Assert.That(placement.HasSelection, Is.False);
            Click(Find<Button>("Resume Button"), .83f);
            yield return null;
            Assert.That(battle.IsPaused, Is.False);
            Click(Find<Button>("Pause Button"));
            yield return null;
            Click(Find<Button>("Main Menu Button"));
            yield return null;
            yield return null;
            Click(Find<Button>("Continue Button"), .82f);
            yield return null;
            yield return null;
            Assert.That(Object.FindFirstObjectByType<BattleSceneController>().Simulation.State.Gold, Is.EqualTo(150));
        }

        [UnityTest]
        public IEnumerator UiRework2_WardenBadgesUseCurrentOwnerAndBlockWorldInputAtUnchangedHp()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            battle.enabled = false;
            var config = (BattleScenarioConfig)typeof(BattleSceneController).GetField("scenario", InstanceMethods).GetValue(battle);
            var run = new AbilityBossTrace.Run(config.CreateSessionSimulation(config.NewGameContentId), BossMissionScript.Load("gale"));
            WaveCheckpointEnvelope earned = null;
            run.stable = (r, stage) =>
            {
                if (stage == "preparation" && r.sim.State.WaveIndex == 7) earned = AbilityBossTrace.Envelope(r.sim, config.NewGameContentId);
            };
            run.Play();
            Assert.That(earned, Is.Not.Null);
            var saves = battle.GetComponent<BattleCheckpointController>();
            var hud = battle.GetComponent<BossHudController>();
            var inspector = battle.GetComponent<EnemyInspectorController>();
            var placement = battle.GetComponent<BattlePlacementController>();
            var ability = battle.GetComponent<AbilityController>();
            saves.RestoreCheckpoint(earned);
            yield return null;
            Assert.That(hud.BadgeOwner, Is.Null);
            var sim = battle.Simulation;
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            for (var i = 0; i < 330; i++) sim.Step();
            var boss = sim.State.Enemies.Single(e => e.Definition.Id.Value == BossHudController.BossId);
            typeof(BattleSceneController).GetMethod("LateUpdate", InstanceMethods).Invoke(battle, null);
            var bossView = battle.transform.Find("Страж Разрыва " + boss.Id.Value);
            Assert.That(bossView, Is.Not.Null);
            Assert.That(bossView.GetComponentsInChildren<Graphic>(true), Is.Empty);
            Assert.That(hud.BadgeOwner, Is.EqualTo(boss.Id));
            Assert.That(hud.VisibleBadgeCount, Is.Zero);
            var health = hud.Health;
            var gold = sim.State.Gold;

            var apply = typeof(EnemyState).GetMethod("ApplyStatus", InstanceMethods);
            apply.Invoke(boss, new object[] { new StatusEffectDefinition(StatusKind.Wet, 7, 1, 0), new TowerId(9), sim.State.Tick });
            apply.Invoke(boss, new object[] { new StatusEffectDefinition(StatusKind.Gust, 9, 2, 0), new TowerId(9), sim.State.Tick });
            hud.Refresh();
            var first = Find<Image>("Boss Badge 1");
            var second = Find<Image>("Boss Badge 2");
            Assert.That(first.sprite.name, Is.EqualTo("WetBadge"));
            Assert.That(second.sprite.name, Is.EqualTo("GustBadge"));
            Assert.That(hud.Health, Is.EqualTo(health));

            var inspect = Find<Button>("Inspect Warden");
            var point = ScreenPoint(inspect.GetComponent<RectTransform>());
            Assert.That(Hits(point).First(), Is.EqualTo(inspect.name));
            Click(inspect, .89f);
            Send(placement, point, TouchPhase.Began);
            Send(placement, point, TouchPhase.Ended);
            Assert.That(inspector.SelectedEnemyId, Is.EqualTo(boss.Id));
            Assert.That(inspector.Details, Does.Contain("Wet 7").And.Contain("Gust 9"));
            yield return null;
            Click(Find<Button>("Close Inspector Button"));
            Click(inspect);
            Assert.That(inspector.SelectedEnemyId, Is.EqualTo(boss.Id));
            inspector.Close();
            yield return null;
            Assert.That(ability.BeginPreview(), Is.True);
            hud.Refresh();
            Assert.That(inspect.interactable, Is.False);
            Click(inspect);
            Send(placement, point, TouchPhase.Began);
            Send(placement, point, TouchPhase.Ended);
            Assert.That(inspector.SelectedEnemyId, Is.Null);
            Assert.That(ability.HasTarget, Is.False);
            Assert.That(placement.HasSelection, Is.False);
            Assert.That(sim.State.Gold, Is.EqualTo(gold));

            var reaction = new ReactionEvent(sim.State.Tick, 1, ReactionKind.Storm, ReactionTriggerKind.StatusPair,
                new TowerId(9), boss.Id, sim.Path.GetPosition(boss.DistanceAlongPath), StatusKind.Wet, StatusKind.Gust, 2, 2);
            battle.Presentation.Consume(reaction, Array.Empty<DamageResolvedEvent>());
            hud.Refresh();
            Assert.That(first.sprite.name, Is.EqualTo("StormBadge"));
            Assert.That(second.enabled, Is.False);
            var timers = typeof(EnemyState).GetMethod("AdvanceStatusTimers", InstanceMethods);
            timers.Invoke(boss, null);
            battle.Presentation.Advance(ReactionPresentationState.CueSeconds);
            hud.Refresh();
            Assert.That(first.sprite.name, Is.EqualTo("GustBadge"));
            timers.Invoke(boss, null);
            hud.Refresh();
            Assert.That(hud.VisibleBadgeCount, Is.Zero);
            Assert.That(hud.Health, Is.EqualTo(health));

            saves.RestoreCheckpoint(earned);
            Assert.That(hud.BadgeOwner, Is.Null);
            Assert.That(hud.VisibleBadgeCount, Is.Zero);
            Assert.That(battle.Presentation.GetMemory(boss.Id), Is.Null);
            Assert.That(inspect.interactable, Is.False);
            sim = battle.Simulation;
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            for (var i = 0; i < 330; i++) sim.Step();
            hud.Refresh();
            Assert.That(hud.BadgeOwner, Is.EqualTo(boss.Id), "Rollback reuses the same spawn ID.");
            Assert.That(hud.VisibleBadgeCount, Is.Zero);

            boss = sim.State.Enemies.Single(e => e.Definition.Id.Value == BossHudController.BossId);
            foreach (var kind in new[] { StatusKind.Burn, StatusKind.Wet, StatusKind.Gust, StatusKind.Crack })
            {
                var leading = kind == StatusKind.Burn || kind == StatusKind.Wet;
                var effect = new StatusEffectDefinition(kind, 1, leading ? 1 : 120, kind == StatusKind.Burn ? 90 : 0);
                apply.Invoke(boss, new object[] { effect, new TowerId(9), sim.State.Tick });
            }
            hud.Refresh();
            Assert.That(hud.VisibleBadgeCount, Is.EqualTo(2));
            Assert.That(first.sprite.name, Is.EqualTo("BurnBadge"));
            Assert.That(second.sprite.name, Is.EqualTo("WetBadge"));
            yield return TecnoBattleUiPlayModeTests.CaptureStatusBadges("warden-burn-wet", battle);

            timers.Invoke(boss, null);
            hud.Refresh();
            Assert.That(first.sprite.name, Is.EqualTo("GustBadge"));
            Assert.That(second.sprite.name, Is.EqualTo("CrackBadge"));
            yield return TecnoBattleUiPlayModeTests.CaptureStatusBadges("warden-gust-crack", battle);

            foreach (var kind in new[] { ReactionKind.Steam, ReactionKind.Storm })
            {
                battle.Presentation.Reset();
                var steam = kind == ReactionKind.Steam;
                var cue = new ReactionEvent(sim.State.Tick, 1, kind, ReactionTriggerKind.Intrinsic,
                    new TowerId(9), boss.Id, sim.Path.GetPosition(boss.DistanceAlongPath),
                    steam ? StatusKind.Burn : StatusKind.Wet, steam ? StatusKind.Wet : StatusKind.Gust, 2, 2);
                battle.Presentation.Consume(cue, Array.Empty<DamageResolvedEvent>());
                hud.Refresh();
                Assert.That(hud.VisibleBadgeCount, Is.EqualTo(2));
                Assert.That(first.sprite.name, Is.EqualTo(kind + "Badge"));
                Assert.That(second.sprite.name, Is.EqualTo("GustBadge"));
                yield return TecnoBattleUiPlayModeTests.CaptureStatusBadges("warden-" + kind.ToString().ToLowerInvariant(), battle);
            }
        }

        [UnityTest]
        public IEnumerator Ui101_MenuCorruptRetryNewGameAndContinueUseOneSession()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            var retry = Find<Button>("Retry Load Button");
            Assert.That(menu.ContinueButton.interactable, Is.False);
            Assert.That(menu.StatusText.text, Is.EqualTo("No saved battle."));
            Canvas.ForceUpdateCanvases();
            var status = menu.StatusText;
            var strip = (RectTransform)status.transform.parent;
            Assert.That(strip.name, Is.EqualTo("Checkpoint strip"));
            Assert.That(retry.transform.parent, Is.EqualTo(strip));
            var normalBounds = LocalBoundsRelativeToCenter(strip, status.rectTransform);
            Assert.That(status.alignment, Is.EqualTo(TextAnchor.MiddleCenter));
            Assert.That(normalBounds.center.x, Is.EqualTo(0f).Within(0.05f));
            Assert.That(normalBounds.center.y, Is.EqualTo(0f).Within(0.05f));
            File.WriteAllText(_store.PrimaryPath, "{fixture-corrupt");
            menu.RefreshCheckpointStatus();
            Assert.That(menu.StatusText.text, Is.EqualTo("The save is damaged."));
            Assert.That(retry.gameObject.activeInHierarchy, Is.True);
            Assert.That(menu.ContinueButton.interactable, Is.False);
            yield return null;
            Canvas.ForceUpdateCanvases();
            var errorBounds = LocalBoundsRelativeToCenter(strip, status.rectTransform);
            var retryBounds = LocalBoundsRelativeToCenter(strip, (RectTransform)retry.transform);
            Assert.That(status.alignment, Is.EqualTo(TextAnchor.MiddleLeft));
            Assert.That(errorBounds.center.y, Is.EqualTo(0f).Within(0.05f));
            Assert.That(errorBounds.width, Is.LessThan(normalBounds.width));
            Assert.That(errorBounds.xMax, Is.LessThan(retryBounds.xMin));

            File.Delete(_store.PrimaryPath);
            Click(retry);
            Assert.That(menu.StatusText.text, Is.EqualTo("No saved battle."));
            Assert.That(retry.gameObject.activeInHierarchy, Is.False);
            Canvas.ForceUpdateCanvases();
            Assert.That(status.alignment, Is.EqualTo(TextAnchor.MiddleCenter));
            var recoveredBounds = LocalBoundsRelativeToCenter(strip, status.rectTransform);
            Assert.That(recoveredBounds.width, Is.EqualTo(normalBounds.width).Within(0.05f));
            Assert.That(recoveredBounds.center.x, Is.EqualTo(0f).Within(0.05f));
            Assert.That(recoveredBounds.center.y, Is.EqualTo(0f).Within(0.05f));
            menu.enabled = false;
            menu.enabled = true;
            CampaignMenuTestUi.Start();
            CampaignMenuTestUi.View.StartButton.onClick.Invoke();
            yield return null;
            yield return null;

            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            Assert.That(battle, Is.Not.Null);
            ConfirmStartingElement(battle);
            var bytes = File.ReadAllBytes(_store.PrimaryPath);
            Find<Button>("Pause Button").onClick.Invoke();
            yield return null;
            Assert.That(Find<Button>("Main Menu Button").gameObject.activeInHierarchy, Is.True);
            Find<Button>("Main Menu Button").onClick.Invoke();
            yield return null;
            yield return null;
            var reloadedMenu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(reloadedMenu.ContinueButton.interactable, Is.True);
            Assert.That(reloadedMenu.StatusText.text, Does.Contain("wave 1"));
            reloadedMenu.ContinueButton.onClick.Invoke();
            reloadedMenu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            var continued = Object.FindFirstObjectByType<BattleSceneController>();
            Assert.That(continued.Simulation.State.ElementProgression.UnlockedElements.Count, Is.EqualTo(1));
            Assert.That(continued.Simulation.State.Gold, Is.EqualTo(150));
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(bytes));
        }

        [UnityTest]
        public IEnumerator UiRework103_CardReopenDoesNotDuplicateActions()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            ConfirmStartingElement(battle);
            var sim = battle.Simulation;
            var rich = sim.ExportCheckpoint();
            rich.gold = 500;
            sim.RestoreCheckpoint(rich);
            var placement = battle.GetComponent<BattlePlacementController>();
            Assert.That(placement.TrySelectCell(FirstCell), Is.True);
            placement.SelectTowerType(new TowerDefinitionId("flame"));
            var tile = Find<Button>("Catalog flame");
            var face = tile.GetComponentInChildren<Text>().rectTransform;
            var initialFacePosition = face.anchoredPosition;
            var template = tile.transform.parent.Find("Catalog Button Template");
            var authoredFace = template.GetComponentInChildren<Text>(true).rectTransform;
            Assert.That(initialFacePosition, Is.EqualTo(authoredFace.anchoredPosition), "A catalog clone preserves its authored layout.");
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            tile.OnPointerDown(pointer);
            Assert.That(face.anchoredPosition, Is.EqualTo(initialFacePosition), "Press feedback preserves alignment with the icon.");
            tile.OnPointerUp(pointer);
            Assert.That(face.anchoredPosition, Is.EqualTo(initialFacePosition));
            yield return null;
            Click(Find<Button>("Cancel Button"));
            Assert.That(placement.TrySelectCell(FirstCell), Is.True);
            yield return null;
            Click(tile);
            var build = Find<Button>("Confirm Button");
            Click(build);
            build.onClick.Invoke();
            Assert.That(sim.State.Towers.Count, Is.EqualTo(1));
            Assert.That(sim.State.Gold, Is.EqualTo(500 - sim.State.Towers.Single().InvestedGold));
            Assert.That(placement.TrySelectCell(FirstCell), Is.True);
            placement.enabled = false;
            placement.enabled = true;
            yield return null;
            var tower = sim.State.Towers.Single();
            var upgradeCost = sim.TowerCatalog.Get(tower.Definition.Id).Levels[1].Price;
            var before = sim.State.Gold;
            Click(Find<Button>("Upgrade Button"));
            Find<Button>("Upgrade Button").onClick.Invoke();
            Assert.That(tower.Level, Is.EqualTo(2));
            Assert.That(sim.State.Gold, Is.EqualTo(before - upgradeCost));

            Click(Find<Button>("Sell Button"));
            Assert.That(placement.IsSellConfirmationVisible, Is.True);
            Assert.That(Find<Text>("Sell Confirmation Label").text, Does.Contain("Refund:"));
            Assert.That(placement.TrySelectCell(SecondCell), Is.False);
            yield return null;
            Click(Find<Button>("Cancel Sell Button"));
            Assert.That(sim.State.Towers.Count, Is.EqualTo(1));
            Click(Find<Button>("Sell Button"));
            var refund = tower.InvestedGold * 70 / 100;
            var confirm = Find<Button>("Confirm Sell Button");
            yield return null;
            Click(confirm);
            confirm.onClick.Invoke();
            Assert.That(sim.State.Towers, Is.Empty);
            Assert.That(sim.State.Gold, Is.EqualTo(before - upgradeCost + refund));
        }

        [UnityTest]
        public IEnumerator Art105_FreeCellMarksFollowPointerDrawerAndSessionLifecycle()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Open();
            yield return null;
            Click(CampaignMenuTestUi.View.StartButton);
            yield return null;
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            ConfirmStartingElement(battle);
            yield return null;
            var placement = battle.GetComponent<BattlePlacementController>();
            var overlay = Find<BuildCellOverlay>("Selection Highlight");
            var phase = Find<Text>("Battle Phase");
            var preview = Find<FlameModelBinding>("Tower Preview");

            void Tap(GridCoordinate cell)
            {
                var center = battle.Simulation.Grid.Map.GetCellCenter(cell);
                var screen = Camera.main.WorldToScreenPoint(new Vector3(center.X, 0, center.Y));
                Assert.That(Hits(screen), Is.Empty, $"world touch for {cell}");
                Send(placement, screen, TouchPhase.Began);
                Send(placement, screen, TouchPhase.Ended);
            }

            void AssertFirstBuildMark()
            {
                var cell = battle.Simulation.Grid.Map.GetCellCenter(new GridCoordinate(-1, -1));
                Assert.That(overlay.isActiveAndEnabled, Is.True);
                Assert.That(overlay.AvailableMarkCount, Is.EqualTo(80), "У рекомендации отдельные уголки.");
                Assert.That(overlay.transform.position, Is.EqualTo(new Vector3(cell.X, BuildCellOverlay.MarkY, cell.Y)));
            }

            Assert.That(phase.text, Is.EqualTo("Tap a free cell"));
            AssertFirstBuildMark();
            Tap(FirstCell);
            yield return null;
            Assert.That(phase.text, Is.EqualTo("Prepare"));
            Assert.That(overlay.AvailableMarkCount, Is.GreaterThan(0));
            Click(Find<Button>("Catalog tide"));
            Assert.That(preview.gameObject.activeSelf, Is.False);
            Assert.That(overlay.AvailableMarkCount, Is.GreaterThan(0), "locked school leaves the selected footprint");
            yield return null;
            Tap(SecondCell);
            Assert.That(placement.SelectedCell, Is.EqualTo(SecondCell));
            Assert.That(preview.gameObject.activeSelf, Is.False);
            yield return null;
            Click(Find<Button>("Catalog flame"));
            Assert.That(preview.gameObject.activeSelf, Is.True);
            Assert.That(preview.Model.position.y, Is.EqualTo(BuildCellOverlay.IslandSurfaceY).Within(.0001f));

            var cancel = Find<Button>("Cancel Button");
            var cancelPosition = ScreenPoint((RectTransform)cancel.transform);
            Send(placement, cancelPosition, TouchPhase.Began);
            Click(cancel);
            Send(placement, cancelPosition, TouchPhase.Ended);
            Assert.That(placement.HasSelection, Is.False);
            Assert.That(overlay.isActiveAndEnabled, Is.False);
            Assert.That(preview.gameObject.activeSelf, Is.False);
            Assert.That(battle.Simulation.State.Towers, Is.Empty);
            yield return null;
            AssertFirstBuildMark();

            Tap(FirstCell);
            yield return null;
            Click(Find<Button>("Catalog flame"));
            var pause = battle.GetComponent<BattlePauseController>();
            pause.OnApplicationPause(true);
            Assert.That(overlay.isActiveAndEnabled, Is.False);
            Assert.That(preview.gameObject.activeSelf, Is.False);
            pause.OnApplicationPause(false);
            pause.OnApplicationFocus(true);
            yield return null;
            Click(Find<Button>("Resume Button"));
            yield return null;
            Tap(FirstCell);
            yield return null;
            Click(Find<Button>("Catalog flame"));
            Click(Find<Button>("Confirm Button"));
            Assert.That(battle.Simulation.State.Towers.Count, Is.EqualTo(1));
            Assert.That(overlay.isActiveAndEnabled, Is.False);
            yield return null;

            Tap(FirstCell);
            Assert.That(placement.SelectedTowerId.HasValue, Is.True);
            Assert.That(overlay.AvailableMarkCount, Is.Zero);
            yield return null;
            Click(Find<Button>("Close Tower Button"));
            Click(Find<Button>("Start Wave Button"));
            yield return null;
            Assert.That(phase.text, Is.EqualTo("In battle"));
            Tap(SecondCell);
            Assert.That(overlay.isActiveAndEnabled, Is.False);
            Click(Find<Button>("Pause Button"));
            yield return null;
            Click(Find<Button>("Main Menu Button"));
            yield return null;
            yield return null;
            Assert.That(overlay == null, Is.True, "the old overlay and its meshes belonged to the unloaded scene");
            Click(Find<Button>("Continue Button"));
            yield return null;
            yield return null;
            battle = Object.FindFirstObjectByType<BattleSceneController>();
            Assert.That(battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(battle.Simulation.State.Towers.Count, Is.EqualTo(1));
            Assert.That(Find<BuildCellOverlay>("Selection Highlight").AvailableMarkCount, Is.EqualTo(80));
            Assert.That(Find<Text>("Battle Phase").text, Is.EqualTo("Tap a free cell"));
        }

        [UnityTest]
        public IEnumerator UiRework107_CatalogLeavesSelectedCentralBuildCellVisible()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            ConfirmStartingElement(battle);
            var placement = battle.GetComponent<BattlePlacementController>();
            var coordinate = new GridCoordinate(3, 3);
            Assert.That(placement.TrySelectCell(coordinate), Is.True);
            yield return null;

            Canvas.ForceUpdateCanvases();
            var point = (Vector2)Camera.main.WorldToScreenPoint(battle.GetCellCenter(coordinate));
            var drawer = Find<RectTransform>("Placement Panel");
            var hover = RectTransformUtility.RectangleContainsScreenPoint(drawer, point);
            Assert.That(hover, Is.False, $"The build drawer covers selected cell {coordinate} at {point}.");
            Click(Find<Button>("Catalog flame"));
            Assert.That(Find<Button>("Confirm Button").interactable, Is.True);
            Click(Find<Button>("Cancel Button"));
            Assert.That(placement.TrySelectCell(FirstCell), Is.True);
            yield return null;
            Assert.That(Find<RectTransform>("Tower Catalog").GetComponent<GridLayoutGroup>().constraintCount, Is.EqualTo(6));
        }

        [UnityTest]
        public IEnumerator UiRework104_LockedSchoolAndPricesRefreshInDecoratedCatalog()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            ConfirmStartingElement(battle);
            var placement = battle.GetComponent<BattlePlacementController>();
            var simulation = battle.Simulation;
            var poor = simulation.ExportCheckpoint();
            poor.gold = 10;
            simulation.RestoreCheckpoint(poor);
            Assert.That(placement.TrySelectCell(FirstCell), Is.True);

            var tide = Find<Button>("Catalog tide");
            var glyph = tide.GetComponentInChildren<VeilwardUiGlyph>();
            var lockBadge = tide.transform.Find("Lock Badge").GetComponent<VeilwardUiGlyph>();
            Assert.That(glyph.Glyph, Is.EqualTo(VeilwardGlyph.Tide));
            Assert.That(lockBadge.Glyph, Is.EqualTo(VeilwardGlyph.Lock));
            Assert.That(lockBadge.gameObject.activeSelf, Is.True);
            yield return null;
            Click(tide);
            Assert.That(tide.GetComponent<Outline>().enabled, Is.True);
            Assert.That(placement.BuildStatsText.text, Does.Contain("Price: 60 gold")
                .And.Contain("Damage ").And.Contain("Missing: TIDE"));
            var build = Find<Button>("Confirm Button");
            Assert.That(build.interactable, Is.False);
            Click(build);
            Assert.That(simulation.State.Towers, Is.Empty);

            poor.phase = BattlePhase.WaveComplete;
            poor.waveIndex = 2;
            poor.elementProgression.choicesEarned = 1;
            poor.elementProgression.pendingChoiceId = "after-wave-3";
            simulation.RestoreCheckpoint(poor);
            yield return null;
            yield return null;
            Click(Find<Button>("tide"));
            Click(Find<Button>("Confirm Element Button"));
            yield return null;
            Click(Find<Button>("Next Wave Button"));
            Assert.That(placement.TrySelectCell(FirstCell), Is.True);
            yield return null;
            Click(tide);
            Assert.That(tide.GetComponentInChildren<VeilwardUiGlyph>(), Is.SameAs(glyph));
            Assert.That(glyph.Glyph, Is.EqualTo(VeilwardGlyph.Tide));
            Assert.That(lockBadge.gameObject.activeSelf, Is.False);
            Assert.That(placement.BuildStatsText.text, Does.Contain("Price: 60 gold")
                .And.Contain("Damage ").And.Contain("Not enough gold"));
            Assert.That(build.interactable, Is.False);
            Click(build);
            Assert.That(simulation.State.Towers, Is.Empty);
            Assert.That(simulation.State.Gold, Is.EqualTo(10));
            Assert.That(Find<FlameModelBinding>("Tower Preview").gameObject.activeSelf, Is.True);
            Assert.That(Find<BuildCellOverlay>("Selection Highlight").AvailableMarkCount, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator UiRework105_SaveRetryRemainsReachableAcrossModals()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Open();
            yield return null;
            Click(CampaignMenuTestUi.View.StartButton);
            yield return null;
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var checkpoint = battle.GetComponent<BattleCheckpointController>();
            var retry = Find<Button>("Retry Save Button");
            var original = File.ReadAllBytes(_store.PrimaryPath);
            Directory.CreateDirectory(_store.TempPath);
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Checkpoint save failed:.*"));
            Assert.That(checkpoint.SaveCurrentState(), Is.False);
            yield return null;
            Assert.That(Find<RectTransform>("Element Choice Overlay").gameObject.activeInHierarchy, Is.True);
            Assert.That(retry.gameObject.activeInHierarchy && retry.interactable, Is.True);
            Directory.Delete(_store.TempPath);
            Click(retry);
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(original));
            Assert.That(battle.Simulation.State.ElementProgression.PendingChoiceId, Is.EqualTo("start-resonance"));
            yield return null;

            Click(Find<Button>("flame"));
            Directory.CreateDirectory(_store.TempPath);
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Checkpoint save failed:.*"));
            Click(Find<Button>("Confirm Element Button"));
            yield return null;
            Assert.That(checkpoint.LastSaveSucceeded, Is.False);
            Assert.That(battle.Simulation.State.ElementProgression.UnlockedElements.Count, Is.EqualTo(1));
            Assert.That(retry.gameObject.activeInHierarchy && retry.interactable, Is.True);
            var warning = Find<RectTransform>("Save Warning");
            var openingFox = Find<RectTransform>("Opening Fox Panel");
            Assert.That(openingFox.gameObject.activeInHierarchy, Is.True);
            Assert.That(LocalBoundsRelativeToCenter(warning, openingFox).yMin, Is.GreaterThan(warning.rect.height / 2f),
                "The failed-save warning must sit below the opening instruction and its dismiss target.");
            Directory.Delete(_store.TempPath);
            var placement = battle.GetComponent<BattlePlacementController>();
            Assert.That(placement.TrySelectCell(new GridCoordinate(3, 1)), Is.True);
            yield return null;
            var drawer = Find<RectTransform>("Placement Panel");
            Assert.That(drawer.anchorMin.x, Is.EqualTo(.5f));
            Assert.That(Find<RectTransform>("Tower Catalog").GetComponent<GridLayoutGroup>().constraintCount, Is.EqualTo(6));
            Assert.That(retry.gameObject.activeInHierarchy && !retry.interactable, Is.True);
            Assert.That(warning.anchorMin.y, Is.EqualTo(1 - drawer.anchorMin.y),
                "The warning must stay on the opposite edge from the catalog.");
            foreach (var school in new[] { "flame", "tide", "gale" })
                Click(Find<Button>("Catalog " + school));
            Click(retry);
            Assert.That(checkpoint.LastSaveSucceeded, Is.False);
            Click(Find<Button>("Cancel Button"));
            yield return null;
            Assert.That(retry.interactable, Is.True);
            Click(retry);
            yield return null;
            Assert.That(checkpoint.LastSaveSucceeded, Is.True);
            Assert.That(retry.gameObject.activeInHierarchy, Is.False);
            Assert.That(battle.Simulation.State.ElementProgression.UnlockedElements.Count, Is.EqualTo(1));
            Assert.That(battle.Simulation.State.Gold, Is.EqualTo(150));
        }

        [UnityTest]
        public IEnumerator Ui104_HudPressThenDragAndReleaseOverWorldDoesNotSelect()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            ConfirmStartingElement(battle);
            yield return null;
            var placement = battle.GetComponent<BattlePlacementController>();
            Canvas.ForceUpdateCanvases();
            var hud = ScreenPoint(Find<RectTransform>("Stats Panel"));
            var cell = battle.GetCellCenter(FirstCell);
            var world = (Vector2)Camera.main.WorldToScreenPoint(new Vector3(cell.x, 0, cell.z));
            Assert.That(Hits(hud), Does.Contain("Stats Panel"));
            Assert.That(Hits(world), Is.Empty);
            Send(placement, hud, TouchPhase.Began);
            Send(placement, world, TouchPhase.Moved);
            Send(placement, world, TouchPhase.Ended);
            Assert.That(placement.HasSelection, Is.False);
            Send(placement, world, TouchPhase.Began);
            Send(placement, world, TouchPhase.Ended);
            Assert.That(placement.SelectedCell, Is.EqualTo(FirstCell));
            Assert.That(placement.HasSelection, Is.True);
            Assert.That(battle.Simulation.State.Towers, Is.Empty);
            Assert.That(battle.Simulation.State.Gold, Is.EqualTo(150));
        }

        [UnityTest]
        public IEnumerator Ui103_DefeatUsesActualTotalsAndBlocksField()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            ConfirmStartingElement(battle);
            var sim = battle.Simulation;
            for (var wave = 0; wave < sim.State.WaveCount && sim.State.Phase != BattlePhase.Defeat; wave++)
            {
                Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                for (var tick = 0; tick < 10000 && sim.State.Phase == BattlePhase.Combat; tick++) sim.Step();
                if (sim.State.Phase == BattlePhase.Defeat) break;
                var choice = battle.GetComponent<ElementChoiceController>();
                if (choice.SelectOption("tide")) Assert.That(choice.ConfirmChoice().Success, Is.True);
                Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
            yield return null;
            Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.Defeat));
            Assert.That(Find<Text>("Result Title").text, Is.EqualTo("Defeat"));
            Assert.That(Find<Text>("Result Details").text, Does.Contain($"Wave {sim.State.WaveIndex + 1} of {sim.State.WaveCount}")
                .And.Contain($"{sim.State.Kills} defeated").And.Contain($"Heart 0   ·   {sim.State.Gold} gold"));
            Assert.That(Find<RectTransform>("Battle Result Overlay").gameObject.activeInHierarchy, Is.True);
            Canvas.ForceUpdateCanvases();
            Assert.That(Hits(new Vector2(Screen.width - 4, 4)).First(), Is.EqualTo("Battle Result Overlay"));
        }

        [UnityTest]
        public IEnumerator Ui103_TerminalWriteFailureCanRetryWithPreviouslySelectedTower()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Start();
            yield return null;
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            ConfirmStartingElement(battle);
            var sim = battle.Simulation;
            var fixture = sim.ExportCheckpoint();
            fixture.baseHealth = 1;
            sim.RestoreCheckpoint(fixture);
            var placement = battle.GetComponent<BattlePlacementController>();
            Assert.That(placement.TrySelectCell(FirstCell), Is.True);
            placement.SelectTowerType(new TowerDefinitionId("flame"));
            Find<Button>("Confirm Button").onClick.Invoke();
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            Assert.That(placement.TrySelectCell(FirstCell), Is.True);
            var durable = File.ReadAllBytes(_store.PrimaryPath);
            Directory.CreateDirectory(_store.TempPath);
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(".+"));
            for (var tick = 0; tick < 10000 && sim.State.Phase == BattlePhase.Combat; tick++) sim.Step();
            yield return null;
            yield return null;
            Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.Defeat));
            Assert.That(placement.SelectedTowerId, Is.Null);
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(durable));
            var retry = Find<Button>("Retry Save Button");
            Assert.That(retry.gameObject.activeInHierarchy && retry.interactable, Is.True);
            var checkpoint = WaveCheckpointJson.Serialize(new WaveCheckpointEnvelope
            {
                schemaVersion = WaveCheckpointStore.CurrentSchemaVersion,
                scenarioContentId = WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId,
                state = sim.ExportCheckpoint()
            });
            Directory.Delete(_store.TempPath);
            Click(retry);
            var written = WaveCheckpointJson.Deserialize(File.ReadAllText(_store.PrimaryPath));
            Assert.That(WaveCheckpointJson.Serialize(written), Is.EqualTo(checkpoint));
            Assert.That(battle.GetComponent<BattleCheckpointController>().LastSaveSucceeded, Is.True);
        }

        [UnityTest]
        public IEnumerator Issue134_MainMenuContinueAndNewGameAlignIconsAndLabelsInEnglishAndRussian()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            // Create a valid Wave 1 Preparation save via the real New Game flow and return to MainMenu.
            Click(Find<Button>("Campaign Button"), 0.15f);
            yield return null;
            Click(CampaignMenuTestUi.View.StartButton);
            yield return null;
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            ConfirmStartingElement(battle);
            yield return null;
            Click(Find<Button>("Pause Button"));
            yield return null;
            Click(Find<Button>("Main Menu Button"));
            yield return null;
            yield return null;

            Canvas.ForceUpdateCanvases();
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.ContinueButton.interactable, Is.True, "Continue must be enabled when a valid save exists.");

            var continueBtn = (RectTransform)menu.ContinueButton.transform;
            var newGameBtn = (RectTransform)CampaignMenuTestUi.View.CampaignButton.transform;
            Assert.That(continueBtn.rect.width, Is.EqualTo(newGameBtn.rect.width).Within(0.01f));
            Assert.That(continueBtn.rect.height, Is.EqualTo(newGameBtn.rect.height).Within(0.01f));

            var continueSlot = continueBtn.Find("Icon Slot") as RectTransform;
            var newGameSlot = newGameBtn.Find("Icon Slot") as RectTransform;
            Assert.That(continueSlot, Is.Not.Null, "Continue Button requires Icon Slot.");
            Assert.That(newGameSlot, Is.Not.Null, "Campaign Button requires Icon Slot.");

            var continueSlotRel = LocalBoundsRelativeToCenter(continueBtn, continueSlot);
            var newGameSlotRel = LocalBoundsRelativeToCenter(newGameBtn, newGameSlot);
            Assert.That(continueSlotRel.xMin, Is.EqualTo(newGameSlotRel.xMin).Within(0.05f));
            Assert.That(continueSlotRel.xMax, Is.EqualTo(newGameSlotRel.xMax).Within(0.05f));
            Assert.That(continueSlotRel.yMin, Is.EqualTo(newGameSlotRel.yMin).Within(0.05f));
            Assert.That(continueSlotRel.yMax, Is.EqualTo(newGameSlotRel.yMax).Within(0.05f));
            Assert.That(continueSlotRel.center.y, Is.EqualTo(0f).Within(0.05f));

            var continueLabel = continueBtn.Find("Label")?.GetComponent<Text>();
            var newGameLabel = newGameBtn.Find("Label")?.GetComponent<Text>();
            Assert.That(continueLabel, Is.Not.Null);
            Assert.That(newGameLabel, Is.Not.Null);
            Assert.That(continueLabel.text, Is.EqualTo("Continue"));
            Assert.That(newGameLabel.text, Is.EqualTo("Campaign"));
            var continueLabelRel = LocalBoundsRelativeToCenter(continueBtn, continueLabel.rectTransform);
            var newGameLabelRel = LocalBoundsRelativeToCenter(newGameBtn, newGameLabel.rectTransform);
            Assert.That(continueLabelRel.xMin, Is.EqualTo(newGameLabelRel.xMin).Within(0.05f));
            Assert.That(continueLabelRel.xMax, Is.EqualTo(newGameLabelRel.xMax).Within(0.05f));
            Assert.That(continueLabelRel.yMin, Is.EqualTo(newGameLabelRel.yMin).Within(0.05f));
            Assert.That(continueLabelRel.yMax, Is.EqualTo(newGameLabelRel.yMax).Within(0.05f));
            Assert.That(continueLabelRel.center.x, Is.EqualTo(0f).Within(0.05f));
            Assert.That(continueLabelRel.center.y, Is.EqualTo(0f).Within(0.05f));
            Assert.That(continueLabelRel.xMin, Is.GreaterThanOrEqualTo(continueSlotRel.xMax));
            Assert.That(continueLabel.alignment, Is.EqualTo(TextAnchor.MiddleCenter));
            Assert.That(newGameLabel.alignment, Is.EqualTo(TextAnchor.MiddleCenter));
            Assert.That(continueLabel.fontSize, Is.EqualTo(newGameLabel.fontSize));

            // Check both English and Russian labels fit cleanly on one line without overlapping Icon Slot.
            var sampleLabels = new[]
            {
                ("Continue", "Campaign"),
                ("Продолжить", "Кампания"),
            };
            var generator = new TextGenerator();
            foreach (var (contText, newText) in sampleLabels)
            {
                continueLabel.text = contText;
                newGameLabel.text = newText;
                Canvas.ForceUpdateCanvases();
                foreach (var label in new[] { continueLabel, newGameLabel })
                {
                    var settings = label.GetGenerationSettings(label.rectTransform.rect.size);
                    var scaleFactor = settings.scaleFactor > 0f ? settings.scaleFactor : 1f;
                    var prefW = generator.GetPreferredWidth(label.text, settings) / scaleFactor;
                    var prefH = generator.GetPreferredHeight(label.text, settings) / scaleFactor;
                    Assert.That(prefW, Is.LessThanOrEqualTo(label.rectTransform.rect.width - 4f),
                        $"'{label.text}' must fit within shared label width.");
                    Assert.That(prefH, Is.LessThanOrEqualTo(label.rectTransform.rect.height));
                    Assert.That(generator.Populate(label.text, settings), Is.True);
                    Assert.That(generator.lineCount, Is.EqualTo(1), $"'{label.text}' must stay single-line.");
                }
            }

            continueLabel.text = "Continue";
            newGameLabel.text = "Campaign";
            Canvas.ForceUpdateCanvases();

            // Verify clicking over the left icon slot still activates Continue Button cleanly.
            Click(menu.ContinueButton, 0.15f);
            yield return null;
            yield return null;
            var resumed = Object.FindFirstObjectByType<BattleSceneController>();
            Assert.That(resumed, Is.Not.Null);
            Assert.That(resumed.Simulation.State.ElementProgression.UnlockedElements.Count, Is.EqualTo(1));
            Assert.That(resumed.Simulation.State.Gold, Is.EqualTo(150));
        }

        private static Rect LocalBoundsRelativeToCenter(RectTransform button, RectTransform child)
        {
            var corners = new Vector3[4];
            child.GetWorldCorners(corners);
            var min = (Vector2)button.InverseTransformPoint(corners[0]);
            var max = (Vector2)button.InverseTransformPoint(corners[2]);
            var center = button.rect.center;
            return Rect.MinMaxRect(min.x - center.x, min.y - center.y, max.x - center.x, max.y - center.y);
        }

        private static void ConfirmStartingElement(BattleSceneController battle)
        {
            var choice = battle.GetComponent<ElementChoiceController>();
            Assert.That(choice.SelectOption("flame"), Is.True);
            var unlock = Find<Button>("Confirm Element Button");
            unlock.onClick.Invoke();
            unlock.onClick.Invoke();
            Assert.That(battle.Simulation.State.ElementProgression.UnlockedElements.Count, Is.EqualTo(1));
        }

        private static T Find<T>(string name) where T : Component =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(view => view.name == name);

        private static Vector2 ScreenPoint(RectTransform view) =>
            RectTransformUtility.WorldToScreenPoint(null, view.TransformPoint(view.rect.center));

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
            Assert.That(hits, Is.Not.Empty, $"{button.name} at {pointer.position} on {Screen.width}×{Screen.height}, " +
                $"active={button.gameObject.activeInHierarchy}, depth={button.targetGraphic.depth}");
            Assert.That(hits[0].gameObject, Is.EqualTo(button.gameObject), button.name);
            pointer.pointerCurrentRaycast = hits[0];
            ExecuteEvents.Execute(hits[0].gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(hits[0].gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        private static string[] Hits(Vector2 point)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            return hits.Select(hit => hit.gameObject.name).ToArray();
        }

        private static void Send(BattlePlacementController placement, Vector2 position, TouchPhase phase) =>
            Dispatch.Invoke(placement, new object[] { position, 876, phase });
    }
}
