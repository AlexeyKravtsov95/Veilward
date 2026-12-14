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

namespace Veilward.Tests.PlayMode
{
    public sealed partial class HybridPanelTests
    {
        [UnityTest]
        public IEnumerator ExpandedGallery()
        {
            if (string.IsNullOrEmpty(Output)) yield return Gallery(null);
            else yield return CampaignMenuTestUi.AtGameViewSizes(aspect => Gallery(Path.Combine(Output, aspect)));
        }

        private IEnumerator Gallery(string path)
        {
            UiStrings.SetLanguage(UiLanguage.Russian);
            yield return Load(Latest);
            // Изолированный визуальный стенд. Баланс проверяется отдельно без изменения слота.
            var b = Battle;
            var cp = b.Simulation.ExportCheckpoint();
            cp.gold = 3000;
            b.Simulation.RestoreCheckpoint(cp);
            var other = new GridCoordinate(-2, -1);
            ConvertTower(Left, other, "flame", "gale", 2);
            ConvertTower(Right, other, "flame", "stone", 3);
            var pair = b.Simulation.State.Towers;
            for (int level = 1; level <= 3; level++)
            {
                if (level != 1)
                    foreach (var t in pair) Assert.That(b.UpgradeTower(t.Id).Success);
                yield return null;
                Assert.That(pair.All(t => t.Level == level));
                Assert.That(b.GetComponentsInChildren<InkHybridView>().Length, Is.EqualTo(2));
                yield return CampaignMenuTestUi.Capture(path, "level-" + level);
            }
            Assert.That(b.PlaceTower(new TowerDefinitionId("flame"), other).Success);
            var flame = pair[2];
            Assert.That(b.UpgradeTower(flame.Id).Success && b.UpgradeTower(flame.Id).Success);
            Assert.That(b.PlaceTower(new TowerDefinitionId("stone"), new GridCoordinate(1, 0)).Success);
            Assert.That(Placement.TrySelectCell(other));
            Assert.That(Confirm.interactable, Is.False);
            Option(3).onClick.Invoke();
            Assert.That(Confirm.interactable);
            yield return CampaignMenuTestUi.Capture(path, "max");
            Confirm.onClick.Invoke();
            Assert.That(flame.Level, Is.EqualTo(3));
            Assert.That(flame.Definition.Id.Value, Is.EqualTo("magma"));
            yield return Load("bridge-between-islands-v5");
            var bridge = Battle.Simulation;
            var cells = bridge.Grid.Map;
            var available = (from x in Enumerable.Range(cells.Origin.X, cells.Width)
                             from y in Enumerable.Range(cells.Origin.Y, cells.Height)
                             let cell = new GridCoordinate(x, y)
                             where bridge.Grid.GetState(cell) == GridCellState.Available
                             orderby x*x + y*y
                             select cell).Take(3).ToArray();
            cp = bridge.ExportCheckpoint();
            cp.gold = 500;
            bridge.RestoreCheckpoint(cp);
            ConvertTower(available[0], available[2], "flame", "gale", 2);
            ConvertTower(available[1], available[2], "flame", "stone", 3);
            yield return CampaignMenuTestUi.Capture(path, "bridge");
        }

        private void ConvertTower(GridCoordinate cell, GridCoordinate helper, string source, string partner, int row)
        {
            var b = Battle;
            Assert.That(b.PlaceTower(new TowerDefinitionId(source), cell).Success);
            Assert.That(b.PlaceTower(new TowerDefinitionId(partner), helper).Success);
            var id = b.Simulation.State.Towers.Last().Id;
            Assert.That(Placement.TrySelectCell(cell));
            Option(row).onClick.Invoke();
            Assert.That(Confirm.interactable);
            Confirm.onClick.Invoke();
            Assert.That(b.SellTower(id).Success);
        }

        [UnityTest]
        public IEnumerator FourAttacksAtBothSpeeds()
        {
            if (string.IsNullOrEmpty(Output)) yield return Attacks(null);
            else yield return CampaignMenuTestUi.AtGameViewSizes(aspect =>
                Attacks(aspect == "16x10" ? Path.Combine(Output, aspect) : null));
        }

        private IEnumerator Attacks(string path)
        {
            UiStrings.SetLanguage(UiLanguage.Russian);
            var folder = path == null ? null : Path.Combine(path, "combat");
            if (folder != null) Directory.CreateDirectory(folder);
            int frame = 0;
            foreach (var speed in new[] { 1, 2 })
            {
                yield return Load(Latest);
                var b = Battle;
                var sim = b.Simulation;
                var cp = sim.ExportCheckpoint();
                cp.gold = 800;
                cp.waveIndex = 7;
                sim.RestoreCheckpoint(cp);
                var other = new GridCoordinate(-2, -1);
                ConvertTower(Left, other, "flame", "tide", 1);
                ConvertTower(new GridCoordinate(-1, 0), other, "tide", "gale", 2);
                ConvertTower(new GridCoordinate(1, 0), other, "flame", "gale", 2);
                ConvertTower(Right, other, "flame", "stone", 3);
                yield return null;
                var scale = Time.timeScale;
                Time.timeScale = 0;
                try
                {
                    Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                    if (speed == 2) Assert.That(b.TryToggleBattleSpeed());
                    Assert.That(b.BattleSpeed, Is.EqualTo(speed));
                    var shots = new System.Collections.Generic.HashSet<HybridShotKind>();
                    var boss = false;
                    bool spread = false, contact = false;
                    while (sim.State.Phase == BattlePhase.Combat && sim.State.Tick < 900)
                    {
                        b.AdvanceFrame(1f / 15f);
                        for (var i = 0; i < HybridProjectilePool.Capacity; i++)
                        {
                            var v = b.HybridProjectiles.GetView(i);
                            if (v.Remaining <= 0) continue;
                            if (v.IsFlying && shots.Add(v.Kind))
                                yield return CampaignMenuTestUi.Capture(path, $"{speed}x-{v.Kind}");
                            if (!contact && v.Event.FirstSpread.Present && v.Remaining < .10f &&
                                b.EnemyCenter(v.Event.FirstSpread.Id) is Vector3 center)
                            {
                                var pool = b.transform.Find("Hybrid Projectile Pool " + i);
                                var branch = pool.Find("Hybrid stroke 1").GetComponent<LineRenderer>();
                                Assert.That(branch.enabled);
                                Assert.That(Vector3.Distance(branch.GetPosition(10), center), Is.LessThan(.001f));
                                contact = true;
                                yield return CampaignMenuTestUi.Capture(path, $"{speed}x-contact");
                            }
                            if (!spread && !v.IsFlying && v.Event.FirstSpread.Present)
                            {
                                spread = true;
                                yield return CampaignMenuTestUi.Capture(path, $"{speed}x-spread");
                            }
                        }
                        if (!boss && sim.State.Tick >= 382 && sim.State.Enemies.Any(e => e.Definition.Id.Value == "rift-warden"))
                        {
                            boss = true;
                            yield return CampaignMenuTestUi.Capture(path, $"{speed}x-warden");
                        }
                        if (folder == null) continue;
                        yield return new WaitForEndOfFrame();
                        var capture = ScreenCapture.CaptureScreenshotAsTexture();
                        File.WriteAllBytes(Path.Combine(folder, $"{frame++:D4}.jpg"), capture.EncodeToJPG(90));
                        Object.Destroy(capture);
                    }
                    Assert.That(shots.Count, Is.EqualTo(4));
                    Assert.That(spread && boss && contact);
                    Assert.That(sim.State.Phase, Is.Not.EqualTo(BattlePhase.Combat));
                }
                finally { Time.timeScale = scale; }
            }
        }

        [UnityTest]
        public IEnumerator MistFlyerAtImpact()
        {
            if (string.IsNullOrEmpty(Output)) yield return Mist(null);
            else yield return CampaignMenuTestUi.AtGameViewSizes(aspect => Mist(Path.Combine(Output, aspect)));
        }

        private IEnumerator Mist(string path)
        {
            UiStrings.SetLanguage(UiLanguage.Russian);
            yield return Load("mist-terraces-v3");
            var b = Battle;
            var sim = b.Simulation;
            var cp = sim.ExportCheckpoint();
            cp.waveIndex = 5;
            cp.gold = 500;
            sim.RestoreCheckpoint(cp);
            var helper = new GridCoordinate(4, 1);
            ConvertTower(new GridCoordinate(3, 0), helper, "flame", "gale", 2);
            ConvertTower(new GridCoordinate(4, 0), helper, "flame", "stone", 3);
            yield return null;
            var scale = Time.timeScale;
            Time.timeScale = 0;
            try
            {
                Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                bool seen = false;
                while (sim.State.Phase == BattlePhase.Combat && sim.State.Tick < 600)
                {
                    b.AdvanceFrame(1f / 30f);
                    if (sim.State.Enemies.Count < 4 || !sim.State.Enemies.Any(e => e.Definition.Id.Value == "flyer")) continue;
                    for (int i = 0; i < HybridProjectilePool.Capacity; i++)
                    {
                        var shot = b.HybridProjectiles.GetView(i);
                        if (!shot.IsFlying || shot.Remaining >= .24f) continue;
                        var pause = b.GetComponent<BattlePauseController>();
                        var remaining = shot.Remaining;
                        pause.Pause();
                        b.AdvanceFrame(.1f);
                        Assert.That(shot.Remaining, Is.EqualTo(remaining));
                        Assert.That(pause.Resume());
                        seen = true;
                        yield return CampaignMenuTestUi.Capture(path, "flyers");
                        break;
                    }
                    if (seen) break;
                }
                Assert.That(seen);
            }
            finally { Time.timeScale = scale; }
        }

        private const string Latest = "eight-wave-ability-boss-v6";

        [UnityTest]
        public IEnumerator AllPreviousMissionsFromMenu()
        {
            yield return VerifyMenuVersions(false);
        }

        [UnityTest]
        public IEnumerator AllHybrid2MissionsFromMenu()
        {
            yield return VerifyMenuVersions(true);
        }

        private IEnumerator VerifyMenuVersions(bool expanded)
        {
            foreach (var id in expanded ? new[]
            {
                "wind-garden-v3", "mist-terraces-v3", "moonlit-ruins-v3", "storm-pass-v3",
                "sunken-archive-v3", "crimson-gate-v3", "last-seal-v3",
                Latest, "bridge-between-islands-v5", "observatory-v5"
            } : new[]
            {
                "wind-garden-v2", "mist-terraces-v2", "moonlit-ruins-v2", "storm-pass-v2",
                "sunken-archive-v2", "crimson-gate-v2", "last-seal-v2",
                "eight-wave-ability-boss-v5", "bridge-between-islands-v4", "observatory-v4"
            })
            {
                var root = Path.Combine(_root, id);
                Assert.That(new TutorialProgressStore(root).TryWrite(TutorialProgress.Skipped));
                var slot = new WaveCheckpointStore(root);
                BattleSessionContext.SetNewGame(slot, id);
                yield return SceneManager.LoadSceneAsync("Battle");
                yield return null;
                var origin = Battle.Simulation;
                var map = origin.Grid.Map;
                var cell = (from x in Enumerable.Range(map.Origin.X, map.Width)
                            from y in Enumerable.Range(map.Origin.Y, map.Height)
                            let point = new GridCoordinate(x, y)
                            where origin.Grid.GetState(point) == GridCellState.Available
                            select point).First();
                Assert.That(Battle.PlaceTower(new TowerDefinitionId("flame"), cell).Success, id);
                var gold = origin.State.Gold;
                var route = origin.Path.Points.ToArray();
                var saved = File.ReadAllBytes(slot.PrimaryPath);
                Assert.That(File.ReadAllText(slot.PrimaryPath), Does.Contain(id));
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return null;
                var menu = Object.FindFirstObjectByType<MainMenuController>();
                menu.ConfigureStore(new WaveCheckpointStore(root));
                Assert.That(menu.ContinueButton.interactable, Is.True, id + " " + menu.StatusText.text);
                menu.ContinueButton.onClick.Invoke();
                yield return null;
                yield return null;
                var replay = Battle.Simulation;
                Assert.That(replay.Path.Points, Is.EqualTo(route), id);
                Assert.That(replay.Blessings, Is.Null, id);
                Assert.That(replay.State.ElementProgression.RulesId,
                    Is.EqualTo(expanded ? "tower-evolution-v2" : "tower-evolution-v1"), id);
                Assert.That(replay.State.Gold, Is.EqualTo(gold), id);
                var tower = replay.State.Towers.Single();
                Assert.That(tower.Coordinate, Is.EqualTo(cell), id);
                Assert.That(replay.TryPreviewEvolution(tower.Id, new TowerDefinitionId("steam"), out _), Is.True, id);
                Assert.That(replay.TryPreviewEvolution(tower.Id, new TowerDefinitionId("wildfire"), out _), Is.EqualTo(expanded), id);
                Assert.That(File.ReadAllBytes(slot.PrimaryPath), Is.EqualTo(saved), id);
            }
        }

        [UnityTest]
        public IEnumerator PreviousRecipesFromCurrentMenu()
        {
            yield return Load(Current);
            Assert.That(Battle.PlaceTower(new TowerDefinitionId("flame"), Left).Success);
            Assert.That(Battle.PlaceTower(new TowerDefinitionId("gale"), Right).Success);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            var slot = new WaveCheckpointStore(_root);
            menu.ConfigureStore(slot);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            var sim = Battle.Simulation;
            Assert.That(sim.State.ElementProgression.RulesId, Is.EqualTo("tower-evolution-v1"));
            Assert.That(sim.State.Gold, Is.EqualTo(90));
            Assert.That(Placement.TrySelectCell(Left));
            Assert.That(Option(1).gameObject.activeInHierarchy);
            Assert.That(GameObject.Find("Evolution/Choice 2"), Is.Null);
            Assert.That(sim.TryPreviewEvolution(sim.State.Towers[0].Id, new TowerDefinitionId("wildfire"), out _), Is.False);
            Assert.That(File.ReadAllText(slot.PrimaryPath), Does.Contain(Current));
        }

        [UnityTest]
        public IEnumerator FourthRowTouchAndBack()
        {
            using var touch = new SyntheticTouchscreen();
            yield return Load(Latest);
            var battle = Battle;
            var camera = Camera.main;
            var original = camera.rect;
            var sim = battle.Simulation;
            Assert.That(battle.PlaceTower(new TowerDefinitionId("flame"), Left).Success);
            Assert.That(battle.PlaceTower(new TowerDefinitionId("stone"), Right).Success);
            yield return null;
            Assert.That(Placement.TrySelectCell(Left));
            Option(3).onClick.Invoke();
            yield return null;
            Assert.That(Confirm.interactable);
            var action = Center(Confirm);
            touch.Press(action, 11);
            yield return null;
            yield return touch.Tap(battle, Center(Option(2)), 12);
            yield return touch.Tap(battle, Center(Option(3)), 13);
            touch.Release(action, 11);
            yield return null;
            yield return null;
            Assert.That(sim.State.Gold, Is.EqualTo(80));
            Assert.That(Object.FindFirstObjectByType<BattlePlayerHud>().HandleBackAction());
            Assert.That(camera.rect, Is.EqualTo(original));
            Assert.That(Placement.TrySelectCell(Left));
            Option(3).onClick.Invoke();
            var held = Confirm;
            var pause = Object.FindFirstObjectByType<BattlePauseController>();
            pause.Pause();
            held.onClick.Invoke();
            Assert.That(sim.State.Gold, Is.EqualTo(80));
            Assert.That(camera.rect, Is.EqualTo(original));
            Assert.That(pause.Resume());
            yield return null;
            Assert.That(Placement.TrySelectCell(Left));
            yield return touch.Tap(battle, Center(Option(3)), 14);
            yield return touch.Tap(battle, Center(Confirm), 15);
            Assert.That(sim.State.Towers[0].Definition.Id.Value, Is.EqualTo("magma"));
            Assert.That(sim.State.Gold, Is.EqualTo(40));
        }

        [UnityTest]
        public IEnumerator ExpandedPanel()
        {
            if (string.IsNullOrEmpty(Output)) yield return ExpandedCases(null);
            else yield return CampaignMenuTestUi.AtGameViewSizes(ExpandedCases);
        }

        private IEnumerator ExpandedCases(string aspect)
        {
            foreach (var language in new[] { UiLanguage.Russian, UiLanguage.English })
            foreach (var (name, partner, row, icon) in new[]
            {
                ("wildfire", "gale", 2, VeilwardGlyph.Gale),
                ("magma", "stone", 3, VeilwardGlyph.Stone)
            })
            {
                var path = aspect == null ? null : Path.Combine(Output, aspect, language.ToString());
                var record = aspect == "16x10" && language == UiLanguage.Russian;
                UiStrings.SetLanguage(language);
                yield return Load(Latest);
                var b = Battle;
                var area = Object.FindFirstObjectByType<BattleHudSafeArea>();
                area.enabled = false;
                var size = new Vector2(Screen.width, Screen.height);
                var safe = new Rect(44, 20, size.x - 88, size.y - 40);
                typeof(BattleHudSafeArea).GetMethod("ApplySafeArea", System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic).Invoke(area, new object[] { safe, size, 1f });
                Canvas.ForceUpdateCanvases();
                Assert.That(b.PlaceTower(new TowerDefinitionId("flame"), Left).Success);
                Assert.That(Placement.TrySelectCell(Left));
                Option(row).onClick.Invoke();
                Assert.That(Confirm.interactable, Is.False);
                Assert.That(Confirm.GetComponentInChildren<Text>().text, Does.Contain(TowerDisplay.Name(new TowerDefinitionId(partner))));
                var icons = GameObject.Find("Evolution/Formula").GetComponentsInChildren<VeilwardUiGlyph>();
                Assert.That(icons.Select(i => i.Glyph), Is.EqualTo(new[] { VeilwardGlyph.Flame, icon }));
                Assert.That(icons[1].color.a, Is.LessThan(.6f));
                yield return Hold(path, name + "-locked", false);
                Button("Evolution/Close").onClick.Invoke();
                Assert.That(b.PlaceTower(new TowerDefinitionId(partner), Right).Success);
                Assert.That(Placement.TrySelectCell(Right));
                Option(partner == "gale" ? 2 : 1).onClick.Invoke();
                Assert.That(Confirm.interactable);
                Assert.That(icons.All(i => i.color.a == 1));
                Assert.That(icons.Select(i => i.Glyph), Is.EqualTo(new[] { VeilwardGlyph.Flame, icon }));
                Option(0).onClick.Invoke();
                Assert.That(GameObject.Find("Evolution/Formula"), Is.Null);
                Button("Evolution/Close").onClick.Invoke();
                Assert.That(Placement.TrySelectCell(Left));
                yield return Hold(path, name + "-choice", record);
                Option(row).onClick.Invoke();
                yield return Hold(path, name + "-preview", record, 23);
                Canvas.ForceUpdateCanvases();
                Assert.That(Confirm.interactable);
                var panel = (RectTransform)Confirm.transform.parent;
                var corners = new Vector3[4];
                panel.GetWorldCorners(corners);
                Assert.That(corners[0].x, Is.GreaterThanOrEqualTo(safe.xMin - 1));
                Assert.That(corners[2].x, Is.LessThanOrEqualTo(safe.xMax + 1));
                Assert.That(corners[0].y, Is.GreaterThanOrEqualTo(safe.yMin - 1));
                Assert.That(corners[2].y, Is.LessThanOrEqualTo(safe.yMax + 1));
                for (int i = 0; i < 4; i++) Assert.That(Option(i).gameObject.activeInHierarchy);
                var effect = panel.Find("Effect").GetComponent<Text>();
                Assert.That(effect.cachedTextGenerator.characterCountVisible, Is.GreaterThanOrEqualTo(effect.text.Length));
                Assert.That(effect.cachedTextGenerator.fontSizeUsedForBestFit, Is.GreaterThanOrEqualTo(effect.fontSize - 1));
                Assert.That(panel.Find("Art 0").GetComponent<Image>().sprite.name, Does.StartWith(name).IgnoreCase);
                foreach (var point in b.Simulation.Path.Points)
                {
                    var viewport = Camera.main.WorldToViewportPoint(new Vector3(point.X, 0, point.Y));
                    Assert.That(viewport.x, Is.InRange(.01f, .99f));
                    Assert.That(viewport.y, Is.InRange(.01f, .99f));
                }
                var buy = Confirm;
                buy.onClick.Invoke();
                buy.onClick.Invoke();
                Assert.That(b.Simulation.State.Gold, Is.EqualTo(row == 2 ? 50 : 40));
                Assert.That(b.Simulation.State.Towers[0].Definition.Id.Value, Is.EqualTo(name));
                yield return Hold(path, name + "-evolved", record, 18);
                Assert.That(Placement.TrySelectCell(Left));
                Assert.That(Confirm.interactable, Is.False);
                yield return Hold(path, name + "-upgrade-gold", false);
                Button("Evolution/Close").onClick.Invoke();
                Assert.That(Placement.TrySelectCell(Right));
                Button("Evolution/Sell").onClick.Invoke();
                Button("Confirm Sell Button").onClick.Invoke();
                Assert.That(b.Simulation.State.Gold, Is.EqualTo(row == 2 ? 106 : 103));

                yield return Load(Latest);
                b = Battle;
                Assert.That(b.PlaceTower(new TowerDefinitionId("flame"), Left).Success);
                Assert.That(b.PlaceTower(new TowerDefinitionId(partner), Right).Success);
                Assert.That(b.PlaceTower(new TowerDefinitionId("gale"), new GridCoordinate(-1, 0)).Success);
                var sim = b.Simulation;
                var balance = sim.State.Gold;
                Assert.That(Placement.TrySelectCell(Left));
                Option(row).onClick.Invoke();
                Assert.That(Confirm.interactable, Is.False);
                Assert.That(Confirm.GetComponentInChildren<Text>().text, Is.EqualTo(UiStrings.Format("tower.action.need_gold", 40)));
                Assert.That(GameObject.Find("Evolution/Formula").GetComponentsInChildren<VeilwardUiGlyph>().All(i => i.color.a == 1));
                Assert.That(sim.TryPreviewEvolution(sim.State.Towers[0].Id, new TowerDefinitionId(name), out var offer));
                Assert.That(offer.Failure, Is.EqualTo(TowerOperationFailureReason.InsufficientGold));
                Assert.That(sim.EvolveTower(offer).Success, Is.False);
                Confirm.onClick.Invoke();
                Assert.That(sim.State.Gold, Is.EqualTo(balance));
                Assert.That(sim.State.Towers[0].Definition.Id.Value, Is.EqualTo("flame"));
                yield return Hold(path, name + "-gold", false);
            }
        }

        [UnityTest]
        public IEnumerator ArchivedHybrid2SlotsFromMenu()
        {
            foreach (var name in new[] { "wildfire", "magma" })
            {
                var root = Path.Combine(_root, name);
                Directory.CreateDirectory(root);
                var slot = new WaveCheckpointStore(root);
                var bytes = File.ReadAllBytes(Path.Combine("Docs/review/HYBRID.2/tests/cold", name, "wave-checkpoint-v1.json"));
                File.WriteAllBytes(slot.PrimaryPath, bytes);
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return null;
                var menu = Object.FindFirstObjectByType<MainMenuController>();
                menu.ConfigureStore(slot);
                Assert.That(menu.ContinueButton.interactable);
                menu.ContinueButton.onClick.Invoke();
                yield return null;
                yield return null;
                Assert.That(Battle.Simulation.Blessings, Is.Null);
                Assert.That(Battle.Simulation.State.Towers.Single().Definition.Id.Value, Is.EqualTo(name));
                Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(name == "wildfire" ? 106 : 103));
                CollectionAssert.AreEqual(bytes, File.ReadAllBytes(slot.PrimaryPath));
            }
        }

        [UnityTest]
        public IEnumerator ExpandedColdContinue()
        {
            var stage = Environment.GetEnvironmentVariable("VEILWARD_HYBRID2_COLD");
            foreach (var (name, other, row, gold) in new[] { ("wildfire", "gale", 2, 106), ("magma", "stone", 3, 103) })
            {
                var root = Path.Combine(stage is "write" or "read" ? Path.GetFullPath("TestResults/HYBRID.2/cold") : _root, name);
                var slot = new WaveCheckpointStore(root);
                if (stage != "read")
                {
                    BattleSessionContext.SetNewGame(slot, Latest);
                    yield return SceneManager.LoadSceneAsync("Battle");
                    yield return null;
                    Assert.That(Battle.PlaceTower(new TowerDefinitionId("flame"), Left).Success);
                    Assert.That(Battle.PlaceTower(new TowerDefinitionId(other), Right).Success);
                    Assert.That(Placement.TrySelectCell(Left));
                    Option(row).onClick.Invoke();
                    Confirm.onClick.Invoke();
                    Assert.That(Battle.SellTower(new TowerId(2)).Success);
                    if (stage == "write") continue;
                }
                var bytes = File.ReadAllBytes(slot.PrimaryPath);
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return null;
                var menu = Object.FindFirstObjectByType<MainMenuController>();
                menu.ConfigureStore(new WaveCheckpointStore(root));
                Assert.That(menu.ContinueButton.interactable);
                menu.ContinueButton.onClick.Invoke();
                yield return null;
                yield return null;
                var tower = Battle.Simulation.State.Towers.Single();
                Assert.That(tower.Id.Value, Is.EqualTo(1));
                Assert.That(tower.Definition.Id.Value, Is.EqualTo(name));
                Assert.That(tower.InvestedGold, Is.EqualTo(110));
                Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(gold));
                Assert.That(File.ReadAllBytes(slot.PrimaryPath), Is.EqualTo(bytes));
                Assert.That(Placement.TrySelectCell(Left));
                yield return CampaignMenuTestUi.Capture(Output, name + "-continue");
            }
        }

        [UnityTest]
        public IEnumerator MatchedAttacks()
        {
            if (string.IsNullOrEmpty(Output)) yield return Matched(null);
            else yield return CampaignMenuTestUi.AtGameViewSizes(a => Matched(Path.Combine(Output, a)));
        }

        private IEnumerator Matched(string path)
        {
            UiStrings.SetLanguage(UiLanguage.Russian);
            foreach (var storm in new[] { false, true })
            {
                yield return Load(Latest);
                var b = Battle;
                var kind = storm ? "storm" : "steam";
                var source = storm ? "tide" : "flame";
                Assert.That(b.PlaceTower(new TowerDefinitionId(source), Left).Success);
                Assert.That(b.PlaceTower(new TowerDefinitionId(storm ? "gale" : "tide"), Right).Success);
                Assert.That(Placement.TrySelectCell(Left));
                Option(storm ? 2 : 1).onClick.Invoke();
                yield return CampaignMenuTestUi.Capture(path, source);
                Confirm.onClick.Invoke();
                Assert.That(b.Simulation.State.Towers[0].Definition.Id.Value, Is.EqualTo(kind));
                var scale = Time.timeScale;
                Time.timeScale = 0;
                try
                {
                    Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                    bool shot = false;
                    for (int i=0; i<400; i++)
                    {
                        b.AdvanceFrame(1f / 30f);
                        if (!b.HybridProjectiles.GetView(0).IsFlying) continue;
                        for (var j=0;j<(storm ? 2 : 3);j++) b.AdvanceFrame(1f/30f);
                        yield return CampaignMenuTestUi.Capture(path, kind+"-flight");
                        for (var j=0;j<(storm ? 4 : 6);j++) b.AdvanceFrame(1f/30f);
                        yield return CampaignMenuTestUi.Capture(path, kind+"-impact");
                        shot = true;
                        break;
                    }
                    Assert.That(shot);
                    var start = b.Simulation.State.Tick;
                    var bytes = GC.GetAllocatedBytesForCurrentThread();
                    var t = System.Diagnostics.Stopwatch.GetTimestamp();
                    for (int i=0;i<240;i++) b.AdvanceFrame(1f/30f);
                    var elapsed = (System.Diagnostics.Stopwatch.GetTimestamp()-t)*1000000.0/System.Diagnostics.Stopwatch.Frequency;
                    var alloc = GC.GetAllocatedBytesForCurrentThread()-bytes;
                    if(path!=null) File.AppendAllText(Path.Combine(path,"cpu.csv"),$"{kind},{start},{b.Simulation.State.Tick},{elapsed:F0},{alloc}\n");
                }
                finally { Time.timeScale = scale; }
            }
        }

    }
}
#endif
