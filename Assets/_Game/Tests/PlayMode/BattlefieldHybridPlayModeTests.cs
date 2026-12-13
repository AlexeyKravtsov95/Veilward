using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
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
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Veilward.Tests.PlayMode
{
    public sealed class BattlefieldHybridPlayModeTests : HistoricalCampaignFixture
    {
        private static readonly MethodInfo DispatchPointerMethod = typeof(BattlePlacementController).GetMethod(
            "DispatchPointer", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo ApplySafeAreaMethod = typeof(BattleHudSafeArea).GetMethod(
            "ApplySafeArea", BindingFlags.Instance | BindingFlags.NonPublic);

        private string _saveDir;
        private WaveCheckpointStore _store;

        [SetUp]
        public void SetUp()
        {
            _saveDir = Path.GetFullPath(Path.Combine("TestResults", "Ar2bTests", Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(_saveDir);
            _store = new WaveCheckpointStore(_saveDir);
            MainMenuController.CheckpointStoreFactory = () => _store;
            BattleSessionContext.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            MainMenuController.CheckpointStoreFactory = null;
            BattleSessionContext.Clear();
            yield return SceneManager.LoadSceneAsync("Battle");
            if (Directory.Exists(_saveDir)) Directory.Delete(_saveDir, true);
        }

        [UnityTest]
        public IEnumerator Ar2b02_HeartNeighborsAndBottomRowWithGestureInset_BothDrawerPositionsWork()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            Assert.That(battle.ChooseElement(new ChooseElementCommand("start-resonance", "flame")).Success, Is.True);
            yield return null;

            var placement = battle.GetComponent<BattlePlacementController>();
            var camera = Camera.main;
            var map = battle.Simulation.Grid.Map;

            void TapCell(GridCoordinate cell)
            {
                var p = map.GetCellCenter(cell);
                var screen = (Vector2)camera.WorldToScreenPoint(new Vector3(p.X, 0f, p.Y));
                DispatchPointerMethod.Invoke(placement, new object[] { screen, 901, TouchPhase.Began });
                DispatchPointerMethod.Invoke(placement, new object[] { screen, 901, TouchPhase.Ended });
            }

            // 1. Все 4 соседние строительные клетки вокруг Сердца Печати (5,2) + клетка (-6,-2) за входными ториями выбираются.
            var heartNeighbors = new[]
            {
                new GridCoordinate(4, 3), new GridCoordinate(5, 3),
                new GridCoordinate(4, 1), new GridCoordinate(5, 1)
            };
            foreach (var cell in heartNeighbors)
            {
                placement.CancelSelection();
                yield return null;
                yield return null;
                TapCell(cell);
                yield return null;
                Assert.That(placement.HasSelection, Is.True, "Heart neighbor must be selectable: " + cell);
                Assert.That(placement.SelectedCell, Is.EqualTo(cell));
                Assert.That(placement.ShowsBuildDrawer, Is.True);
                Assert.That(placement.BuildDrawerAtTop, Is.False, "Upper cell around Heart should dock drawer at bottom: " + cell);
            }

            // Клетка (-6,-2) на чистом грунте острова за ториями полностью доступна для выбора и строительства.
            var westApproachCell = new GridCoordinate(-6, -2);
            placement.CancelSelection();
            yield return null;
            yield return null;
            TapCell(westApproachCell);
            yield return null;
            Assert.That(placement.HasSelection, Is.True, "Cell (-6,-2) behind Torii must be selectable.");
            Assert.That(placement.SelectedCell, Is.EqualTo(westApproachCell));
            placement.SelectTowerType(new TowerDefinitionId("flame"));
            placement.ConfirmSelection();
            yield return null;
            Assert.That(battle.Simulation.State.Towers.Any(t => t.Coordinate == westApproachCell), Is.True,
                "Cell (-6,-2) behind Torii must allow building a tower cleanly.");

            // 2. Предтерминальная клетка (4,2) и терминальная (5,2) отклоняются.
            foreach (var blocked in new[] { new GridCoordinate(4, 2), new GridCoordinate(5, 2) })
            {
                placement.CancelSelection();
                yield return null;
                yield return null;
                TapCell(blocked);
                Assert.That(placement.HasSelection, Is.False, "Path cell must be rejected: " + blocked);
            }

            // 3. Нижний ряд z = -4 при gesture inset (имитация 1600x720 с нижним отступом 48 px):
            // все 12 клеток нижнего ряда выбираются, а панель строительства уходит вверх (BuildDrawerAtTop == true) без перекрытия выбранной клетки.
            var safeArea = Object.FindFirstObjectByType<BattleHudSafeArea>();
            var w = (float)Screen.width;
            var h = (float)Screen.height;
            var leftInset = w * (80f / 1600f);
            var bottomInset = h * (48f / 720f);
            ApplySafeAreaMethod.Invoke(safeArea, new object[]
            {
                new Rect(leftInset, bottomInset, w - leftInset, h - bottomInset),
                new Vector2(w, h),
                1f
            });
            yield return null;

            var drawer = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Single(r => r.name == "Placement Panel");
            var topDockedCount = 0;
            for (var x = -6; x <= 5; x++)
            {
                var cell = new GridCoordinate(x, -4);
                placement.CancelSelection();
                yield return null;
                yield return null;
                TapCell(cell);
                yield return null;
                Assert.That(placement.HasSelection, Is.True, "Bottom row cell with gesture inset must be selectable: " + cell);
                Assert.That(placement.SelectedCell, Is.EqualTo(cell));
                if (placement.BuildDrawerAtTop) topDockedCount++;
                Canvas.ForceUpdateCanvases();
                var screenPos = (Vector2)camera.WorldToScreenPoint(battle.GetCellCenter(cell));
                Assert.That(RectTransformUtility.RectangleContainsScreenPoint(drawer, screenPos), Is.False,
                    "Build drawer must never cover the selected bottom-row cell: " + cell);
            }
            Assert.That(topDockedCount, Is.GreaterThan(0), "Bottom-row taps with gesture inset must exercise top-docked build drawer.");
        }

        [UnityTest]
        public IEnumerator Ar2b04_SealHeart_LeakPulseTriggersOnBaseHealthLoss_FreezesOnPause_AndResetsOnContinueAndNewGame()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Start();
            yield return null;
            yield return null;

            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            Assert.That(battle.ChooseElement(new ChooseElementCommand("start-resonance", "flame")).Success, Is.True);
            var heart = battle.SealHeart;
            Assert.That(heart, Is.Not.Null);
            Assert.That(heart.IsLeakPulseActive, Is.False);
            Assert.That(heart.LeakPulseCount, Is.Zero);
            Assert.That(heart.GetComponentsInChildren<LineRenderer>(true), Is.Empty);

            // Спокойное idle-свечение продвигается в Preparation.
            var idle0 = heart.IdleTime;
            yield return new WaitForSeconds(0.12f);
            Assert.That(heart.IdleTime, Is.Not.EqualTo(idle0));

            // Запускаем волну без башен и ускоряем тики симуляции до реального прорыва первого Shade на (5,2).
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            var initialHp = battle.Simulation.State.BaseHealth;
            var processMethod = typeof(BattleSceneController).GetMethod("ProcessAttackEvents", BindingFlags.Instance | BindingFlags.NonPublic);
            for (var step = 0; step < 600 && battle.Simulation.State.BaseHealth == initialHp; step++)
            {
                battle.Simulation.Step();
                processMethod.Invoke(battle, null);
            }
            Assert.That(battle.Simulation.State.BaseHealth, Is.LessThan(initialHp), "Real Shade leak must decrease BaseHealth.");
            Assert.That(heart.IsLeakPulseActive, Is.True, "BaseHealth loss must trigger SealHeart leak pulse.");
            Assert.That(heart.LeakPulseCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(heart.GetComponentsInChildren<LineRenderer>(true), Is.Empty);

            // Pause замораживает импульс и idle без продвижения.
            var pause = battle.GetComponent<BattlePauseController>();
            pause.Pause();
            var pausedIdle = heart.IdleTime;
            var pausedLeak = heart.LeakPulseRemaining;
            yield return new WaitForSeconds(0.15f);
            Assert.That(heart.IdleTime, Is.EqualTo(pausedIdle), "Pause must freeze SealHeart idle clock.");
            Assert.That(heart.LeakPulseRemaining, Is.EqualTo(pausedLeak), "Pause must freeze SealHeart leak pulse.");

            // Resume продолжает без catch-up прыжка.
            pause.Resume();
            yield return null;
            Assert.That(heart.LeakPulseRemaining, Is.EqualTo(pausedLeak).Within(0.05f), "First resumed frame must not catch up.");

            // Continue через MainMenu чисто сбрасывает эффект Сердца.
            pause.Pause();
            yield return null;
            battle.ReturnToMenu();
            yield return null;
            yield return null;
            GameObject.Find("Continue Button").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;
            battle = Object.FindFirstObjectByType<BattleSceneController>();
            Assert.That(battle.SealHeart, Is.Not.Null);
            Assert.That(battle.SealHeart.IsLeakPulseActive, Is.False, "Continue must reset SealHeart leak pulse.");
            Assert.That(battle.SealHeart.LeakPulseCount, Is.Zero);

            // New Game через MainMenu также чисто стартует в спокойном состоянии.
            battle.ReturnToMenu();
            yield return null;
            yield return null;
            CampaignMenuTestUi.Start();
            yield return null;
            yield return null;
            battle = Object.FindFirstObjectByType<BattleSceneController>();
            Assert.That(battle.SealHeart, Is.Not.Null);
            Assert.That(battle.SealHeart.IsLeakPulseActive, Is.False, "New Game must reset SealHeart leak pulse.");
            Assert.That(battle.SealHeart.LeakPulseCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator Ar2b03_AllSixTowerFamiliesShadeAndWarden_PreserveMuzzlesProjectilesAndOcclusionInNewCamera()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var scenarioField = typeof(BattleSceneController).GetField("scenario", BindingFlags.Instance | BindingFlags.NonPublic);
            var simField = typeof(BattleSceneController).GetField("_simulation", BindingFlags.Instance | BindingFlags.NonPublic);
            var config = (BattleScenarioConfig)scenarioField.GetValue(battle);
            var sim = config.CreateSimulation(battle.Simulation.ReactionCatalog);
            simField.SetValue(battle, sim);
            var checkpoint = battle.GetComponent<BattleCheckpointController>();
            var storeField = typeof(BattleCheckpointController).GetField("_store", BindingFlags.Instance | BindingFlags.NonPublic);
            checkpoint.Configure((WaveCheckpointStore)storeField.GetValue(checkpoint), sim, config.ScenarioContentId, config.CreateSimulationForCheckpoint);
            var cp = sim.ExportCheckpoint();
            cp.gold = 5000;
            cp.waveIndex = 7;
            cp.phase = BattlePhase.Preparation;
            sim.RestoreCheckpoint(cp);
            battle.ResetPresentation();
            battle.GetComponent<ElementChoiceController>().Refresh();
            yield return null;

            // Размещаем все 6 семейств башен вдоль маршрута (включая передние L3 перед дорогой) и улучшаем до L3.
            var placements = new (string id, GridCoordinate cell)[]
            {
                ("flame", new GridCoordinate(0, -3)),
                ("tide", new GridCoordinate(1, -1)),
                ("gale", new GridCoordinate(-1, 1)),
                ("stone", new GridCoordinate(1, 1)),
                ("steam", new GridCoordinate(2, 3)),
                ("storm", new GridCoordinate(3, 1)),
            };
            foreach (var (id, cell) in placements)
            {
                var placed = battle.PlaceTower(new TowerDefinitionId(id), cell);
                Assert.That(placed.Success, Is.True, id);
                Assert.That(battle.UpgradeTower(placed.Tower.Id).Success, Is.True, id + " L2");
                Assert.That(battle.UpgradeTower(placed.Tower.Id).Success, Is.True, id + " L3");
            }
            yield return null;

            // Все 6 семейств получили Ink-модель и валидный Muzzle рядом с клеткой.
            var bindings = battle.GetComponentsInChildren<FlameModelBinding>(false)
                .Where(b => b.gameObject.name.StartsWith("Tower ", StringComparison.Ordinal))
                .ToArray();
            Assert.That(bindings.Length, Is.EqualTo(6));
            foreach (var b in bindings)
            {
                Assert.That(b.Level, Is.EqualTo(3));
                Assert.That(b.ShotSource, Is.Not.Null, b.name);
                Assert.That(Vector3.Distance(b.ShotSource.position, b.transform.position), Is.LessThan(2.5f), b.name);
            }

            // Запускаем 8-ю волну реального EightWaveAbilityBossV2 (Shade + Rift Warden) и подтверждаем бой, босса, HP/статусы и occlusion-слой.
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            var processMethod = typeof(BattleSceneController).GetMethod("ProcessAttackEvents", BindingFlags.Instance | BindingFlags.NonPublic);
            var seenShade = false;
            var seenWarden = false;
            for (var step = 0; step < 352; step++)
            {
                sim.Step();
                processMethod.Invoke(battle, null);
                if (sim.State.Enemies.Any(e => e.Definition.Id.Value == "shade")) seenShade = true;
                if (sim.State.Enemies.Any(e => e.Definition.Id.Value == BossHudController.BossId)) seenWarden = true;
                if (step % 30 == 0) yield return null;
            }
            yield return null;

            var enemies = battle.GetComponentsInChildren<InkEnemyView>(false);
            Assert.That(seenShade, Is.True, "Wave 8 must spawn active Shade enemies.");
            Assert.That(seenWarden, Is.True, "Wave 8 must spawn Rift Warden boss.");
            Assert.That(sim.State.Enemies.Any(e => e.Definition.Id.Value == BossHudController.BossId), Is.True, "Rift Warden must be active on the battlefield.");
            Assert.That(enemies.Length, Is.GreaterThanOrEqualTo(2), "Both Shade and Rift Warden views must be rendered.");
            foreach (var enemyView in enemies)
            {
                var occl = enemyView.GetComponentsInChildren<SpriteRenderer>(true).SingleOrDefault(s => s.name == "Occlusion");
                Assert.That(occl, Is.Not.Null);
                Assert.That(occl.sharedMaterial.GetFloat("_StencilCompare"), Is.EqualTo((float)UnityEngine.Rendering.CompareFunction.Equal));
            }
            var healthBars = battle.GetComponentsInChildren<EnemyHealthBarView>(false);
            Assert.That(healthBars.Length, Is.GreaterThanOrEqualTo(2));
        }

        [UnityTest]
        public IEnumerator Ar2b07_SpawnPortal_TriggersOnWaveStartAndEnemySpawns_FreezesOnPause_AndResetsOnContinueAndNewGame()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CampaignMenuTestUi.Start();
            yield return null;
            yield return null;

            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            Assert.That(battle.ChooseElement(new ChooseElementCommand("start-resonance", "flame")).Success, Is.True);
            var portal = battle.SpawnPortal;
            Assert.That(portal, Is.Not.Null);
            Assert.That(portal.IsWaveActive, Is.False);
            Assert.That(portal.IsSurgeActive, Is.False);
            Assert.That(portal.SpawnPulseCount, Is.Zero);

            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            Assert.That(portal.IsWaveActive, Is.True);
            Assert.That(portal.WaveActivationRemaining, Is.GreaterThan(0f));

            // Шагаем симуляцию до выхода первого врага и синхронизации view.
            for (var step = 0; step < 30 && battle.Simulation.State.Enemies.Count == 0; step++)
            {
                battle.Simulation.Step();
            }
            yield return null;
            Assert.That(battle.Simulation.State.Enemies.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(portal.SpawnPulseCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(portal.EnemySurgeRemaining, Is.GreaterThan(0f));
            var firstEnemy = battle.Simulation.State.Enemies[0];
            var firstEnemyPos = battle.Simulation.Path.GetPosition(firstEnemy.DistanceAlongPath);
            Assert.That(firstEnemyPos.Y, Is.EqualTo(-2.0f).Within(0.01f), "First enemy must emerge along the center of the first road segment (z = -2).");

            // Пауза замораживает портал без продвижения.
            var pause = battle.GetComponent<BattlePauseController>();
            pause.Pause();
            var frozenIdle = portal.IdleTime;
            var frozenAct = portal.WaveActivationRemaining;
            var frozenSurge = portal.EnemySurgeRemaining;
            yield return new WaitForSeconds(0.15f);
            Assert.That(portal.IdleTime, Is.EqualTo(frozenIdle));
            Assert.That(portal.WaveActivationRemaining, Is.EqualTo(frozenAct));
            Assert.That(portal.EnemySurgeRemaining, Is.EqualTo(frozenSurge));

            pause.Resume();
            yield return null;
            Assert.That(portal.EnemySurgeRemaining, Is.EqualTo(frozenSurge).Within(0.06f));

            // Continue и New Game чисто сбрасывают портал.
            pause.Pause();
            yield return null;
            battle.ReturnToMenu();
            yield return null;
            yield return null;
            GameObject.Find("Continue Button").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;
            battle = Object.FindFirstObjectByType<BattleSceneController>();
            Assert.That(battle.SpawnPortal.IsWaveActive, Is.False);
            Assert.That(battle.SpawnPortal.IsSurgeActive, Is.False);
            Assert.That(battle.SpawnPortal.SpawnPulseCount, Is.Zero);

            battle.ReturnToMenu();
            yield return null;
            yield return null;
            CampaignMenuTestUi.Start();
            yield return null;
            yield return null;
            battle = Object.FindFirstObjectByType<BattleSceneController>();
            Assert.That(battle.SpawnPortal.IsWaveActive, Is.False);
            Assert.That(battle.SpawnPortal.IsSurgeActive, Is.False);
            Assert.That(battle.SpawnPortal.SpawnPulseCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator Issue133_TowerBaseCenteredInPreviewPlacedUpgradesStraightAndSecondFamily()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;

            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var placement = battle.GetComponent<BattlePlacementController>();
            var cam = Camera.main;
            Assert.That(battle.ChooseElement(new ChooseElementCommand("start-resonance", "flame")).Success, Is.True);
            yield return null;

            // Пополняем золото через публичный checkpoint API для проверки L1 -> L2 -> L3 и прямой плиты.
            var cp = battle.Simulation.ExportCheckpoint();
            cp.gold = 1000;
            battle.Simulation.RestoreCheckpoint(cp);
            battle.ResetPresentation();
            yield return null;

            var previewField = typeof(BattlePlacementController).GetField("towerPreview", BindingFlags.Instance | BindingFlags.NonPublic);
            var previewTransform = (Transform)previewField.GetValue(placement);
            var cornerCell = new GridCoordinate(1, 1);
            var straightCell = new GridCoordinate(-3, -1);

            // 1. Предпросмотр FLAME на (1, 1) — внутренний угол верхнего поворота.
            Assert.That(placement.TrySelectCell(cornerCell), Is.True);
            placement.SelectTowerType(new TowerDefinitionId("flame"));
            yield return null;

            var previewBinding = previewTransform.GetComponent<FlameModelBinding>();
            Assert.That(previewBinding, Is.Not.Null);
            Assert.That(previewBinding.Model, Is.Not.Null);
            var previewForwardOffset = AssertSlabCenterAlignment(previewBinding.Model, cornerCell, cam, "FLAME preview (1,1)");

            // 2. После установки FLAME L1 на (1, 1) — совпадение с предпросмотром.
            placement.ConfirmSelection();
            yield return null;
            var placedCorner = GameObject.Find("Tower 1").GetComponent<FlameModelBinding>();
            var placedL1Offset = AssertSlabCenterAlignment(placedCorner.Model, cornerCell, cam, "FLAME L1 (1,1)");
            Assert.That(placedL1Offset, Is.EqualTo(previewForwardOffset).Within(0.0005f), "Placed FLAME L1 must match preview alignment.");

            // 3. Улучшения FLAME до L2 и L3 на (1, 1).
            var towerId = battle.Simulation.State.Towers[0].Id;
            Assert.That(battle.UpgradeTower(towerId).Success, Is.True);
            yield return null;
            var placedL2Offset = AssertSlabCenterAlignment(placedCorner.Model, cornerCell, cam, "FLAME L2 (1,1)");
            Assert.That(placedL2Offset, Is.EqualTo(placedL1Offset).Within(0.0005f), "FLAME L2 must preserve slab centering.");

            Assert.That(battle.UpgradeTower(towerId).Success, Is.True);
            yield return null;
            var placedL3Offset = AssertSlabCenterAlignment(placedCorner.Model, cornerCell, cam, "FLAME L3 (1,1)");
            Assert.That(placedL3Offset, Is.EqualTo(placedL1Offset).Within(0.0005f), "FLAME L3 must preserve slab centering.");

            // 4. Плита прямого участка (-3, -1) — исключаем локальную подгонку.
            Assert.That(placement.TrySelectCell(straightCell), Is.True);
            placement.SelectTowerType(new TowerDefinitionId("flame"));
            yield return null;
            var straightPreviewOffset = AssertSlabCenterAlignment(previewBinding.Model, straightCell, cam, "FLAME preview (-3,-1)");
            Assert.That(straightPreviewOffset, Is.EqualTo(previewForwardOffset).Within(0.0005f));
            placement.ConfirmSelection();
            yield return null;
            var placedStraight = GameObject.Find("Tower 2").GetComponent<FlameModelBinding>();
            var straightPlacedOffset = AssertSlabCenterAlignment(placedStraight.Model, straightCell, cam, "FLAME L1 (-3,-1)");
            Assert.That(straightPlacedOffset, Is.EqualTo(placedL1Offset).Within(0.0005f));

            // 5. Второе семейство (GALE) через реальный выбор стартовой стихии в свежей сцене Battle.
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            battle = Object.FindFirstObjectByType<BattleSceneController>();
            placement = battle.GetComponent<BattlePlacementController>();
            cam = Camera.main;
            Assert.That(battle.ChooseElement(new ChooseElementCommand("start-resonance", "gale")).Success, Is.True);
            yield return null;

            previewTransform = (Transform)previewField.GetValue(placement);
            previewBinding = previewTransform.GetComponent<FlameModelBinding>();
            Assert.That(placement.TrySelectCell(cornerCell), Is.True);
            placement.SelectTowerType(new TowerDefinitionId("gale"));
            yield return null;
            var galePreviewOffset = AssertSlabCenterAlignment(previewBinding.Model, cornerCell, cam, "GALE preview (1,1)");
            Assert.That(galePreviewOffset, Is.EqualTo(previewForwardOffset).Within(0.0005f));

            placement.ConfirmSelection();
            yield return null;
            var placedGale = GameObject.Find("Tower 1").GetComponent<FlameModelBinding>();
            var galePlacedOffset = AssertSlabCenterAlignment(placedGale.Model, cornerCell, cam, "GALE L1 (1,1)");
            Assert.That(galePlacedOffset, Is.EqualTo(galePreviewOffset).Within(0.0005f));
        }

        [UnityTest]
        public IEnumerator Foundations_PreviewBuildUpgradeSellAndRebuildAllFamilies()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_FOUNDATIONS");
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(output))
            {
                yield return CampaignMenuTestUi.AtGameViewSizes(aspect => CheckFoundations(Path.Combine(output, aspect)));
                yield break;
            }
#endif
            yield return CheckFoundations(null);
        }

        private IEnumerator CheckFoundations(string output)
        {
            // В одной линейке нужны все четыре стихии. Тестовый слот не меняет цены и каталог.
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var config = Object.FindFirstObjectByType<MainMenuController>().FirstMission.Scenario;
            var state = config.CreateHistoricalAllOpenSimulation().ExportCheckpoint();
            state.gold = 3000;
            BattleSessionContext.SetContinue(_store, new WaveCheckpointEnvelope
            {
                scenarioContentId = WaveCheckpointCompatibility.LegacyEightWaveContentId,
                schemaVersion = WaveCheckpointStore.CurrentSchemaVersion,
                state = state
            });
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            battle.OpeningFoxBanner.Dismiss();
            var placement = battle.GetComponent<BattlePlacementController>();
            var preview = ((Transform)typeof(BattlePlacementController).GetField("towerPreview",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(placement)).GetComponent<FlameModelBinding>();
            var camera = Camera.main;
            var families = new[] { "flame", "tide", "gale", "stone", "steam", "storm" };
            var cells = families.Select((_, i) => new GridCoordinate(-5 + 2 * i, -3)).ToArray();
            var contact = new Vector3[cells.Length];
            var towers = battle.Simulation.State.Towers;
            var points = new System.Collections.Generic.List<string> { "family,x,yFromTop" };
            for (var level = 1; level <= 3; level++)
            {
                for (var i = 0; i < cells.Length; i++)
                {
                    var cell = cells[i];
                    var family = families[i];
                    Assert.That(placement.TrySelectCell(cell), Is.True, family);
                    if (level == 1)
                    {
                        placement.SelectTowerType(new TowerDefinitionId(family));
                        yield return null;
                        Assert.That(preview.gameObject.activeInHierarchy, Is.True);
                        AssertSlabCenterAlignment(preview.Model, cell, camera, family);
                        contact[i] = preview.Model.Find("Billboard").position;
                        var point = camera.WorldToScreenPoint(preview.Model.position);
                        points.Add($"{family},{Mathf.RoundToInt(point.x)},{Screen.height - Mathf.RoundToInt(point.y)}");
                        if (family == "tide")
                        {
                            yield return CampaignMenuTestUi.Capture(output, "preview");
                            yield return null;
                        }
                        placement.ConfirmSelection();
                    }
                    else
                    {
                        if (level == 2 && family == "tide") yield return CampaignMenuTestUi.Capture(output, "selected");
                        Assert.That(placement.UpgradeSelectedTower().Success, Is.True, family);
                        if (level == 2 && family == "tide") yield return CampaignMenuTestUi.Capture(output, "upgrade");
                        placement.CancelSelection();
                    }
                    // После захвата в конце кадра ждём синхронизации модели в LateUpdate.
                    yield return null;
                    yield return null;
                    var tower = towers.Single(t => t.Coordinate == cell);
                    Assert.That(tower.Level, Is.EqualTo(level));
                    var view = battle.transform.Find($"Tower {tower.Id.Value}").GetComponent<FlameModelBinding>();
                    Assert.That(view.Model.name, Is.EqualTo($"{family.ToUpperInvariant()} L{level}"));
                    AssertSlabCenterAlignment(view.Model, cell, camera, family);
                    Assert.That(Vector3.Distance(view.Model.Find("Billboard").position, contact[i]), Is.LessThan(.0005f));
                    Assert.That(view.ShotSource.IsChildOf(view.Model), Is.True);
                    var foundation = view.Model.GetComponentsInChildren<MeshRenderer>().Single();
                    Assert.That(foundation.bounds.min.y, Is.EqualTo(BuildCellOverlay.IslandSurfaceY).Within(.0005f));
                    Assert.That(foundation.bounds.center.x, Is.EqualTo(cell.X).Within(.0005f));
                    Assert.That(foundation.bounds.center.z, Is.EqualTo(cell.Y).Within(.0005f));
                }
                yield return CampaignMenuTestUi.Capture(output, $"lineup-{level}");
            }
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(output))
            {
                File.WriteAllLines(Path.Combine(output, "points.csv"), points);
                yield return MeasureFoundations(output, battle);
            }
#endif
            for (var i = 0; i < cells.Length; i++)
            {
                var old = towers.Single(t => t.Coordinate == cells[i]).Id;
                Assert.That(placement.TrySelectCell(cells[i]), Is.True);
                placement.RequestSellSelectedTower();
                Assert.That(placement.ConfirmSellSelectedTower().Success, Is.True);
                yield return null;
                Assert.That(battle.transform.Find($"Tower {old.Value}"), Is.Null);
                var result = battle.PlaceTower(new TowerDefinitionId(families[i]), cells[i]);
                Assert.That(result.Success, Is.True);
                Assert.That(result.Tower.Id, Is.Not.EqualTo(old));
                yield return null;
                var model = battle.transform.Find($"Tower {result.Tower.Id.Value}").GetComponent<FlameModelBinding>().Model;
                Assert.That(Vector3.Distance(model.Find("Billboard").position, contact[i]), Is.LessThan(.0005f));
            }

#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(output))
            {
                yield return CaptureGround(output, "bridge", WaveCheckpointCompatibility.BridgeTowerUpgradeContentId,
                    new[] { (-4, -1), (-2, 1), (2, -1), (4, 1) });
                yield return CaptureGround(output, "garden", WaveCheckpointCompatibility.WindGardenContentId,
                    new[] { (-5, 0), (-1, -2), (2, 0), (3, 0) });
                yield return CaptureGround(output, "ruins", WaveCheckpointCompatibility.MoonlitRuinsContentId,
                    new[] { (-4, 0), (-2, 0), (2, -1), (4, -1) });
            }
#endif
        }

#if UNITY_EDITOR
        private IEnumerator CaptureGround(string output, string name, string content, (int x, int z)[] cells)
        {
            BattleSessionContext.SetNewGame(_store, content);
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            Assert.That(battle.ChooseElement(new ChooseElementCommand(
                battle.Simulation.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            battle.OpeningFoxBanner.Dismiss();
            var cp = battle.Simulation.ExportCheckpoint();
            cp.gold = 500;
            battle.Simulation.RestoreCheckpoint(cp);
            battle.ResetPresentation();
            yield return null;
            foreach (var (x, z) in cells)
                Assert.That(battle.PlaceTower(new TowerDefinitionId("flame"), new GridCoordinate(x, z)).Success, Is.True);
            yield return CampaignMenuTestUi.Capture(output, name);
        }

        private static IEnumerator MeasureFoundations(string output, BattleSceneController battle)
        {
            var material = battle.transform.Find("Tower 1").GetComponent<FlameModelBinding>().Model
                .GetComponentInChildren<MeshRenderer>().sharedMaterial;
            var textures = UnityEditor.EditorUtility.CollectDependencies(new Object[] { material })
                .OfType<Texture2D>().Distinct().ToArray();
            Assert.That(textures, Is.Not.Empty);
            var rows = new System.Collections.Generic.List<string> { "frame,drawCalls,triangles,textureBytes" };
            long bytes = textures.Sum(t => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t));
            for (int i = 0; i < 6; i++) yield return null;
            for (int i = 1; i <= 30; i++)
            {
                yield return new WaitForEndOfFrame();
                rows.Add($"{i},{UnityEditor.UnityStats.drawCalls},{UnityEditor.UnityStats.triangles},{bytes}");
            }
            File.WriteAllLines(Path.Combine(output, "render.csv"), rows);
            File.WriteAllLines(Path.Combine(output, "profile.txt"), new[]
            {
                $"{Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName}",
                $"{QualitySettings.names[QualitySettings.GetQualityLevel()]} {UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name}",
                string.Join(", ", textures.Select(t => $"{t.name} {t.width}x{t.height} {t.format}"))
            });
        }
#endif

        private static float AssertSlabCenterAlignment(Transform model, GridCoordinate cell, Camera cam, string label)
        {
            Assert.That(model, Is.Not.Null, label);
            var foundation = model.GetComponentInChildren<MeshFilter>();
            Assert.That(foundation, Is.Not.Null, label + " foundation");
            var billboard = model.Find("Billboard");
            Assert.That(billboard, Is.Not.Null, label + " billboard");

            var slabTopY = foundation.sharedMesh.bounds.max.y;
            var topCenterWorld = new Vector3(cell.X, BuildCellOverlay.IslandSurfaceY + slabTopY, cell.Y);
            Assert.That(billboard.position.y, Is.EqualTo(topCenterWorld.y).Within(0.0005f), label + " topY");

            var horizontalForward = cam.transform.forward;
            horizontalForward.y = 0f;
            horizontalForward.Normalize();
            var delta = billboard.position - topCenterWorld;
            var forwardProjection = Vector3.Dot(delta, -horizontalForward);
            var lateralProjection = Vector3.Dot(delta, cam.transform.right);
            Assert.That(forwardProjection, Is.GreaterThanOrEqualTo(0.24f), label + " forward offset");
            Assert.That(forwardProjection, Is.LessThan(0.413f - 0.05f), label + " inside slab top face");
            Assert.That(Mathf.Abs(lateralProjection), Is.LessThan(0.001f), label + " lateral drift");

            var sinPitch = Mathf.Max(0.01f, -cam.transform.forward.y);
            var visualBaseCenter = billboard.position + cam.transform.up * (forwardProjection * sinPitch);
            var topCenterScreen = cam.WorldToScreenPoint(topCenterWorld);
            var visualBaseScreen = cam.WorldToScreenPoint(visualBaseCenter);
            Assert.That(Mathf.Abs(visualBaseScreen.x - topCenterScreen.x), Is.LessThan(0.15f), label + " screen X");
            Assert.That(Mathf.Abs(visualBaseScreen.y - topCenterScreen.y), Is.LessThan(0.15f), label + " screen Y");
            return forwardProjection;
        }
    }
}
